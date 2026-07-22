# ExecuteAuthenticationSequenceAsync -- UC-E4: CG7 失敗または応答長不足

## What This UC Does

**Step 3（CG7）でデバイスがネガティブ応答を返す、またはポジティブ応答が21バイト未満の場合にシーケンスを中断する。**

- Precondition: `IsConnected == true`。CGQ / CGR は成功済み。CG7 でエラーまたは短応答
- Postcondition: `_currentKe` と `_currentKwa` は Step 1-2 の時点の値のまま。CG8 は実行されない。全バイト列は SecureClear 済み

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteAuthenticationSequenceAsync<br/>(CGQ/CGR 成功後)"])

    subgraph L2_CG7 ["Layer 2 -- Step 3: CG7 (RequestChallengeDataAsync)"]
        SEND_CG7[/"'C''G'0x37 送信"/]
        CHK_CG7_OK{"CG7 成功?"}
        CHK_LEN{"応答 >= 21バイト?"}
        DEC["AES-ECB復号(Kwa, response[5..20])"]
    end

    FINALLY_NEG["finally: SecureClear"]
    FINALLY_SHORT["finally: SecureClear"]

    RET_NEG(["return (CG7失敗結果)<br/>ErrorCode=0x0100"])
    RET_SHORT(["return INVALID_DATA_ERROR(0x0017)<br/>\"CG7 response too short\""])

    Start --> SEND_CG7 --> CHK_CG7_OK
    CHK_CG7_OK -->|"No"| FINALLY_NEG --> RET_NEG
    CHK_CG7_OK -->|"Yes"| CHK_LEN
    CHK_LEN -->|"No"| FINALLY_SHORT --> RET_SHORT
    CHK_LEN -->|"Yes"| DEC
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **CG7 の期待応答形式は?** | `'P''G''7' st1 st0` + 16バイト暗号化 RndDt_A = 合計21バイト（`DeviceManager.cs:977`） |
| **応答長チェックはどこで行われるか?** | `DeviceManager.cs:988-992` — `result.ResponseData.Length < 21` |
| **応答長不足の ErrorCode は?** | `INVALID_DATA_ERROR = 0x0017`（`DeviceManager.cs:990`） |
| **CG7 失敗時に CG8 は実行されるか?** | されない。`RequestChallengeDataAsync` の失敗結果が `challengeResult` として返され、`if (!challengeResult.Success) return` で中断（`DeviceManager.cs:864-865`） |
| **CG7 失敗は Km 消去リスクがあるか?** | ない。Km 消去リスクは CG8 のネガティブ応答に限る（§7.2） |

## Annotations

- Precondition: CGQ/CGR 成功済み、CG7 失敗または応答短
- Postcondition: CG8 未実行。`_currentKe` / `_currentKwa` 保持
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §7.1
