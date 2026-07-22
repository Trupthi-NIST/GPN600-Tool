# LoadPinKeysAsync -- UC-E2: Km 形式不正

## What This UC Does

**masterKeyHex が null/空、または 32 文字（16 バイト分）でない場合に INVALID_PARAMETER_ERROR を返す。**

- Precondition: デバイス接続済み。masterKeyHex が無効。
- Postcondition: ホスト側状態変化なし。デバイスへのコマンド送信なし。

## Flowchart

```mermaid
flowchart TD
    Start(["LoadPinKeysAsync(masterKeyHex=invalid, ...)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        CHK_KM{"Km 形式チェック<br/>IsValidHexString(km, 16)?"}
        FAIL["Fail(INVALID_PARAMETER_ERROR,<br/>Master Key は 32 hex 文字)"]
    end

    Return(["return Success=false,<br/>INVALID_PARAMETER_ERROR (0x0012)"])

    Start --> CHK_CONN
    CHK_CONN -->|"Yes"| CHK_KM
    CHK_KM -->|"Invalid"| FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **チェック箇所はどこか?** | `DeviceManager.cs:354` — `string.IsNullOrEmpty(masterKeyHex) || !Aes128Crypto.IsValidHexString(masterKeyHex, 16)` |

## Annotations

- Precondition: `IsConnected == true`、`masterKeyHex` が null/空/32文字以外
- Postcondition: 状態変化なし
