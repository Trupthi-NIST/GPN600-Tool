# connect-usb-device -- overview

## What This API Does (One Sentence)

**USBでGPN600-001に接続し、トレースログを開き、ベンダー初期化コマンドを送信する。**

- 接続済みの場合は即座にエラーを返す（重複接続防止）
- `ConnectDevice` 成功後に `IsConnected = true` をセットし `OnConnectionStateChanged` イベントを発火させる
- C0@2 ベンダー初期化コマンドの失敗は非ファタル（WARNログのみ）

## High-Level Flow

1. 接続済みチェック（`IsConnected`）
2. バックグラウンドスレッドで実行
3. `TraceOpen` でログ開始
4. `ConnectDevice("USB", pid, serialNumber)` を呼び出す
5. 成功時: 内部状態更新 + `OnConnectionStateChanged(true)` 発火
6. `SendDeviceInitCommand` で C0@2 を送信（非ファタル）
7. `DeviceConnectionResult` を返す

## Flowchart

```mermaid
flowchart TD
    START(["ConnectUsbDeviceAsync(pid, serialNumber)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager (非同期オーケストレーション)"]
        CHK_CONN{"IsConnected == true?"}
        LOG_START["INFO: 接続開始ログ出力"]
        TASK_RUN["Task.Run でバックグラウンド実行"]
        TRACE_OPEN[/"TraceOpen('0', 'GPN600-001.log')"/]
        CHK_TRACE{"TraceOpen 成功?"}
        WARN_TRACE["WARN: TraceOpen 失敗ログ"]
        CONNECT[/"ConnectDevice('USB', pid, serialNumber, out portName)"/]
        CHK_CONNECT{"errorCode == NO_ERROR?"}
        SET_STATE["_connectedPortName = portName<br/>CurrentDeviceInfo を更新<br/>IsConnected = true"]
        LOG_SUCC["SUCC: 接続成功ログ"]
        INIT_CMD["SendDeviceInitCommand()<br/>(C0@2 = 43 30 40 32, 非ファタル)"]
        LOG_ERR["ERROR: 接続失敗ログ"]
    end

    subgraph L3_NW ["Layer 3 -- NidecLibWrapper (P/Invoke)"]
        PINVOKE_CONNECT["ConnectDevice P/Invoke"]
    end

    CATCH["例外キャッチ<br/>ErrorCode = ACCESS_VIOLATION_ERROR"]

    RETURN_ALREADY(["return {Success=false,<br/>ErrorCode=DEVICE_ALREADY_CONNECTED_ERROR}"])
    RETURN_OK(["return {Success=true, ErrorCode=NO_ERROR,<br/>PortName=portName}"])
    RETURN_ERR(["return {Success=false,<br/>ErrorCode=errorCode}"])
    RETURN_EX(["return {Success=false,<br/>ErrorCode=ACCESS_VIOLATION_ERROR}"])

    START --> CHK_CONN
    CHK_CONN -->|"Yes"| RETURN_ALREADY
    CHK_CONN -->|"No"| LOG_START
    LOG_START --> TASK_RUN
    TASK_RUN --> TRACE_OPEN
    TRACE_OPEN --> CHK_TRACE
    CHK_TRACE -->|"Yes"| CONNECT
    CHK_TRACE -->|"No"| WARN_TRACE
    WARN_TRACE --> CONNECT
    CONNECT --> PINVOKE_CONNECT
    PINVOKE_CONNECT --> CHK_CONNECT
    CHK_CONNECT -->|"Yes"| SET_STATE
    SET_STATE --> LOG_SUCC
    LOG_SUCC --> INIT_CMD
    INIT_CMD --> RETURN_OK
    CHK_CONNECT -->|"No"| LOG_ERR
    LOG_ERR --> RETURN_ERR
    TASK_RUN -->|"例外"| CATCH
    CATCH --> RETURN_EX
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 正常接続（初期化コマンド成功） | `Success=true, NO_ERROR` | [uc_1.md](uc_1.md) |
| UC-E1 | 既に接続済みで呼び出された | `Success=false, DEVICE_ALREADY_CONNECTED_ERROR` | [uc_e1.md](uc_e1.md) |
| UC-E2 | `ConnectDevice` がエラーを返した | `Success=false, <errorCode>` | [uc_e2.md](uc_e2.md) |
| UC-E3 | 例外発生（DLL不存在など） | `Success=false, ACCESS_VIOLATION_ERROR` | [uc_e3.md](uc_e3.md) |
