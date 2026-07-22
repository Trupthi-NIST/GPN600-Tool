# ExecuteAuthenticationSequenceAsync -- UC-E6: CG8 RndDt_B 不一致（デバイス偽物疑い）

## What This UC Does

**CG8 がポジティブ応答を返したが、デバイスから受け取った AES-ECB(Kwa, RndDt_B) を復号した値がホスト生成の RndDt_B とバイト不一致の場合、`INVALID_DATA_ERROR` を返す。デバイスが偽物である可能性を示す。**

- Precondition: `IsConnected == true`。CGQ / CGR / CG7 成功済み。CG8 はポジティブ応答だが、応答内の暗号化 RndDt_B が不正
- Postcondition: `Success=false` を返す。Km 消去カウンタには加算されない（CG8 ポジティブ応答のため）

## Flowchart

```mermaid
flowchart TD
    Start(["CG8 ポジティブ応答受信後"])

    subgraph L2_CG8 ["Layer 2 -- ExecuteMutualAuthenticationAsync"]
        CHK_LEN{"応答 >= 21バイト?"}
        EXTRACT["response[5..20] = encryptedRndB (16バイト)"]
        DEC["AES-ECB復号(Kwa, encryptedRndB)<br/>→ decryptedRndB"]
        CMP{"for i=0..15:<br/>decryptedRndB[i] == RndDt_B[i]?"}
        ERR_LOG["ERROR ログ: mismatch at byte i<br/>expected/got<br/>Device may not be genuine"]
        FAIL_RESULT["DeviceCommandResult<br/>Success=false<br/>ErrorCode=INVALID_DATA_ERROR(0x0017)<br/>ErrorMessage: RndDt_B verification mismatch"]
    end

    subgraph L2_FINALLY ["Layer 2 -- finally"]
        SC["SecureClear(rndDtB, mixed, encryptedChallenge, decryptedResponse)"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0017"])

    Start --> CHK_LEN
    CHK_LEN -->|"Yes"| EXTRACT --> DEC --> CMP
    CMP -->|"不一致（最初の不一致バイトで即時）"| ERR_LOG --> FAIL_RESULT --> SC --> Return
    CHK_LEN -->|"No"| SC
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **どのような原因で RndDt_B 不一致が起きるか?** | (1) デバイスが偽物で正しい Kwa を持たない、(2) Kwa の注入（CGR）で別の値を使った、(3) ビット化けによる誤り |
| **不一致の検出ロジックは?** | `DeviceManager.cs:1075-1090` — `for (int i = 0; i < 16; i++)` ループで最初の不一致バイトをログに出力して即 `return` |
| **CG8 ポジティブ応答の形式は?** | `'P''G''8' st1 st0` + AES-ECB(Kwa, RndDt_B) 16バイト = 合計21バイト（`DeviceManager.cs:1065`） |
| **この場合 Km 消去カウンタは進むか?** | 進まない。CG8 はポジティブ応答を返しており、消去カウントはネガティブ応答のみ（§7.2） |
| **ErrorCode が 0x0017 の理由は?** | デバイスの応答データが不正（期待値と一致しない）であるため `INVALID_DATA_ERROR`（`DeviceManager.cs:1083-1088`） |

## Annotations

- Precondition: CGQ/CGR/CG7 成功済み、CG8 ポジティブ応答だが RndDt_B 不一致
- Postcondition: Km 消去なし。RndDt_B 等 SecureClear 済み。デバイスの真正性確認失敗
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §7.2
