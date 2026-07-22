# execute-command -- UC-E3: Negative Response（デバイスエラー）

## What This UC Does

**P/Invoke は成功（`NO_ERROR`）だが、受信応答の先頭バイトが `'N'`（`0x4E`）であり、デバイスがアプリケーションレベルのエラーを返した場合。**

- Precondition: デバイス接続済み、P/Invoke通信は成功
- Postcondition: `DeviceCommandResult { Success = false, ErrorCode = 0x0100, ResponseData = <応答バイト列> }` を返す

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteCommand(commandData, timeoutMs)"])

    subgraph L2_DeviceManager ["Layer 2 -- DeviceManager"]
        PINVOKE_OK["NidecLibWrapper.ExecuteCommand()<br/>→ err == NO_ERROR"]
        TRIM["response = receiveBuffer[0..receivedLen]"]
        LOG_RECV[/"OnLogMessage('RECV', HEX)"/]
        CHK_NEG{"IsNegativeResponse?<br/>response[0] == 'N' (0x4E)?"}
        GET_NEG_MSG["GetNegativeResponseMessage(response)<br/>response[3..4] のエラーコードを解析"]
        LOG_ERR[/"OnLogMessage('ERROR', msg)"/]
        BUILD_FAIL["DeviceCommandResult {<br/>Success=false,<br/>ErrorCode=0x0100,<br/>ErrorMessage=msg,<br/>ResponseData=response }"]
    end

    Return(["return DeviceCommandResult { Success=false, ErrorCode=0x0100 }"])

    Start --> PINVOKE_OK --> TRIM --> LOG_RECV --> CHK_NEG
    CHK_NEG -->|"YES"| GET_NEG_MSG --> LOG_ERR --> BUILD_FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **Negative Response のフォーマットは?** | `'N'(1) + cm(1) + pm(1) + e1(1) + e0(1)` = 5バイト。e1/e0 はASCIIのエラーコード2文字 (`NidecLibWrapper.cs:113`) |
| **既知のNegative Responseエラーコードは?** | `"01"` = undefined command、`"02"` = prerequisite key missing、`"03"` = not implemented hardware、`"04"` = command data error、`"74"` = security error（デバイスターミナル状態、再起動必要）(`NidecLibWrapper.cs:126-132`) |
| **このUCで `ResponseData` が設定される理由は?** | Negative Response の場合も応答バイト列（`'N' + cm + pm + e1 + e0`）が格納される。呼び出し元がエラーコードを詳細に解析できるようにするため (`DeviceManager.cs:1211`) |
| **Cp1 ポーリングで受信する C4 は?** | `PinService.cs:381` での確認: `responseGetKey.ErrorMessage.Contains("C4")`。`GetNegativeResponseMessage` が e1/e0 を "C4" と解析した場合に文字列として含まれる |

## Annotations

- Precondition: デバイス接続済み、P/Invoke通信は成功
- Postcondition: `Success = false`、`ErrorCode = NEGATIVE_RESPONSE_ERROR (0x0100)`、`ResponseData` に応答が格納される
