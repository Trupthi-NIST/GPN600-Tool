# LoadPinKeysAsync -- UC-E1: 未接続

## What This UC Does

**`IsConnected == false` の状態で呼び出された場合、即座に DEVICE_NOT_CONNECTED_ERROR を返す。**

- Precondition: デバイス未接続（`IsConnected == false`）
- Postcondition: ホスト側状態変化なし。デバイスへのコマンド送信なし。

## Flowchart

```mermaid
flowchart TD
    Start(["LoadPinKeysAsync(masterKeyHex, ...)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        FAIL["Fail(DEVICE_NOT_CONNECTED_ERROR,<br/>Device is not connected)"]
    end

    Return(["return Success=false,<br/>DEVICE_NOT_CONNECTED_ERROR (0x0003)"])

    Start --> CHK_CONN
    CHK_CONN -->|"No"| FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **接続チェックの場所はどこか?** | `DeviceManager.cs:352` |
| **エラーコード値は?** | `NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR = 0x0003` |

## Annotations

- Precondition: `IsConnected == false`
- Postcondition: 状態変化なし
