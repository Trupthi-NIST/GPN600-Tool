# LoadPinKeysAsync -- overview

## What This API Does (One Sentence)

**Km で Ke をラップして CGS 注入し、Ke で Kwp をラップして CGT 注入する 2 段階の PIN 鍵ロード操作。**

- Ke（PIN 用暗号化鍵）は D0144K1AD00N0000 ヘッダの TR-31 ブロックとして CGS で注入される
- Kwp（PIN ラッピング鍵）は D0144D0AB00N0000 ヘッダの TR-31 ブロックとして CGT で注入される
- 成功後、Kwp はホスト側の `_currentKwp` に保持され、後段の `DecryptPinBlock` で使用される

## High-Level Flow

1. 接続チェック・パラメータ検証
2. Ke 生成（省略時は乱数生成）、TR-31 ラップ（Km を KBPK として使用）、CGS 送信
3. Kwp 生成（省略時は乱数生成）、TR-31 ラップ（Ke を KBPK として使用）、CGT 送信
4. Kwp をホスト側フィールドに保存、旧 PIN ブロックをクリア

## Flowchart

```mermaid
flowchart TD
    START(["LoadPinKeysAsync(masterKeyHex, keHex, kwpHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager (async orchestration)"]
        CHK_CONN{"接続済みか?"}
        CHK_KM{"Km 形式が有効か?<br/>(32 hex, non-null)"}
        CHK_KE{"keHex が指定済みか?"}
        VALID_KE{"Ke 形式が有効か?<br/>(32 hex)"}
        LOG_START[/"=== Load PIN Keys Started === をログ出力"/]
        INJECT_KE["EncryptAndInjectKeyAsync<br/>(masterKeyBytes, providedKe, 0x53, Ke)"]
        CHK_KE_OK{"Ke 注入成功か?"}
        INJECT_KWP["EncryptAndInjectKeyAsync<br/>(keBytes, providedKwp, 0x54, Kwp)"]
        CHK_KWP_OK{"Kwp 注入成功か?"}
        STORE_KWP["StoreKwp(kwpBytes)<br/>ClearLastEncryptedPinBlock()"]
        LOG_OK[/"=== Load PIN Keys Completed === をログ出力"/]
    end

    subgraph L3_CRYPTO ["Layer 3 -- Tr31Aes128Crypto + Aes128Crypto"]
        TR31_KE["EncryptKeKeyAes128(Km, Ke)<br/>→ 144バイト TR-31 ASCII ブロック"]
        TR31_KWP["EncryptKwpKeyAes128(Ke, Kwp)<br/>→ 144バイト TR-31 ASCII ブロック"]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper P/Invoke"]
        EXEC_CGS[/"ExecuteCommand(CG 53H + TR-31)<br/>→ CGS コマンド送信"/]
        EXEC_CGT[/"ExecuteCommand(CG 54H + TR-31)<br/>→ CGT コマンド送信"/]
    end

    RET_OK(["return Success=true, NO_ERROR"])
    RET_CONN(["return DEVICE_NOT_CONNECTED_ERROR"])
    RET_PARAM_KM(["return INVALID_PARAMETER_ERROR (Km)"])
    RET_PARAM_KE(["return INVALID_PARAMETER_ERROR (Ke)"])
    RET_CGS_FAIL(["return keResult (CGS failure)"])
    RET_CGT_FAIL(["return kwpResult (CGT failure)"])
    RET_EX(["return UNKNOWN_ERROR (exception)"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RET_CONN
    CHK_CONN -->|"Yes"| CHK_KM
    CHK_KM -->|"Invalid"| RET_PARAM_KM
    CHK_KM -->|"Valid"| CHK_KE
    CHK_KE -->|"Yes"| VALID_KE
    VALID_KE -->|"Invalid"| RET_PARAM_KE
    VALID_KE -->|"Valid"| LOG_START
    CHK_KE -->|"No (auto-generate)"| LOG_START
    LOG_START --> INJECT_KE
    INJECT_KE --> TR31_KE --> EXEC_CGS --> CHK_KE_OK
    CHK_KE_OK -->|"Fail"| RET_CGS_FAIL
    CHK_KE_OK -->|"OK"| INJECT_KWP
    INJECT_KWP --> TR31_KWP --> EXEC_CGT --> CHK_KWP_OK
    CHK_KWP_OK -->|"Fail"| RET_CGT_FAIL
    CHK_KWP_OK -->|"OK"| STORE_KWP --> LOG_OK --> RET_OK
    LOG_START -.->|"exception"| RET_EX
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 正常完了（Ke・Kwp 自動生成） | SUCCESS | [uc_1.md](uc_1.md) |
| UC-E1 | 未接続 | DEVICE_NOT_CONNECTED_ERROR | [uc_e1.md](uc_e1.md) |
| UC-E2 | Km 形式不正 | INVALID_PARAMETER_ERROR | [uc_e2.md](uc_e2.md) |
| UC-E3 | Ke 形式不正 | INVALID_PARAMETER_ERROR | [uc_e3.md](uc_e3.md) |
| UC-E4 | Kwp 形式不正 | INVALID_PARAMETER_ERROR | [uc_e4.md](uc_e4.md) |
| UC-E5 | CGS 失敗（デバイス拒否） | NEGATIVE_RESPONSE_ERROR | [uc_e5.md](uc_e5.md) |
| UC-E6 | CGT 失敗（デバイス拒否） | NEGATIVE_RESPONSE_ERROR | [uc_e6.md](uc_e6.md) |
| UC-E7 | 例外 | UNKNOWN_ERROR | [uc_e7.md](uc_e7.md) |
