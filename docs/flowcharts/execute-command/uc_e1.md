# execute-command -- UC-E1: デバイス未接続

## What This UC Does

**`IsConnected == false` の状態で `ExecuteCommand` が呼び出された場合に、P/Invoke を呼び出さずに即座に失敗を返す。**

- Precondition: デバイスが未接続または切断済み
- Postcondition: `DeviceCommandResult { Success = false, ErrorCode = 0x0003 }` を返す。P/Invoke は実行されない

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteCommand(commandData, timeoutMs)"])

    subgraph L2_DeviceManager ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        FAIL["Fail(0x0003, 'Device not connected')"]
    end

    Return(["return DeviceCommandResult {<br/>Success=false,<br/>ErrorCode=0x0003 }"])

    Start --> CHK_CONN
    CHK_CONN -->|"false"| FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **`IsConnected` の更新タイミングは?** | `DeviceManager.ConnectAsync` 成功時に `true`、`Disconnect` 時に `false` に設定される。`NidecLibWrapper.CheckConnection` による定期チェックの有無はソースから確認が必要（UNKNOWNS参照） |
| **このエラーで `ResponseData` はどうなるか?** | `Fail` プライベートメソッドは `ResponseData` を設定しないため `null` になる (`DeviceManager.cs:1229`) |

## Annotations

- Precondition: `IsConnected == false`
- Postcondition: `Success = false`, `ErrorCode = DEVICE_NOT_CONNECTED_ERROR (0x0003)`
