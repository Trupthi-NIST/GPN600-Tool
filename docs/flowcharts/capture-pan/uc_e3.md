# CapturePanAsync -- UC-E3: ポーリングタイムアウト

## What This UC Does

**C90 成功後、20 回（10 秒間）の C22 ポーリングでスワイプが検出されなかった場合に REPLY_TIMEOUT を返す。**

- Precondition: C90 成功。カード未スワイプ（10 秒以内）。
- Postcondition: `OnMagSwipePollingEnded(false)` 発火。

## Flowchart

```mermaid
flowchart TD
    Start(["CapturePanAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        C90_OK["C90 成功 → OnMagReadEnabled 発火"]
        LOOP["C22 ループ (attempt 1..20)"]
        CHK_POS{"positive C22?"}
        DELAY["await Task.Delay(500ms)"]
        EXHAUST["attempt > 20 → ループ終了"]
        FIRE_END[/"OnMagSwipePollingEnded(false)"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        C22[/"ExecuteCommand(C22, 5000ms)<br/>← negative (Np...) 全試行"/]
    end

    Return(["return Success=false,<br/>REPLY_TIMEOUT (0x0009)"])

    Start --> C90_OK --> LOOP --> C22 --> CHK_POS
    CHK_POS -->|"No"| DELAY --> LOOP
    EXHAUST -->|"20 回完了"| FIRE_END --> Return
    LOOP --> EXHAUST
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **REPLY_TIMEOUT はどこで生成されるか?** | `DeviceManager.cs:784` — `Fail(NidecLibWrapper.REPLY_TIMEOUT, ...)` |
| **`OnMagSwipePollingEnded` は発火するか?** | する。`CapturePanAsync` の `DeviceManager.cs:532` が常に `OnMagSwipePollingEnded?.Invoke(pollResult.Success)` を呼ぶ |

## Annotations

- Source: `DeviceManager.cs:784`
