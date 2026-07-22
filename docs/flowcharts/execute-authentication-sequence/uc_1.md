# ExecuteAuthenticationSequenceAsync -- UC-1: 正常認証（keHex/kwaHex 自動生成）

## What This UC Does

**有効な masterKeyHex を与え、Ke/Kwa を自動生成して CGQ → CGR → CG7 → CG8 を全て完了し、デバイスの真正性を確認して `Success=true` を返す。**

- Precondition: `IsConnected == true`。Km 注入済み。masterKeyHex が正しい Km と一致。keHex/kwaHex は null（自動生成）
- Postcondition: `_currentKe` に Ke が保存。`_currentKwa` に Kwa が保存。masterKeyBytes / providedKe / providedKwa / kwaBytes / rndDtA は SecureClear 済み

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteAuthenticationSequenceAsync<br/>(masterKeyHex, null, null)"])

    subgraph L2_GUARD ["Layer 2 -- DeviceManager"]
        CHK["接続・masterKeyHex 検証 OK"]
        CONV["HexStringToBytes(masterKeyHex) → masterKeyBytes"]
    end

    subgraph L2_CGQ ["Layer 2 -- Step 1: CGQ"]
        GEN_KE["GenerateRandomKey(16) → keBytes"]
        ENC_KE["EncryptKeKeyAes128(masterKeyBytes, keBytes)<br/>ヘッダ: D0144K1AD00N0000"]
        SEND_CGQ[/"'C''G'0x51 + TR-31 送信<br/>→ ポジティブ応答"/]
        STORE_KE["StoreKe(keBytes) → _currentKe"]
    end

    subgraph L2_CGR ["Layer 2 -- Step 2: CGR"]
        GEN_KWA["GenerateRandomKey(16) → kwaBytes"]
        ENC_KWA["EncryptKwaKeyAes128(keBytes, kwaBytes)<br/>ヘッダ: D0144D0AB00N0000"]
        SEND_CGR[/"'C''G'0x52 + TR-31 送信<br/>→ ポジティブ応答"/]
        STORE_KWA["StoreKwa(kwaBytes) → _currentKwa"]
    end

    subgraph L2_CG7 ["Layer 2 -- Step 3: CG7"]
        SEND_CG7[/"'C''G'0x37 送信<br/>← 応答: 'P''G''7' st1 st0 + 16バイト"/]
        DEC_A["AES-ECB復号(Kwa, response[5..20])<br/>→ RndDt_A (16バイト)"]
    end

    subgraph L2_CG8 ["Layer 2 -- Step 4: CG8"]
        GEN_B["GenerateRandomKey(16) → RndDt_B"]
        MIX["MixDataInterleaved(RndDt_B, RndDt_A)<br/>[B0,A0,B1,A1,...] 32バイト"]
        ENC_MIX["AES-ECB暗号化(Kwa, mixed32)"]
        SEND_CG8[/"'C''G'0x38 + encrypted32 送信<br/>← 応答: 'P''G''8' st1 st0 + AES-ECB(Kwa,RndDt_B)"/]
        DEC_B["AES-ECB復号(Kwa, response[5..20])<br/>→ decryptedRndB"]
        CMP["byte比較: decryptedRndB == RndDt_B"]
        LOG["SUCC: Device is genuine"]
    end

    FINALLY["finally: SecureClear<br/>(masterKeyBytes, kwaBytes, rndDtA, rndDtB, mixed)"]
    Return(["return Success=true, ErrorCode=0x0000"])

    Start --> CHK --> CONV
    CONV --> GEN_KE --> ENC_KE --> SEND_CGQ --> STORE_KE
    STORE_KE --> GEN_KWA --> ENC_KWA --> SEND_CGR --> STORE_KWA
    STORE_KWA --> SEND_CG7 --> DEC_A
    DEC_A --> GEN_B --> MIX --> ENC_MIX --> SEND_CG8 --> DEC_B --> CMP --> LOG
    LOG --> FINALLY --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **なぜ keHex / kwaHex を省略するのか?** | §3.8 でデバイスは既知の鍵を拒否する。フレッシュランダム生成が安全（`DeviceManager.cs:810-812`） |
| **CGQ の TR-31 ヘッダは CGR と異なるか?** | 異なる。CGQ(Ke) は `D0144K1AD00N0000`、CGR(Kwa) は `D0144D0AB00N0000`（`DeviceManager.cs:921-929`） |
| **CG8 で送信するデータのサイズは?** | `'C''G'0x38` (3バイト) + AES-ECB暗号化済み32バイト = 35バイト（`DeviceManager.cs:1045-1049`） |
| **MixDataInterleaved の計算式は?** | `mixed[2i] = RndDt_B[i]`、`mixed[2i+1] = RndDt_A[i]` for i=0..15（`DeviceManager.cs:1120-1131`） |
| **_currentKe はいつ消去されるか?** | `DisconnectDeviceAsync` 内の `ClearStoredKeys()` 呼び出し時（`DeviceManager.cs:178`） |
| **全シーケンスのタイムアウトは?** | デバイス側 1分（§7.2）。コマンド毎は 5000ms（`DeviceManager.cs:22`） |

## Annotations

- Precondition: `IsConnected == true`、Km 注入済み、masterKeyHex がデバイス内 Km と一致
- Postcondition: `_currentKe` = Ke（保持）。`Success=true`
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.4, §6.5, §7.1, §7.2
