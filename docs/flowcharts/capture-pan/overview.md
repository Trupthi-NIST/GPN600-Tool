# CapturePanAsync -- overview

## What This API Does (One Sentence)

**C90 で磁気ストライプリーダーを有効化し、C22 を最大 20 回ポーリングしてカードスワイプ（PAN）をデバイス内部バッファに取得する。**

- C90（'C' '9' '0'、3 バイト）: 磁気リーダー有効化。positive 後に `OnMagReadEnabled` 発火。
- C22（'C' '2' '2'、3 バイト）: 500ms 間隔で最大 20 回ポーリング。最初の positive で即停止。
- positive C22 後 5 秒以内に `EncryptPinBlockAsync` を呼ぶこと（デバイスが PAN バッファを 5 秒後に消去）
- スワイプ待ちは `CancellationTokenSource _magSwipeCts` でキャンセル可能。スワイプダイアログの「Dismiss」が `CancelMagSwipe()` を呼びトークンを cancel する。ポーリングスレッドはこれを検知して C9A（'C' 39H 41H、SwipeRead Disable、§8.7.2）を送信し、デバイスの待ち状態解除＋バッファ消去後に非成功で復帰する（native ポートはポーリングスレッド単独所有を維持）。

## High-Level Flow

1. 接続チェック
2. C90 コマンド送信 → positive で `OnMagReadEnabled` イベント発火
3. C22 ポーリングループ（最大 20 × 500ms）
4. positive C22 受信 → 即ループ終了
5. `OnMagSwipePollingEnded(success)` イベント発火

## Flowchart

```mermaid
flowchart TD
    START(["CapturePanAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        LOG_C90[/"磁気リーダー有効化 C90 ログ"/]
        CHK_C90{"C90 Success?"}
        LOG_C90_ERR[/"C90 失敗ログ"/]
        FIRE_MAG[/"OnMagReadEnabled?.Invoke()<br/>UI: カードをスワイプしてください"/]
        POLL["PollForCardSwipeAsync(token)<br/>C22 × max 20 回"]
        CHK_CANCEL{"token cancelled?<br/>(Dismiss → CancelMagSwipe)"}
        SEND_C9A[/"CancelSwipeWait()<br/>C9A 39H 41H SwipeRead Disable"/]
        FIRE_END[/"OnMagSwipePollingEnded(pollResult.Success)"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper P/Invoke"]
        EXEC_C90[/"ExecuteCommand(C90, 5000ms)"/]
    end

    RET_CONN(["return DEVICE_NOT_CONNECTED_ERROR"])
    RET_C90_FAIL(["return magEnable (C90 failure)"])
    RET_POLL(["return pollResult"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RET_CONN
    CHK_CONN -->|"Yes"| LOG_C90 --> EXEC_C90 --> CHK_C90
    CHK_C90 -->|"No"| LOG_C90_ERR --> RET_C90_FAIL
    CHK_C90 -->|"Yes"| FIRE_MAG --> POLL --> CHK_CANCEL
    CHK_CANCEL -->|"Yes"| SEND_C9A --> FIRE_END
    CHK_CANCEL -->|"No"| FIRE_END
    FIRE_END --> RET_POLL
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 正常完了（カードスワイプ検出） | SUCCESS | [uc_1.md](uc_1.md) |
| UC-E1 | 未接続 | DEVICE_NOT_CONNECTED_ERROR | [uc_e1.md](uc_e1.md) |
| UC-E2 | C90 失敗 | NEGATIVE_RESPONSE_ERROR | [uc_e2.md](uc_e2.md) |
| UC-E3 | ポーリングタイムアウト（20 回スワイプなし） | REPLY_TIMEOUT | [uc_e3.md](uc_e3.md) |
| UC-E4 | C22 ハードエラー | その他エラーコード | [uc_e4.md](uc_e4.md) |
| UC-E5 | オペレーターがスワイプをキャンセル（Dismiss） | REPLY_TIMEOUT（C9A 送信済み） | [uc_e5.md](uc_e5.md) |
