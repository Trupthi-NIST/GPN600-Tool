# CapturePanAsync -- UC-1: 正常完了（カードスワイプ検出）

## What This UC Does

**C90 positive 後、C22 ポーリングで最初の positive を受信し、PAN がデバイスバッファに格納される。**

- Precondition: デバイス接続済み。磁気ストライプカードがスワイプ可能な状態。
- Postcondition: デバイス内部 PAN バッファに PAN が保持。`OnMagSwipePollingEnded(true)` 発火。CpB を 5 秒以内に呼び出す必要あり。

## Flowchart

```mermaid
flowchart TD
    Start(["CapturePanAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        LOG_C90[/"C90 送信中 ログ"/]
        FIRE_MAG[/"OnMagReadEnabled?.Invoke()"/]
        POLL_LOOP["PollForCardSwipeAsync() ループ開始<br/>attempt = 1..20"]
        CHK_POS{"C22 response[0] == 'P'?"}
        WAIT["await Task.Delay(500ms)"]
        SUCC_LOG[/"SUCC: attempt N でスワイプ検出 ログ"/]
        FIRE_END[/"OnMagSwipePollingEnded(true)"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        C90[/"ExecuteCommand(C90, 5000ms)<br/>← positive"/]
        C22[/"ExecuteCommand(C22, 5000ms)<br/>← positive (P22xx)"/]
    end

    Return(["return Success=true, NO_ERROR"])

    Start --> CHECK --> LOG_C90 --> C90 --> FIRE_MAG
    FIRE_MAG --> POLL_LOOP --> C22 --> CHK_POS
    CHK_POS -->|"No"| WAIT --> POLL_LOOP
    CHK_POS -->|"Yes"| SUCC_LOG --> FIRE_END --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **なぜ最初の positive で即停止するか?** | `DeviceManager.cs:766`: positive C22 後にさらに C22 を送ると negative を返しバッファが消去されるため（チーム guidance） |
| **PAN バッファの有効時間は?** | C22 positive 後 5 秒。CpB をそれ以内に実行する必要がある（`DeviceManager.cs:733`、ソースコメント） |
| **インライン PAN データとは?** | `response.Length > 5` のとき、レスポンス本体に PAN データが含まれるケース（`DeviceManager.cs:752`）。GPN600-001 ハードウェアでは未観測だが MPT200 との互換性のため実装済み |

## Annotations

- Precondition: `IsConnected == true`、磁気ストライプカード準備済み
- Postcondition: PAN バッファ保持、5 秒タイムアウト開始
- Verification test: ハードウェアテスト待ち
