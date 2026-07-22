# ExecuteAuthenticationSequenceAsync -- overview

## What This API Does (One Sentence)

**CGQ → CGR → CG7 → CG8 の4ステップ相互認証シーケンスを実行し、デバイスの真正性を確認する。**

- CG8 のネガティブ応答が3回連続するとデバイス内の Km が消去され永久ロックされる（§7.2）。自動リトライは絶対に行わない
- keHex / kwaHex を省略した場合は `GenerateRandomKey(16)` でフレッシュなランダム鍵を生成する（§3.8 要件）
- 全シーケンスはデバイス側1分タイムアウト内に完了させる必要がある。コマンド毎のタイムアウトは 5000ms（`DeviceManager.cs:22`）
- 成功後は `_currentKe` に Ke を保持し、後続の PIN 鍵ロードで再利用する（`DeviceManager.cs:29`）

## High-Level Flow

1. 接続状態・masterKeyHex / keHex / kwaHex の形式検証
2. **Step 1 — CGQ（0x51）**: Ke を Km 下に TR-31 ラップして注入。`_currentKe` に保存
3. **Step 2 — CGR（0x52）**: Kwa を Ke 下に TR-31 ラップして注入。`_currentKwa` に保存
4. **Step 3 — CG7（0x37）**: デバイスから AES-ECB(Kwa, RndDt_A) を受信し復号
5. **Step 4 — CG8（0x38）**: RndDt_B を生成、[B0,A0,B1,A1,...] インターリーブ、AES-ECB(Kwa) で暗号化して送信。デバイス応答で AES-ECB(Kwa, RndDt_B) を復号し RndDt_B をバイト比較
6. `finally`: masterKeyBytes / providedKe / providedKwa / kwaBytes / rndDtA を SecureClear（Ke は保持）

## Flowchart

```mermaid
flowchart TD
    START(["ExecuteAuthenticationSequenceAsync<br/>(masterKeyHex, keHex, kwaHex)"])

    subgraph L2_GUARD ["Layer 2 -- DeviceManager (検証)"]
        CHK_CONN{"接続済みか?"}
        CHK_KM{"masterKeyHex = 32文字16進か?"}
        CHK_KE{"keHex 指定かつ不正か?"}
        CHK_KWA{"kwaHex 指定かつ不正か?"}
        CONV_KM["HexStringToBytes(masterKeyHex)"]
    end

    subgraph L2_CGQ ["Layer 2 -- Step 1: CGQ (0x51)"]
        CGQ_INJECT["EncryptAndInjectKeyAsync<br/>(masterKeyBytes, providedKe, 0x51, Ke)<br/>TR-31ヘッダ: D0144K1AD00N0000"]
        CHK_CGQ{"CGQ 成功?"}
        STORE_KE["StoreKe(keBytes) → _currentKe"]
    end

    subgraph L2_CGR ["Layer 2 -- Step 2: CGR (0x52)"]
        CGR_INJECT["EncryptAndInjectKeyAsync<br/>(keBytes, providedKwa, 0x52, Kwa)<br/>TR-31ヘッダ: D0144D0AB00N0000"]
        CHK_CGR{"CGR 成功?"}
        STORE_KWA["StoreKwa(kwaBytes) → _currentKwa"]
    end

    subgraph L2_CG7 ["Layer 2 -- Step 3: CG7 (0x37)"]
        CG7_REQ["RequestChallengeDataAsync(kwaBytes)<br/>コマンド: 'C''G'0x37"]
        CHK_CG7_OK{"CG7 成功?"}
        CHK_CG7_LEN{"応答 >= 21バイト?"}
        DEC_RNDA["AES-ECB復号(Kwa, encrypted[5..20])<br/>→ RndDt_A (16バイト)"]
    end

    subgraph L2_CG8 ["Layer 2 -- Step 4: CG8 (0x38)"]
        GEN_RNDB["GenerateRandomKey(16) → RndDt_B"]
        MIX["MixDataInterleaved(RndDt_B, RndDt_A)<br/>[B0,A0,B1,A1,...,B15,A15] = 32バイト"]
        ENC_MIX["AES-ECB暗号化(Kwa, mixed32)"]
        CG8_SEND["ExecuteCommand: 'C''G'0x38 + encrypted32"]
        CHK_CG8_OK{"CG8 成功?"}
        CHK_CG8_LEN{"応答 >= 21バイト?"}
        DEC_RNDB["AES-ECB復号(Kwa, response[5..20])<br/>→ decryptedRndB"]
        CMP_RNDB{"decryptedRndB == RndDt_B?"}
        LOG_SUCC["SUCC: Device is genuine"]
    end

    FINALLY["finally: SecureClear<br/>(masterKeyBytes, providedKe, providedKwa,<br/>kwaBytes, rndDtA)"]

    RET_NOT_CONN(["return DEVICE_NOT_CONNECTED_ERROR(0x0003)"])
    RET_INV_KM(["return INVALID_PARAMETER_ERROR(0x0012)"])
    RET_INV_KE(["return INVALID_PARAMETER_ERROR(0x0012)"])
    RET_INV_KWA(["return INVALID_PARAMETER_ERROR(0x0012)"])
    RET_CGQ_FAIL(["return (CGQ失敗結果) 0x0100等"])
    RET_CGR_FAIL(["return (CGR失敗結果) 0x0100等"])
    RET_CG7_FAIL(["return (CG7失敗結果) 0x0100等"])
    RET_CG7_SHORT(["return INVALID_DATA_ERROR(0x0017)"])
    RET_CG8_NEG(["return (CG8 ネガティブ) 0x0100<br/>WARNING: 3回連続でKm消去"])
    RET_CG8_SHORT(["return INVALID_DATA_ERROR(0x0017)"])
    RET_MISMATCH(["return INVALID_DATA_ERROR(0x0017)<br/>RndDt_B不一致: デバイス偽物疑い"])
    RET_OK(["return Success=true, ErrorCode=0x0000"])
    RET_EX(["return UNKNOWN_ERROR(0x0018)"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RET_NOT_CONN
    CHK_CONN -->|"Yes"| CHK_KM
    CHK_KM -->|"No"| RET_INV_KM
    CHK_KM -->|"Yes"| CHK_KE
    CHK_KE -->|"指定かつ不正"| RET_INV_KE
    CHK_KE -->|"OK"| CHK_KWA
    CHK_KWA -->|"指定かつ不正"| RET_INV_KWA
    CHK_KWA -->|"OK"| CONV_KM

    CONV_KM --> CGQ_INJECT
    CGQ_INJECT --> CHK_CGQ
    CHK_CGQ -->|"No"| FINALLY
    FINALLY -->|"CGQ失敗"| RET_CGQ_FAIL
    CHK_CGQ -->|"Yes"| STORE_KE

    STORE_KE --> CGR_INJECT
    CGR_INJECT --> CHK_CGR
    CHK_CGR -->|"No"| FINALLY
    FINALLY -->|"CGR失敗"| RET_CGR_FAIL
    CHK_CGR -->|"Yes"| STORE_KWA

    STORE_KWA --> CG7_REQ
    CG7_REQ --> CHK_CG7_OK
    CHK_CG7_OK -->|"No"| FINALLY
    FINALLY -->|"CG7失敗"| RET_CG7_FAIL
    CHK_CG7_OK -->|"Yes"| CHK_CG7_LEN
    CHK_CG7_LEN -->|"No"| FINALLY
    FINALLY -->|"応答短"| RET_CG7_SHORT
    CHK_CG7_LEN -->|"Yes"| DEC_RNDA

    DEC_RNDA --> GEN_RNDB
    GEN_RNDB --> MIX --> ENC_MIX --> CG8_SEND
    CG8_SEND --> CHK_CG8_OK
    CHK_CG8_OK -->|"No (0x0100)"| FINALLY
    FINALLY -->|"CG8ネガティブ"| RET_CG8_NEG
    CHK_CG8_OK -->|"Yes"| CHK_CG8_LEN
    CHK_CG8_LEN -->|"No"| FINALLY
    FINALLY -->|"応答短"| RET_CG8_SHORT
    CHK_CG8_LEN -->|"Yes"| DEC_RNDB
    DEC_RNDB --> CMP_RNDB
    CMP_RNDB -->|"不一致"| FINALLY
    FINALLY -->|"不一致"| RET_MISMATCH
    CMP_RNDB -->|"一致"| LOG_SUCC
    LOG_SUCC --> FINALLY
    FINALLY -->|"正常完了"| RET_OK

    CGQ_INJECT -->|"例外"| FINALLY
    FINALLY -->|"例外"| RET_EX
```

## Use Case Index

| UC | Title | Outcome | File |
|----|-------|---------|------|
| UC-1 | 正常認証（keHex/kwaHex 自動生成） | `Success=true, 0x0000` | [uc_1.md](uc_1.md) |
| UC-E1 | デバイス未接続 | `DEVICE_NOT_CONNECTED_ERROR(0x0003)` | [uc_e1.md](uc_e1.md) |
| UC-E2 | masterKeyHex 不正 | `INVALID_PARAMETER_ERROR(0x0012)` | [uc_e2.md](uc_e2.md) |
| UC-E3 | CGQ または CGR 失敗（Ke/Kwa 注入エラー） | `NEGATIVE_RESPONSE_ERROR(0x0100)` | [uc_e3.md](uc_e3.md) |
| UC-E4 | CG7 失敗または応答長不足 | `0x0100 / INVALID_DATA_ERROR(0x0017)` | [uc_e4.md](uc_e4.md) |
| UC-E5 | CG8 ネガティブ応答（Km消去リスク） | `NEGATIVE_RESPONSE_ERROR(0x0100)` | [uc_e5.md](uc_e5.md) |
| UC-E6 | CG8 RndDt_B 不一致（デバイス偽物疑い） | `INVALID_DATA_ERROR(0x0017)` | [uc_e6.md](uc_e6.md) |
| UC-E7 | 例外発生 | `UNKNOWN_ERROR(0x0018)` | [uc_e7.md](uc_e7.md) |
