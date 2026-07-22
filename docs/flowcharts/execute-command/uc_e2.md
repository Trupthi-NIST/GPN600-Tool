# execute-command -- UC-E2: P/Invokeエラー（タイムアウト等）

## What This UC Does

**`NidecLibWrapper.ExecuteCommand` が `NO_ERROR (0x0000)` 以外のエラーコードを返した場合（タイムアウト、ポート不正等）。**

- Precondition: デバイス接続済み、commandData 非null/非空
- Postcondition: `DeviceCommandResult { Success = false, ErrorCode = err }` を返す。`ResponseData` は null

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteCommand(commandData, timeoutMs)"])

    subgraph L2_DeviceManager ["Layer 2 -- DeviceManager"]
        CHK_CONN["IsConnected → true"]
        CHK_CMD["commandData → 非null/非空"]
        LOG_SEND[/"OnLogMessage('SEND', HEX)"/]
        PINVOKE[/"NidecLibWrapper.ExecuteCommand()"/]
        CHK_ERR{"err != NO_ERROR?"}
        GET_MSG["GetErrorMessage(err)<br/>エラーメッセージ文字列を取得"]
        LOG_ERR[/"OnLogMessage('ERROR', msg)"/]
        FAIL["Fail(err, msg)"]
    end

    Return(["return DeviceCommandResult {<br/>Success=false, ErrorCode=err }"])

    Start --> CHK_CONN --> CHK_CMD --> LOG_SEND --> PINVOKE --> CHK_ERR
    CHK_ERR -->|"YES"| GET_MSG --> LOG_ERR --> FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **タイムアウトのエラーコードは?** | `REPLY_TIMEOUT = 0x0009`。`timeoutMs` 内にデバイスから応答がなかった場合に発生する (`NidecLibWrapper.cs:23`) |
| **Cp1ポーリング時の C4 エラーはここか?** | いいえ。C4 は Negative Response（'N'で始まる）の一種のため UC-E3 に該当する。UC-E2 は `NidecLibWrapper.ExecuteCommand` 自体が失敗した場合 |
| **`GetErrorMessage` は何を返すか?** | エラーコードに対応する人間可読な文字列。未知のコードは `"Unknown error (0x{code:X4})"` を返す (`NidecLibWrapper.cs:91`) |

## Annotations

- Precondition: デバイス接続済み
- Postcondition: `Success = false`、`ErrorCode` にP/Invokeエラーコード
