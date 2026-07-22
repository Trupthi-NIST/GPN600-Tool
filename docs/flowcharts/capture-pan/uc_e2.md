# CapturePanAsync -- UC-E2: C90 失敗

## What This UC Does

**C90 コマンドに対してデバイスが negative または タイムアウトを返した場合。C22 ポーリングへ進まない。**

- Precondition: デバイス接続済み。C90 でデバイスが拒否。
- Postcondition: `OnMagReadEnabled` は発火しない。`OnMagSwipePollingEnded` は発火しない。

## Flowchart

```mermaid
flowchart TD
    Start(["CapturePanAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        CHK_C90{"C90 Success?"}
        LOG_ERR[/"C90 失敗ログ出力"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        C90[/"ExecuteCommand(C90, 5000ms)<br/>← negative / timeout"/]
    end

    Return(["return magEnable (Success=false)"])

    Start --> CHECK --> C90 --> CHK_C90
    CHK_C90 -->|"No"| LOG_ERR --> Return
```

## Annotations

- Source: `DeviceManager.cs:519`
- `OnMagReadEnabled` と `OnMagSwipePollingEnded` は発火しない
