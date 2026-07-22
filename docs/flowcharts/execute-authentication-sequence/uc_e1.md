# ExecuteAuthenticationSequenceAsync -- UC-E1: デバイス未接続

## What This UC Does

**`IsConnected == false` の状態で呼び出された場合、即座に `DEVICE_NOT_CONNECTED_ERROR` を返す。**

- Precondition: `IsConnected == false`
- Postcondition: 全キー状態に変化なし。暗号処理は実行されない

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteAuthenticationSequenceAsync<br/>(masterKeyHex, keHex, kwaHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        FAIL["Fail(DEVICE_NOT_CONNECTED_ERROR,<br/>\"Device is not connected\")"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0003"])

    Start --> CHK_CONN
    CHK_CONN -->|"false"| FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **どこで判定しているか?** | `DeviceManager.cs:817` — `if (!IsConnected) return Fail(...)` |
| **finally ブロックは実行されるか?** | されない。try ブロック外の early return（`DeviceManager.cs:817`） |

## Annotations

- Precondition: `IsConnected == false`
- Postcondition: 変化なし
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.4
