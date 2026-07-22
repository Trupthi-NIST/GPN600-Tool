# ExecuteAuthenticationSequenceAsync -- UC-E5: CG8 ネガティブ応答（Km消去リスク）

## What This UC Does

**Step 4（CG8）でデバイスがネガティブ応答を返した場合、警告ログを出力してシーケンスを中断する。3回連続発生でデバイス内の Km が消去されデバイスが永久ロックされる。**

- Precondition: `IsConnected == true`。CGQ / CGR / CG7 は成功済み。CG8 送信後にデバイスがネガティブ応答
- Postcondition: デバイス側に Ke / Kwa は書き込み済み。RndDt_B / mixed / encrypted は SecureClear 済み。**累積3回のネガティブで Km 消去・デバイスブリック**

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteAuthenticationSequenceAsync<br/>(CG7成功 RndDt_A取得後)"])

    subgraph L2_CG8 ["Layer 2 -- Step 4: ExecuteMutualAuthenticationAsync"]
        GEN_B["GenerateRandomKey(16) → RndDt_B"]
        MIX["MixDataInterleaved(RndDt_B, RndDt_A)<br/>32バイト"]
        ENC["AES-ECB暗号化(Kwa, mixed32)"]
        SEND[/"'C''G'0x38 + encrypted32 送信<br/>← ネガティブ応答 'N'pXXX"/]
        CHK_NEG{"ErrorCode == 0x0100?"}
        WARN["WARN ログ: CG8 returned negative.<br/>THREE consecutive failures will ERASE Km.<br/>Do not retry without verifying the cause."]
    end

    subgraph L2_FINALLY ["Layer 2 -- finally (ExecuteMutualAuthenticationAsync)"]
        SC1["SecureClear(rndDtB, mixed, encryptedChallenge, decryptedResponse)"]
    end

    subgraph L2_OUTER_FINALLY ["Layer 2 -- finally (ExecuteAuthenticationSequenceAsync)"]
        SC2["SecureClear(masterKeyBytes, kwaBytes, rndDtA 等)"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0100,<br/>WARNING: 累積3回でKm消去"])

    Start --> GEN_B --> MIX --> ENC --> SEND --> CHK_NEG
    CHK_NEG -->|"Yes"| WARN --> SC1 --> SC2 --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **Km 消去の条件は?** | CG8 のネガティブ応答が**3回連続**（§7.2）。本関数はカウンタを保持しない — UI/呼び出し元が回数を管理する必要がある |
| **なぜ自動リトライを行わないか?** | 1回の不正 CG8 がカウントを進めるため、原因不明のまま再試行すると Km 消去リスクが高まる（`DeviceManager.cs:1024-1025`） |
| **CG8 ネガティブ時の警告はどこで出力されるか?** | `DeviceManager.cs:1055-1061` — `NEGATIVE_RESPONSE_ERROR` のみ特別警告ログを出力 |
| **この UC 後に再試行は可能か?** | 可能だが、その前に必ず Km の値・Ke の値・Kwa の生成を再確認すること。再認証前に再接続（Disconnect → Connect）を推奨 |
| **SecureClear の2段階は何故か?** | `ExecuteMutualAuthenticationAsync` の `finally`（内側）と `ExecuteAuthenticationSequenceAsync` の `finally`（外側）がそれぞれ独立したバイト配列を消去する（`DeviceManager.cs:1109-1115`, `DeviceManager.cs:893-899`） |

## Annotations

- Precondition: CGQ/CGR/CG7 成功済み、CG8 ネガティブ応答
- Postcondition: `_currentKe` / `_currentKwa` 保持。RndDt_B 等 SecureClear 済み。**累積3回でKm消去**
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §7.2（Km 消去条件）
