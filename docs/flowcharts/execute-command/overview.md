# execute-command -- overview

## What This API Does (One Sentence)

**全デバイスコマンドの共通送受信プリミティブ。接続・パラメータ検証、P/Invoke送受信、HEXログ記録、Negative Response判定を行い `DeviceCommandResult` を返す。**

- このメソッドを通さないデバイスコマンド送受信はない（全PinService/DeviceManagerコマンドがここを経由する）
- 受信バッファは固定 8192バイト（`NidecLibWrapper.MAX_DATA_ARRAY_SIZE`）
- Negative Response（応答[0] == 'N'）はP/Invokeエラーとは独立して `NEGATIVE_RESPONSE_ERROR (0x0100)` として返される

## High-Level Flow

1. `IsConnected` チェック → false なら即 `Fail(0x0003)` を返す
2. `commandData` null/空チェック → `Fail(0x0012)` を返す
3. 送信バイト列を `OnLogMessage("SEND", ...)` でUIログに記録
4. `NidecLibWrapper.ExecuteCommand` を呼び出し（P/Invoke）
5. 戻り値が `NO_ERROR` 以外 → `Fail(err)` を返す
6. 受信データを `receivedLen` でトリム
7. 受信バイト列を `OnLogMessage("RECV", ...)` でUIログに記録
8. `IsNegativeResponse`（応答[0] == 'N'） → `NEGATIVE_RESPONSE_ERROR` を返す
9. 成功 `DeviceCommandResult` を返す

## Flowchart

```mermaid
flowchart TD
    START(["ExecuteCommand(commandData, timeoutMs)"])

    subgraph L2_DeviceManager ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        CHK_CMD{"commandData<br/>null or empty?"}
        LOG_SEND[/"OnLogMessage('SEND', HEX)"/]
        PINVOKE[/"NidecLibWrapper.ExecuteCommand()<br/>P/Invoke → NidecLib.dll"/]
        CHK_ERR{"err != NO_ERROR?"}
        TRIM["response = receiveBuffer[0..receivedLen]"]
        LOG_RECV[/"OnLogMessage('RECV', HEX)"/]
        CHK_NEG{"IsNegativeResponse?<br/>(response[0] == 'N')"}
        BUILD_OK["DeviceCommandResult { Success=true }"]
    end

    FAIL_CONN(["Fail(0x0003)<br/>DEVICE_NOT_CONNECTED"])
    FAIL_PARAM(["Fail(0x0012)<br/>INVALID_PARAMETER"])
    FAIL_PINVOKE(["Fail(err)<br/>P/Invokeエラーコード"])
    FAIL_NEG(["DeviceCommandResult {<br/>Success=false,<br/>ErrorCode=0x0100,<br/>ResponseData=response }"])
    FAIL_EX(["Fail(0x000D)<br/>ACCESS_VIOLATION<br/>(例外メッセージ付き)"])
    RETURN_OK(["return DeviceCommandResult { Success=true }"])

    START --> CHK_CONN
    CHK_CONN -->|"false"| FAIL_CONN
    CHK_CONN -->|"true"| CHK_CMD
    CHK_CMD -->|"null/empty"| FAIL_PARAM
    CHK_CMD -->|"OK"| LOG_SEND
    LOG_SEND --> PINVOKE
    PINVOKE -->|"例外"| FAIL_EX
    PINVOKE -->|"戻る"| CHK_ERR
    CHK_ERR -->|"エラーあり"| FAIL_PINVOKE
    CHK_ERR -->|"NO_ERROR"| TRIM
    TRIM --> LOG_RECV --> CHK_NEG
    CHK_NEG -->|"YES"| FAIL_NEG
    CHK_NEG -->|"NO"| BUILD_OK --> RETURN_OK
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 通常成功（Positive Response） | `DeviceCommandResult { Success = true }` | [uc_1.md](uc_1.md) |
| UC-E1 | デバイス未接続 | `Fail(0x0003)` | [uc_e1.md](uc_e1.md) |
| UC-E2 | P/Invokeエラー（タイムアウト等） | `Fail(err)` | [uc_e2.md](uc_e2.md) |
| UC-E3 | Negative Response（デバイスエラー） | `{ Success=false, ErrorCode=0x0100 }` | [uc_e3.md](uc_e3.md) |
| UC-E4 | 例外（DLL未ロード等） | `Fail(0x000D)` | [uc_e4.md](uc_e4.md) |
