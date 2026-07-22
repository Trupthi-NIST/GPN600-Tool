# check-connection-status -- overview

## What This API Does (One Sentence)

**NidecLibにデバイスの接続状態を問い合わせ、内部の `IsConnected` と不一致があれば同期する。**

- `_connectedPortName` が空の場合は問い合わせを行わずに `false` を即返す
- 切断が検出された場合のみ状態クリアと `OnConnectionStateChanged(false)` 発火が行われる
- 鍵データ（Ke / Kwa / Kwp）はクリアされない点が `DisconnectDeviceAsync` との違い

## High-Level Flow

1. `_connectedPortName` が空なら即座に `false` を返す
2. `NidecLibWrapper.CheckConnection(_connectedPortName)` を呼び出す
3. 戻り値と `IsConnected` が一致しない場合に同期処理を行う
4. 切断検出時: ポート名クリア + `CurrentDeviceInfo` リセット + WARNログ
5. `bool` を返す

## Flowchart

```mermaid
flowchart TD
    START(["CheckConnectionStatus()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager (同期)"]
        CHK_PORT{"_connectedPortName が空?"}
        CALL_CC[/"NidecLibWrapper.CheckConnection(_connectedPortName)"/]
        CHK_DIFF{"IsConnected != isConnected?"}
        SET_STATE["IsConnected = isConnected<br/>→ OnConnectionStateChanged 発火"]
        CHK_LOST{"isConnected == false?"}
        CLEAR_PORT["_connectedPortName = string.Empty<br/>CurrentDeviceInfo = new DeviceInfo()"]
        WARN_LOG["WARN: 接続断ログ"]
        EX_CATCH["例外キャッチ<br/>ERROR ログ出力"]
    end

    RETURN_FALSE_EMPTY(["return false (ポート名なし)"])
    RETURN_RESULT(["return isConnected"])
    RETURN_FALSE_EX(["return false (例外)"])

    START --> CHK_PORT
    CHK_PORT -->|"Yes"| RETURN_FALSE_EMPTY
    CHK_PORT -->|"No"| CALL_CC
    CALL_CC --> CHK_DIFF
    CHK_DIFF -->|"No (同じ)"| RETURN_RESULT
    CHK_DIFF -->|"Yes (異なる)"| SET_STATE
    SET_STATE --> CHK_LOST
    CHK_LOST -->|"No (接続中)"| RETURN_RESULT
    CHK_LOST -->|"Yes (切断)"| CLEAR_PORT
    CLEAR_PORT --> WARN_LOG
    WARN_LOG --> RETURN_RESULT
    CALL_CC -->|"例外"| EX_CATCH
    EX_CATCH --> RETURN_FALSE_EX
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 接続状態を確認 → 接続中（変化なし） | `true` | [uc_1.md](uc_1.md) |
| UC-E1 | 切断が検出された | `false` + 状態クリア | [uc_e1.md](uc_e1.md) |
