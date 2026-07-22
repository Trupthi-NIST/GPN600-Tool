# execute-offline-pin-test -- UC-E2: フェーズA EMVコマンド失敗

## What This UC Does

**EMV Level-2コマンドシーケンスのいずれか（Cn0/Cn6/CnZ/CnB/CnC/CnQ）がエラーを返した場合、または CnQ 応答のパースに失敗した場合に即座に終了する。**

- Precondition: デバイス接続済み。ICCカードが挿入済みだが何らかのコマンドが失敗する
- Postcondition: `PinTestResult.Success == false`、`Message` に失敗コマンド名とエラー詳細が設定される

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteOfflinePinTestAsync()"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        subgraph PHASE_A ["Phase A -- ExecuteEMVLevel2Commands"]
            CN0[/"Cn0 (43 6E 30): メモリ初期化"/]
            CHK_CN0{"Cn0成功?"}
            CN6[/"Cn6 (43 6E 36 + 日時): 日時設定"/]
            CHK_CN6{"Cn6成功?"}
            CNZ[/"CnZ (43 6E 5A + TLV): 端末設定"/]
            CHK_CNZ{"CnZ成功?"}
            NOTE_CNA["CnA は別UC参照 (UC-E1)"]
            CNB[/"CnB: カードデータ読出し"/]
            CHK_CNB{"CnB成功?"}
            CNC[/"CnC: CAPK設定"/]
            CHK_CNC{"CnC成功?"}
            CNQ[/"CnQ: トランザクション情報取得"/]
            CHK_CNQ{"CnQ成功?"}
            PARSE["ParseTransactionInfo()"]
            CHK_PARSE{"パース成功?<br/>(応答 >= 14バイト)"}
            SET_ERR["result.Message に<br/>エラー詳細を設定<br/>return false"]
        end
    end

    RETURN_FAIL(["return PinTestResult { Success = false }"])

    Start --> CN0 --> CHK_CN0
    CHK_CN0 -->|"NG"| SET_ERR
    CHK_CN0 -->|"OK"| CN6 --> CHK_CN6
    CHK_CN6 -->|"NG"| SET_ERR
    CHK_CN6 -->|"OK"| CNZ --> CHK_CNZ
    CHK_CNZ -->|"NG"| SET_ERR
    CHK_CNZ -->|"OK"| NOTE_CNA --> CNB --> CHK_CNB
    CHK_CNB -->|"NG"| SET_ERR
    CHK_CNB -->|"OK"| CNC --> CHK_CNC
    CHK_CNC -->|"NG"| SET_ERR
    CHK_CNC -->|"OK"| CNQ --> CHK_CNQ
    CHK_CNQ -->|"NG"| SET_ERR
    CHK_CNQ -->|"OK"| PARSE --> CHK_PARSE
    CHK_PARSE -->|"NG"| SET_ERR
    SET_ERR --> RETURN_FAIL
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **各コマンドの失敗判定基準は?** | `DeviceCommandResult.Success == false` すなわち P/Invokeエラーか Negative Response (`PinService.cs:137,159,185,233,244,254`) |
| **CnQ のパース失敗条件は?** | 応答データが null または 14バイト未満（ヘッダ5 + TVR5 + TSI2 + PinTries1 + PinReq1 = 14）(`PinService.cs:560-562`) |
| **EMV例外（`catch`）はフェーズA内で発生するか?** | はい。`ExecuteEMVLevel2Commands` は独自の `try/catch` を持ち、例外時は `result.Message = "EMV Level2 exception: ..."` を設定して `false` を返す (`PinService.cs:278`) |
| **CnA失敗（アプリなし以外のエラー）はどう扱うか?** | `responseA.Success == false` の場合は `result.Message = "Payment application search failed: ..."` を設定して即 `return false`。リトライしない (`PinService.cs:210-214`) |

## Annotations

- Precondition: デバイス接続済み
- Postcondition: `PinTestResult.Success == false`、フェーズBは実行されない
