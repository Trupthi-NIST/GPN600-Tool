# LoadPinKeysAsync -- UC-E3: Ke 形式不正

## What This UC Does

**keHex が非 null/非空だが 32 文字でない（または非16進数）場合に INVALID_PARAMETER_ERROR を返す。**

- Precondition: デバイス接続済み。Km 有効。keHex が指定されたが不正形式。
- Postcondition: ホスト側状態変化なし。デバイスへのコマンド送信なし。

## Flowchart

```mermaid
flowchart TD
    Start(["LoadPinKeysAsync(masterKeyHex, keHex=invalid, ...)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN["接続チェック OK"]
        CHK_KM["Km チェック OK"]
        CHK_KE{"keHex が非空か?"}
        VALID_KE{"IsValidHexString(keHex, 16)?"}
        FAIL["Fail(INVALID_PARAMETER_ERROR,<br/>Invalid Ke format)"]
    end

    Return(["return Success=false,<br/>INVALID_PARAMETER_ERROR (0x0012)"])

    Start --> CHK_CONN --> CHK_KM --> CHK_KE
    CHK_KE -->|"Yes"| VALID_KE
    VALID_KE -->|"Invalid"| FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **チェック箇所はどこか?** | `DeviceManager.cs:371` — `!Aes128Crypto.IsValidHexString(keHex, 16)` |

## Annotations

- Precondition: `keHex != null && keHex != ""`、かつ形式が不正
- Postcondition: 状態変化なし
