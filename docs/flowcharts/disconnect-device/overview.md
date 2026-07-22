# disconnect-device -- overview

## What This API Does (One Sentence)

**接続中のGPN600-001をUSBから切断し、トレースログを閉じ、保持している鍵データをすべてゼロクリアする。**

- 未接続の場合は即座にエラーを返す
- `DisconnectDevice` 成功後のみ状態リセットと鍵クリアが行われる
- `TraceClose` の失敗は非ファタル（WARNログのみ）

## High-Level Flow

1. 接続済みチェック（`IsConnected`）
2. バックグラウンドスレッドで実行
3. `DisconnectDevice(_connectedPortName)` を呼び出す
4. 成功時: `TraceClose` → `ClearStoredKeys` → 内部状態リセット
5. `DeviceOperationResult` を返す

## Flowchart

```mermaid
flowchart TD
    START(["DisconnectDeviceAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager (非同期オーケストレーション)"]
        CHK_CONN{"IsConnected == true?"}
        LOG_START["INFO: 切断開始ログ"]
        TASK_RUN["Task.Run でバックグラウンド実行"]
        DISCONNECT[/"DisconnectDevice(_connectedPortName)"/]
        CHK_DISC{"errorCode == NO_ERROR?"}
        TRACE_CLOSE[/"TraceClose(_connectedPortName)"/]
        CHK_TRACE{"TraceClose 成功?"}
        WARN_TRACE["WARN: TraceClose 失敗ログ"]
        CLEAR_KEYS["ClearStoredKeys()<br/>(Ke / Kwa / Kwp / 暗号化PINブロック ゼロクリア)"]
        RESET_STATE["_connectedPortName = string.Empty<br/>CurrentDeviceInfo = new DeviceInfo()<br/>IsConnected = false<br/>→ OnConnectionStateChanged(false) 発火"]
        LOG_SUCC["INFO: 切断完了ログ"]
        LOG_ERR["ERROR: 切断失敗ログ"]
    end

    CATCH["例外キャッチ<br/>ErrorCode = ACCESS_VIOLATION_ERROR"]

    RETURN_NOT_CONN(["return {Success=false,<br/>ErrorCode=DEVICE_NOT_CONNECTED_ERROR}"])
    RETURN_OK(["return {Success=true, ErrorCode=NO_ERROR}"])
    RETURN_ERR(["return {Success=false, ErrorCode=errorCode}"])
    RETURN_EX(["return {Success=false,<br/>ErrorCode=ACCESS_VIOLATION_ERROR}"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RETURN_NOT_CONN
    CHK_CONN -->|"Yes"| LOG_START
    LOG_START --> TASK_RUN
    TASK_RUN --> DISCONNECT
    DISCONNECT --> CHK_DISC
    CHK_DISC -->|"Yes"| TRACE_CLOSE
    TRACE_CLOSE --> CHK_TRACE
    CHK_TRACE -->|"Yes"| CLEAR_KEYS
    CHK_TRACE -->|"No"| WARN_TRACE
    WARN_TRACE --> CLEAR_KEYS
    CLEAR_KEYS --> RESET_STATE
    RESET_STATE --> LOG_SUCC
    LOG_SUCC --> RETURN_OK
    CHK_DISC -->|"No"| LOG_ERR
    LOG_ERR --> RETURN_ERR
    TASK_RUN -->|"例外"| CATCH
    CATCH --> RETURN_EX
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 正常切断 | `Success=true, NO_ERROR` | [uc_1.md](uc_1.md) |
| UC-E1 | 未接続で呼び出された | `Success=false, DEVICE_NOT_CONNECTED_ERROR` | [uc_e1.md](uc_e1.md) |
