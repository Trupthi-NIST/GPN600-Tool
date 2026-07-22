# execute-command -- UC-1: 通常成功（Positive Response）

## What This UC Does

**デバイスが接続済みで、コマンドが正常に送受信され、応答の先頭バイトが `'P'`（`0x50`）の Positive Response を受信した正常ケース。**

- Precondition: `IsConnected == true`、`commandData != null && commandData.Length > 0`
- Postcondition: `DeviceCommandResult { Success = true, ResponseData = <応答バイト列> }` を返す

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteCommand(commandData, timeoutMs)"])

    subgraph L2_DeviceManager ["Layer 2 -- DeviceManager"]
        CHK_CONN["IsConnected チェック → true"]
        CHK_CMD["commandData チェック → 非null/非空"]
        ALLOC["receiveBuffer = new byte[8192]"]
        LOG_SEND[/"OnLogMessage('SEND', HEX表記)"/]
        PINVOKE[/"NidecLibWrapper.ExecuteCommand(<br/>portName, commandData, sendLen,<br/>receiveBuffer, bufLen, out receivedLen, timeoutMs)"/]
        CHK_ERR["err == NO_ERROR (0x0000) → OK"]
        TRIM["response = receiveBuffer[0..receivedLen]"]
        LOG_RECV[/"OnLogMessage('RECV', HEX表記)"/]
        CHK_NEG["IsNegativeResponse(response)<br/>→ false (応答[0] != 'N')"]
        BUILD_OK["DeviceCommandResult {<br/>Success=true,<br/>ErrorCode=0x0000,<br/>ErrorMessage='Success',<br/>ResponseData=response }"]
    end

    Return(["return DeviceCommandResult { Success = true }"])

    Start --> CHK_CONN --> CHK_CMD --> ALLOC --> LOG_SEND --> PINVOKE
    PINVOKE --> CHK_ERR --> TRIM --> LOG_RECV --> CHK_NEG --> BUILD_OK --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **受信バッファサイズ 8192 の根拠は?** | `NidecLibWrapper.MAX_DATA_ARRAY_SIZE = 8192` (`NidecLibWrapper.cs:16`)。仕様書 -01 での最大応答サイズは未確認 |
| **`receivedLen` より大きいバッファ領域はどう扱うか?** | `Buffer.BlockCopy(receiveBuffer, 0, response, 0, (int)receivedLen)` で `receivedLen` バイトのみをコピーして新配列に格納する (`DeviceManager.cs:1197`) |
| **Positive Response の定義は?** | 応答[0] が `'N'`（`0x4E`）でないこと（`IsNegativeResponse` が `false`）。`'P'`（`0x50`）以外の値もここでは成功として返される (`NidecLibWrapper.cs:114`) |
| **SendDeviceInitCommand との関係は?** | `SendDeviceInitCommand` はこのメソッドを内部から呼び出す非公開メソッド。接続直後に自動実行されるベンダー固有コマンド（`C0@2`）であり、失敗しても非致命的 (`DeviceManager.cs:793`) |

## Annotations

- Precondition: `IsConnected == true`、commandData 非null/非空
- Postcondition: `Success = true`、`ResponseData` に応答バイト列が格納される
