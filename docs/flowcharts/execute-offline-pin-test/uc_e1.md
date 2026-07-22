# execute-offline-pin-test -- UC-E1: カード未検出（5回リトライ後）

## What This UC Does

**CnA が成功するがアプリケーションが0件の場合、500ms待機してリトライし、5回連続で0件だった場合に失敗を返す。**

- Precondition: デバイス接続済み、ICCカードが正しく挿入されていないか、搭載AIDが一致しない
- Postcondition: `PinTestResult.Success == false`、`Message = "Card detection failed after 5 attempts. Insert a card and retry."`

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteOfflinePinTestAsync()"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        INIT["PinTestResult を初期化<br/>retryCount = 0"]
        CALL_EMV["ExecuteEMVLevel2Commands(result, 0x98)"]
        CN0_CNZ["Cn0 → Cn6 → CnZ (全て成功)"]
        CNA[/"CnA (43 6E 41): アプリ探索<br/>→ Positive Response, アプリ 0件"/]
        PARSE_APP["ParseApplicationInfo()<br/>result.Applications.Count == 0"]
        EMV_FAIL["return false<br/>Message: 'No applications found on card'"]
        CHK_NOAPP{"Message に<br/>'No applications found' 含む?"}
        INC["retryCount++"]
        CHK_MAX{"retryCount >= 5?"}
        SET_MSG["Message = 'Card detection failed<br/>after 5 attempts...'"]
        WAIT["500ms 待機<br/>result = new PinTestResult()"]
    end

    RETURN_FAIL(["return PinTestResult { Success = false }"])

    Start --> INIT --> CALL_EMV
    CALL_EMV --> CN0_CNZ --> CNA --> PARSE_APP --> EMV_FAIL
    EMV_FAIL --> CHK_NOAPP
    CHK_NOAPP -->|"YES"| INC
    INC --> CHK_MAX
    CHK_MAX -->|"YES (5回目)"| SET_MSG --> RETURN_FAIL
    CHK_MAX -->|"NO"| WAIT --> CALL_EMV
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **「アプリなし」以外のEMV失敗でもリトライするか?** | しない。`PinService.cs:67-68`: `result.Message` が "No applications found on card" を含まない場合はリトライせず即座に `return result` する |
| **5回目のリトライカウントで実際に何回実行されるか?** | retryCount は 0 からカウントし、`retryCount >= 5` になったら停止するため、実質 **5回** の試行後に停止する (`PinService.cs:56`) |
| **500ms 待機はどこで行うか?** | `PinService.cs:63`: `System.Threading.Thread.Sleep(500)` — `Task.Run` 内のスレッドをブロックするため UIスレッドには影響しない |
| **再試行時にresultを再初期化する理由は?** | 前回の失敗メッセージが残ったままだと次回の CnA 成功後も "No applications found" 判定に使われる可能性があるため `PinService.cs:64` で `result = new PinTestResult()` している |

## Annotations

- Precondition: デバイス接続済み、ICCカード未挿入または AID 不一致
- Postcondition: `PinTestResult.Success == false`
