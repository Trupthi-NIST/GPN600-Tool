# DecryptPinBlock -- overview

## What This API Does (One Sentence)

**ISO 9564-1 フォーマット 4 の暗号化 PIN ブロックをホスト側で Kwp を使って AES-128 ECB 復号し、平文 PIN 文字列を返す同期処理（スペック §8.1 p.34–35）。**

- デバイス通信なし。純粋なホスト CPU 処理。
- 3 ステップ: AES-ECB 復号 → XOR → AES-ECB 復号 → nibble 解析
- 中間バイト配列は `finally` で `SecureClear` により消去

## High-Level Flow

1. 事前条件チェック（Kwp 有無、暗号化ブロック有無、PAN 検証）
2. `BuildIso9564PanField(pan)` で PAN フィールド（16 バイト）を構築
3. AES-ECB 復号（Kwp, 暗号化ブロック）→ Intermediate Block B
4. Intermediate B XOR PAN フィールド → Intermediate Block A
5. AES-ECB 復号（Kwp, Intermediate A）→ 平文 PIN フィールド
6. `ExtractPinFromField` で nibble 解析 → PIN 文字列返却

## Flowchart

```mermaid
flowchart TD
    START(["DecryptPinBlock(panString)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager (synchronous)"]
        CHK_KWP{"_currentKwp != null?"}
        CHK_BLOCK{"_lastEncryptedPinBlock != null?"}
        CHK_PAN{"panString 有効?<br/>(非null/空、1-19桁、数字のみ)"}
        BUILD_PAN["BuildIso9564PanField(trimmedPan)<br/>→ panField[16]"]
        DEC_B["Aes128Crypto.DecryptAes128(Kwp, encBlock)<br/>→ intermediateB[16]"]
        XOR_A["intermediateB XOR panField<br/>→ intermediateA[16]"]
        DEC_A["Aes128Crypto.DecryptAes128(Kwp, intermediateA)<br/>→ plainPinField[16]"]
        EXTRACT["ExtractPinFromField(plainPinField)<br/>nibble 0=0x4?, nibble 1=N(4-12)"]
        LOG_SUCC[/"SUCC: PIN 復号完了 ログ"/]
        CATCH["catch Exception<br/>SecureClear all intermediates"]
    end

    subgraph L3_CRYPTO ["Layer 3 -- Aes128Crypto"]
        AES_ECB1["AES-128 ECB 復号 (block 1)"]
        AES_ECB2["AES-128 ECB 復号 (block 2)"]
    end

    RET_NO_KWP(["return INVALID_PARAMETER_ERROR<br/>(Kwp なし)"])
    RET_NO_BLOCK(["return INVALID_PARAMETER_ERROR<br/>(暗号化ブロックなし)"])
    RET_BAD_PAN(["return INVALID_PARAMETER_ERROR<br/>(PAN 不正)"])
    RET_OK(["return Success=true, Data=ASCII(PIN)"])
    RET_EX(["return UNKNOWN_ERROR (exception)"])

    START --> CHK_KWP
    CHK_KWP -->|"No"| RET_NO_KWP
    CHK_KWP -->|"Yes"| CHK_BLOCK
    CHK_BLOCK -->|"No"| RET_NO_BLOCK
    CHK_BLOCK -->|"Yes"| CHK_PAN
    CHK_PAN -->|"Invalid"| RET_BAD_PAN
    CHK_PAN -->|"Valid"| BUILD_PAN --> DEC_B
    DEC_B --> AES_ECB1 --> XOR_A --> DEC_A --> AES_ECB2 --> EXTRACT
    EXTRACT -->|"OK"| LOG_SUCC --> RET_OK
    EXTRACT -->|"control nibble != 0x4"| CATCH --> RET_EX
    DEC_B -.->|"exception"| CATCH
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 正常復号（平文 PIN 取得） | SUCCESS | [uc_1.md](uc_1.md) |
| UC-E1 | Kwp なし | INVALID_PARAMETER_ERROR | [uc_e1.md](uc_e1.md) |
| UC-E2 | 暗号化 PIN ブロックなし | INVALID_PARAMETER_ERROR | [uc_e2.md](uc_e2.md) |
| UC-E3 | PAN 不正（null/空/桁数/非数字） | INVALID_PARAMETER_ERROR | [uc_e3.md](uc_e3.md) |
| UC-E4 | コントロール nibble 不正（PAN/Kwp 誤り） | UNKNOWN_ERROR | [uc_e4.md](uc_e4.md) |
| UC-E5 | その他例外 | UNKNOWN_ERROR | [uc_e5.md](uc_e5.md) |
