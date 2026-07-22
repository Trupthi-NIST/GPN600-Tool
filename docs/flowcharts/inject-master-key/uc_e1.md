# InjectMasterKeyAsync -- UC-E1: デバイス未接続

## What This UC Does

**`IsConnected == false` の状態で呼び出された場合、即座に `DEVICE_NOT_CONNECTED_ERROR` を返す。**

- Precondition: `IsConnected == false`（Connect 未実行またはデバイス切断済み）
- Postcondition: デバイス状態・キー状態に変化なし。TR-31 暗号化は実行されない

## Flowchart

```mermaid
flowchart TD
    Start(["InjectMasterKeyAsync(ktHex, kmHex)"])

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
| **どこで判定しているか?** | `DeviceManager.cs:267` — `if (!IsConnected) return Fail(...)` |
| **この後 finally ブロックは実行されるか?** | 実行されない。early return なので try ブロックにも入らない（`DeviceManager.cs:267`） |

## Annotations

- Precondition: `IsConnected == false`
- Postcondition: 変化なし
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.2
