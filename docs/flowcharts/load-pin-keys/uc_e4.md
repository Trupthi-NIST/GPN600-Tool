# LoadPinKeysAsync -- UC-E4: Kwp 形式不正

## What This UC Does

**kwpHex が非 null/非空だが 32 文字でない（または非16進数）場合に INVALID_PARAMETER_ERROR を返す。**

- Precondition: デバイス接続済み。Km・Ke 有効。kwpHex が指定されたが不正形式。
- Postcondition: ホスト側状態変化なし。デバイスへのコマンド送信なし。

## Flowchart

```mermaid
flowchart TD
    Start(["LoadPinKeysAsync(masterKeyHex, keHex, kwpHex=invalid)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN["接続チェック OK"]
        CHK_KM["Km チェック OK"]
        CHK_KE["Ke チェック OK"]
        CHK_KWP{"kwpHex が非空か?"}
        VALID_KWP{"IsValidHexString(kwpHex, 16)?"}
        FAIL["Fail(INVALID_PARAMETER_ERROR,<br/>Invalid Kwp format)"]
    end

    Return(["return Success=false,<br/>INVALID_PARAMETER_ERROR (0x0012)"])

    Start --> CHK_CONN --> CHK_KM --> CHK_KE --> CHK_KWP
    CHK_KWP -->|"Yes"| VALID_KWP
    VALID_KWP -->|"Invalid"| FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **チェック箇所はどこか?** | `DeviceManager.cs:376` — `!Aes128Crypto.IsValidHexString(kwpHex, 16)` |

## Annotations

- Precondition: `kwpHex != null && kwpHex != ""`、かつ形式が不正
- Postcondition: 状態変化なし
