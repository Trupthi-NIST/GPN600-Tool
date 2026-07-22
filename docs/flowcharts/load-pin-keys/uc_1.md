# LoadPinKeysAsync -- UC-1: 正常完了（Ke・Kwp 自動生成）

## What This UC Does

**keHex・kwpHex を省略して呼び出した場合、Ke と Kwp を乱数自動生成し、CGS→CGT の順に注入して成功する。**

- Precondition: デバイス接続済み。Km 注入済み（`InjectMasterKeyAsync` 完了）。
- Postcondition: `_currentKwp` に Kwp が保存される。`_lastEncryptedPinBlock` がクリアされる。デバイス側に Ke・Kwp が注入済み。

## Flowchart

```mermaid
flowchart TD
    Start(["LoadPinKeysAsync(masterKeyHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK_CONN["接続チェック OK"]
        CHECK_KM["Km 形式チェック OK (32 hex)"]
        KE_AUTO["keHex 省略 → Ke を乱数生成<br/>(GenerateRandomKey 16バイト)"]
        INJECT_KE["EncryptAndInjectKeyAsync<br/>(Km, null→Ke_rand, 0x53)"]
        KWP_AUTO["kwpHex 省略 → Kwp を乱数生成<br/>(GenerateRandomKey 16バイト)"]
        INJECT_KWP["EncryptAndInjectKeyAsync<br/>(Ke_rand, null→Kwp_rand, 0x54)"]
        STORE["StoreKwp(Kwp_rand)<br/>ClearLastEncryptedPinBlock()"]
        LOG_DONE[/"=== Load PIN Keys Completed === ログ出力"/]
    end

    subgraph L3_CRYPTO ["Layer 3 -- Tr31Aes128Crypto"]
        TR31_KE["EncryptKeKeyAes128(Km, Ke)<br/>→ TR-31 D0144K1AD00N0000"]
        TR31_KWP["EncryptKwpKeyAes128(Ke, Kwp)<br/>→ TR-31 D0144D0AB00N0000"]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        CGS[/"ExecuteCommand(CG 53H + TR31_Ke)<br/>← positive response"/]
        CGT[/"ExecuteCommand(CG 54H + TR31_Kwp)<br/>← positive response"/]
    end

    Return(["return Success=true, NO_ERROR"])

    Start --> CHECK_CONN --> CHECK_KM --> KE_AUTO
    KE_AUTO --> INJECT_KE --> TR31_KE --> CGS --> KWP_AUTO
    KWP_AUTO --> INJECT_KWP --> TR31_KWP --> CGT --> STORE --> LOG_DONE --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **なぜ keHex が省略できるか?** | `EncryptAndInjectKeyAsync` が `keyToInject == null` のとき `Aes128Crypto.GenerateRandomKey(16)` で乱数生成する（`DeviceManager.cs:910`） |
| **CGS のヘッダはどれか?** | `Tr31Aes128Crypto.EncryptKeKeyAes128` が生成する `D0144K1AD00N0000`（`Tr31Aes128Crypto.cs:29`） |
| **CGT のヘッダはどれか?** | `Tr31Aes128Crypto.EncryptKwpKeyAes128` が生成する `D0144D0AB00N0000`（`Tr31Aes128Crypto.cs:44`） — Kwa と同じヘッダ（チームで確認済み） |
| **Kwp はいつまで保持されるか?** | 切断（`ClearStoredKeys`）または次回 `LoadPinKeysAsync` 呼び出しまで（`DeviceManager.cs:35`） |
| **CGS・CGT のパラメータコードは何か?** | CGS = 0x53、CGT = 0x54。コマンド形式は `'C' 'G' <paramCode> + TR-31`（`DeviceManager.cs:931`） |

## Annotations

- Precondition: `IsConnected == true`、Km デバイス注入済み
- Postcondition: `_currentKwp != null`、`_lastEncryptedPinBlock == null`
- Verification test: ハードウェアテスト待ち
