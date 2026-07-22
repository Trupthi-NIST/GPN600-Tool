# check-connection-status -- UC-1: 接続状態を確認 → 接続中（変化なし）

## What This UC Does

**`_connectedPortName` が設定されており、`CheckConnection` が `true` を返し、内部状態と一致している。**

- Precondition: `IsConnected == true`, `_connectedPortName` が設定されている
- Postcondition: 内部状態に変化なし。`true` が返る

## Flowchart

```mermaid
flowchart TD
    Start(["CheckConnectionStatus()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_PORT["_connectedPortName が空でない → 通過"]
        CC[/"NidecLibWrapper.CheckConnection(_connectedPortName) → true"/]
        CHK_DIFF{"IsConnected (true) != true?"}
        NO_CHANGE["変化なし — 分岐なし"]
    end

    Return(["return true"])

    Start --> CHK_PORT --> CC --> CHK_DIFF
    CHK_DIFF -->|"No (一致)"| NO_CHANGE --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **`CheckConnectionStatus` はどのタイミングで呼ばれるか？** | UIの定期ポーリングタイマーや、コマンド送信前の状態確認として呼び出される。呼び出し頻度はUIレイヤーが決める |
| **`IsConnected` と `isConnected` が一致している場合、イベントは発火するか？** | 発火しない。`OnConnectionStateChanged` は `IsConnected` セッター内でプロパティ値が変化した時のみ発火する (`DeviceManager.cs:43-48`) |

## Annotations

- Precondition: `IsConnected == true`, `_connectedPortName != string.Empty`
- Postcondition: 内部状態変化なし
