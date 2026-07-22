# InjectMasterKeyAsync -- UC-E3: Km パラメータ不正

## What This UC Does

**kmHex が null・空・32文字以外・非16進文字を含む場合、`INVALID_PARAMETER_ERROR` を返す。**

- Precondition: `IsConnected == true`。ktHex は正常（32文字16進）。kmHex が不正な文字列
- Postcondition: デバイス状態・キー状態に変化なし

## Flowchart

```mermaid
flowchart TD
    Start(["InjectMasterKeyAsync(ktHex, kmHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN["IsConnected = true (通過)"]
        CHK_KT["IsValidHexString(ktHex, 16) = true (通過)"]
        CHK_KM{"IsValidHexString(kmHex, 16)?"}
        FAIL["Fail(INVALID_PARAMETER_ERROR,<br/>\"Km is required and must be<br/>32 hex characters\")"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0012"])

    Start --> CHK_CONN --> CHK_KT --> CHK_KM
    CHK_KM -->|"false"| FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **どこで判定しているか?** | `DeviceManager.cs:272-275` — `if (string.IsNullOrEmpty(kmHex) \|\| !Aes128Crypto.IsValidHexString(kmHex, 16))` |
| **TR-31 暗号化は実行されるか?** | されない。early return（`DeviceManager.cs:273`） |

## Annotations

- Precondition: `IsConnected == true`、ktHex 正常、kmHex 不正
- Postcondition: 変化なし
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.2
