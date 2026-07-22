# execute-offline-pin-test -- overview

## What This API Does (One Sentence)

**ICCカードに対してEMV Level-2トランザクション（7コマンド）を実行し、続けてオフラインPINフロー（Cp0 → Cp1ポーリング → CnF）でPINをカード内で検証する。**

- カード未検出（アプリ0件）の場合は最大5回まで自動リトライする
- CnQでオフラインPINが必要と判定された場合のみ完全なPINフローに進む
- フェーズAとフェーズBは内部で明確に分離されており、フェーズA失敗時にフェーズBは実行されない

## High-Level Flow

1. `Task.Run` でバックグラウンドスレッドに移行
2. フェーズA: `ExecuteEMVLevel2Commands` — Cn0/Cn6/CnZ/CnA/CnB/CnC/CnQ を順次実行
3. CnA応答が「アプリ0件」の場合、500ms待機して最大5回まで再試行
4. フェーズB: `ExecuteOfflinePinFlow` — Cp0でPINPADをオープン、Cp1ポーリングでEnterを待機、CnFでPINをICCに照合
5. CnF応答（`0x50`=成功 / `0x4E`=失敗）を解析して `PinTestResult` を返す

## Flowchart

```mermaid
flowchart TD
    START(["ExecuteOfflinePinTestAsync()"])

    subgraph L2_Service ["Layer 2 -- PinService (EMV Orchestration)"]
        INIT["PinTestResult を初期化<br/>retryCount = 0"]
        CALL_EMV["ExecuteEMVLevel2Commands(result, 0x98)"]
        CHK_EMV{"EMV成功?"}
        CHK_NOAPP{"メッセージが<br/>'No applications found'?"}
        INC_RETRY["retryCount++"]
        CHK_MAXRETRY{"retryCount >= 5?"}
        SET_RETRY_MSG["失敗メッセージを設定<br/>(5回試行後)"]
        WAIT["500ms待機<br/>result を再初期化"]
        CALL_PIN["ExecuteOfflinePinFlow(result)"]

        subgraph PHASE_A ["Phase A -- ExecuteEMVLevel2Commands"]
            CN0[/"Cn0送信 (43 6E 30)<br/>メモリ初期化"/]
            CHK_CN0{"Cn0成功?"}
            CN6[/"Cn6送信 (43 6E 36 + 日時6B)<br/>日時設定 (Year-1900)"/]
            CHK_CN6{"Cn6成功?"}
            CNZ[/"CnZ送信 (43 6E 5A + TLV)<br/>端末設定 Caps: 60 98 C8"/]
            CHK_CNZ{"CnZ成功?"}
            CNA[/"CnA送信 (43 6E 41 + 5AID)<br/>アプリ探索"/]
            CHK_CNA{"CnA成功?"}
            PARSE_APP["ParseApplicationInfo()<br/>AID/Label/Priority 抽出"]
            CHK_APPS{"アプリ数 > 0?"}
            SELECT_APP["Applications[0] を選択"]
            CNB[/"CnB送信 (43 6E 42 + AID)<br/>カードデータ読出し"/]
            CHK_CNB{"CnB成功?"}
            CNC[/"CnC送信 (43 6E 43 + CAPK TLV)<br/>EMV設定 + CAPK送信"/]
            CHK_CNC{"CnC成功?"}
            CNQ[/"CnQ送信 (43 6E 51)<br/>トランザクション情報取得"/]
            CHK_CNQ{"CnQ成功?"}
            PARSE_TXN["ParseTransactionInfo()<br/>TVR/TSI/PinTriesRemaining/<br/>PinRequired 抽出"]
            CHK_TXN{"パース成功?"}
            PHASE_A_OK(["EMV Level-2完了<br/>→ フェーズBへ"])
        end

        subgraph PHASE_B ["Phase B -- ExecuteOfflinePinFlow"]
            CP0[/"Cp0送信 (43 70 30 00 04)<br/>PINPADオープン (オフライン)"/]
            CHK_CP0{"Cp0成功?"}
            POLLING["ExecutePinPolling()<br/>Cp1 最大600回×100ms"]
            CHK_POLL{"ポーリング成功?"}
            CNF[/"CnF送信 (43 6E 46)<br/>OfflinePINVerify"/]
            CHK_CNF{"CnF成功?"}
            CHECK_RESP{"応答[0]?"}
            PIN_OK["Success=true<br/>PIN検証成功"]
            PIN_FAIL["Success=false<br/>PIN不一致 or カードブロック"]
            PIN_UNKNOWN["Success=false<br/>不明な応答"]
        end
    end

    RETURN_OK(["return PinTestResult {Success=true}"])
    RETURN_FAIL(["return PinTestResult {Success=false}"])

    START --> INIT
    INIT --> CALL_EMV
    CALL_EMV --> CN0
    CN0 --> CHK_CN0
    CHK_CN0 -->|"NG"| RETURN_FAIL
    CHK_CN0 -->|"OK"| CN6
    CN6 --> CHK_CN6
    CHK_CN6 -->|"NG"| RETURN_FAIL
    CHK_CN6 -->|"OK"| CNZ
    CNZ --> CHK_CNZ
    CHK_CNZ -->|"NG"| RETURN_FAIL
    CHK_CNZ -->|"OK"| CNA
    CNA --> CHK_CNA
    CHK_CNA -->|"NG"| RETURN_FAIL
    CHK_CNA -->|"OK"| PARSE_APP
    PARSE_APP --> CHK_APPS
    CHK_APPS -->|"0件"| CHK_EMV
    CHK_APPS -->|"1件以上"| SELECT_APP
    SELECT_APP --> CNB
    CNB --> CHK_CNB
    CHK_CNB -->|"NG"| RETURN_FAIL
    CHK_CNB -->|"OK"| CNC
    CNC --> CHK_CNC
    CHK_CNC -->|"NG"| RETURN_FAIL
    CHK_CNC -->|"OK"| CNQ
    CNQ --> CHK_CNQ
    CHK_CNQ -->|"NG"| RETURN_FAIL
    CHK_CNQ -->|"OK"| PARSE_TXN
    PARSE_TXN --> CHK_TXN
    CHK_TXN -->|"NG"| RETURN_FAIL
    CHK_TXN -->|"OK"| PHASE_A_OK
    PHASE_A_OK --> CHK_EMV
    CHK_EMV -->|"成功"| CALL_PIN
    CHK_EMV -->|"失敗"| CHK_NOAPP
    CHK_NOAPP -->|"YES (アプリなし)"| INC_RETRY
    CHK_NOAPP -->|"NO (他エラー)"| RETURN_FAIL
    INC_RETRY --> CHK_MAXRETRY
    CHK_MAXRETRY -->|"YES"| SET_RETRY_MSG
    SET_RETRY_MSG --> RETURN_FAIL
    CHK_MAXRETRY -->|"NO"| WAIT
    WAIT --> CALL_EMV
    CALL_PIN --> CP0
    CP0 --> CHK_CP0
    CHK_CP0 -->|"NG"| RETURN_FAIL
    CHK_CP0 -->|"OK"| POLLING
    POLLING --> CHK_POLL
    CHK_POLL -->|"NG"| RETURN_FAIL
    CHK_POLL -->|"OK"| CNF
    CNF --> CHK_CNF
    CHK_CNF -->|"NG"| RETURN_FAIL
    CHK_CNF -->|"OK"| CHECK_RESP
    CHECK_RESP -->|"0x50 'P'"| PIN_OK
    CHECK_RESP -->|"0x4E 'N'"| PIN_FAIL
    CHECK_RESP -->|"その他"| PIN_UNKNOWN
    PIN_OK --> RETURN_OK
    PIN_FAIL --> RETURN_FAIL
    PIN_UNKNOWN --> RETURN_FAIL
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | オフラインPIN必須: PIN正解 | `PinTestResult { Success = true }` | [uc_1.md](uc_1.md) |
| UC-2 | オフラインPIN必須: PIN不一致 | `PinTestResult { Success = false }` (残試行あり) | [uc_2.md](uc_2.md) |
| UC-E1 | フェーズA: カード未検出（5回リトライ後）| `PinTestResult { Success = false }` | [uc_e1.md](uc_e1.md) |
| UC-E2 | フェーズA: EMVコマンド失敗（Cn0/Cn6/CnZ/CnB/CnC/CnQ） | `PinTestResult { Success = false }` | [uc_e2.md](uc_e2.md) |
| UC-E3 | フェーズB: PINタイムアウトまたはキャンセル | `PinTestResult { Success = false }` | [uc_e3.md](uc_e3.md) |
| UC-E4 | フェーズB: CnF失敗またはカードブロック | `PinTestResult { Success = false }` | [uc_e4.md](uc_e4.md) |
