# CapturePanAsync -- UC-E5: オペレーターがスワイプをキャンセル

## What This UC Does

**スワイプ待ち中にオペレーターがダイアログの「Dismiss」を押すと、C22 ポーリングを即座に中断し、C9A（SwipeRead Disable, §8.7.2）でデバイスの待ち状態解除＋バッファ消去を行ってから非成功（REPLY_TIMEOUT）で復帰する。**

- Precondition: C90 成功。`PollForCardSwipeAsync(token)` が C22 ポーリング中。
- Trigger: `AlertWindow` の「Dismiss」→ `OnDismiss` → `DeviceManager.CancelMagSwipe()` → `_magSwipeCts.Cancel()`。
- Postcondition: C9A 送信済み（デバイスはスワイプ待ち解除・磁気バッファ消去）。`OnMagSwipePollingEnded(false)` 発火。
- 中断の遅延: 最悪でも実行中の C22 1 回分（≤ `MagPollTimeoutMs`）。`Task.Delay` はトークンで即時打ち切り。

## Flowchart

```mermaid
flowchart TD
    Start(["PollForCardSwipeAsync(token)"])

    subgraph UI ["UI スレッド"]
        DISMISS["Dismiss クリック"]
        CANCEL["CancelMagSwipe()<br/>_magSwipeCts.Cancel()"]
    end

    subgraph L2_DM ["Layer 2 -- DeviceManager (poll スレッド)"]
        CHK_TOP{"token.IsCancellationRequested?<br/>(ループ先頭 / C22 直後)"}
        C22["ExecuteCommand(C22)"]
        DELAY["await Task.Delay(500ms, token)"]
        CSW["CancelSwipeWait()"]
        SEND_C9A[/"ExecuteCommand(C9A 43 39 41)<br/>SwipeRead Disable §8.7.2"/]
    end

    Return(["return Success=false,<br/>REPLY_TIMEOUT — Card swipe cancelled by operator"])

    DISMISS --> CANCEL
    Start --> CHK_TOP
    CHK_TOP -->|"No"| C22 --> CHK_TOP
    CHK_TOP -->|"Yes"| CSW
    DELAY -->|"TaskCanceledException"| CSW
    CSW --> SEND_C9A --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **キャンセルはどのスレッドから来るか?** | UI スレッド（`CancelMagSwipe`）はトークンを cancel するだけ。C9A 送信はポーリングスレッドの `CancelSwipeWait()` が行う。native ポートは常にポーリングスレッド単独所有で、二重アクセスしない。 |
| **CTS 破棄との競合は?** | `CapturePanAsync` の `finally` が CTS を Dispose/null するため、`CancelMagSwipe` は `ObjectDisposedException` を握りつぶす（破棄済み＝待ちは既に終了の意）。 |
| **C9A を送る理由は?** | §8.7.2 の通り、SwipeRead Disable は待ち状態を解除し、保持済みの磁気データを消去する。次回 Capture PAN がクリーンな状態で開始できる（既知差異 D10 の是正も兼ねる）。 |
| **ダイアログの二重クローズは?** | `OnMagSwipePollingEnded` は `_swipeAlertWindow` を null にしてから `CloseSafe()` を呼ぶ。Dismiss 側で既に閉じていても `IsLoaded` ガードで no-op。 |

## Annotations

- Source: `DeviceManager.cs` — `CancelMagSwipe()` / `CancelSwipeWait()` / `PollForCardSwipeAsync(CancellationToken)`
- UI 配線: `Views/MainWindow.xaml.cs` `OnMagReadEnabled`（`OnDismiss` 設定）, `Views/AlertWindow.xaml.cs` `DismissButton_Click`
- 仕様: ASL-NP-37625-01 §8.7.2 Disable Swipe Read
