# InjectMasterKeyAsync -- UC-E2: Kt パラメータ不正

## What This UC Does

**ktHex が null・空・32文字以外・非16進文字を含む場合、`INVALID_PARAMETER_ERROR` を返す。**

- Precondition: `IsConnected == true`。ktHex が不正な文字列
- Postcondition: デバイス状態・キー状態に変化なし。Km への影響なし

## Flowchart

```mermaid
flowchart TD
    Start(["InjectMasterKeyAsync(ktHex, kmHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN["IsConnected = true (通過)"]
        CHK_KT{"IsValidHexString(ktHex, 16)?"}
        FAIL["Fail(INVALID_PARAMETER_ERROR,<br/>\"Kt is required and must be<br/>32 hex characters\")"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0012"])

    Start --> CHK_CONN --> CHK_KT
    CHK_KT -->|"false"| FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **不正とみなされる入力は?** | null / 空文字列 / スペース/ハイフン除去後に32文字以外 / 16進以外の文字（`Aes128Crypto.cs:74-83`） |
| **どこで判定しているか?** | `DeviceManager.cs:269-271` — `if (string.IsNullOrEmpty(ktHex) \|\| !Aes128Crypto.IsValidHexString(ktHex, 16))` |
| **Km の検証は実行されるか?** | されない。Kt 不正の時点で early return（`DeviceManager.cs:270`） |

## Annotations

- Precondition: `IsConnected == true`、ktHex が不正
- Postcondition: 変化なし
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.2
