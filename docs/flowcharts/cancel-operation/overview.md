# cancel-operation -- overview

## What This API Does (One Sentence)

**デバイスで進行中のコマンドを中断するよう `CancelCommand` を呼び出す。**

- 未接続の場合は即座にエラーを返す
- `CancelCommand` が成功すれば、デバイス側で実行中の操作（PINPAD待機 / C22ポーリングなど）が中断される
- 内部の接続状態・鍵データは変化しない

## High-Level Flow

1. 接続済みチェック（`IsConnected`）
2. `NidecLibWrapper.CancelCommand(_connectedPortName)` を呼び出す
3. `NO_ERROR` なら成功を返す
4. 非ゼロなら WARNログを出力して失敗を返す
5. 例外なら ERRORログを出力して失敗を返す

## Flowchart

```mermaid
flowchart TD
    START(["CancelOperation()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager (同期)"]
        CHK_CONN{"IsConnected == true?"}
        LOG_INFO["INFO: キャンセル開始ログ"]
        CANCEL[/"NidecLibWrapper.CancelCommand(_connectedPortName)"/]
        CHK_ERR{"err == NO_ERROR?"}
        LOG_SUCC["SUCC: キャンセル受理ログ"]
        GET_MSG["GetErrorMessage(err) でメッセージ取得"]
        LOG_WARN["WARN: キャンセルエラーログ"]
        EX_CATCH["例外キャッチ<br/>ERROR ログ出力"]
    end

    RETURN_NOT_CONN(["return {Success=false,<br/>ErrorCode=DEVICE_NOT_CONNECTED_ERROR}"])
    RETURN_OK(["return {Success=true, ErrorCode=NO_ERROR}"])
    RETURN_ERR(["return {Success=false, ErrorCode=err}"])
    RETURN_EX(["return {Success=false,<br/>ErrorCode=UNKNOWN_ERROR}"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RETURN_NOT_CONN
    CHK_CONN -->|"Yes"| LOG_INFO
    LOG_INFO --> CANCEL
    CANCEL --> CHK_ERR
    CHK_ERR -->|"Yes"| LOG_SUCC --> RETURN_OK
    CHK_ERR -->|"No"| GET_MSG --> LOG_WARN --> RETURN_ERR
    CANCEL -->|"例外"| EX_CATCH --> RETURN_EX
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 正常キャンセル | `Success=true, NO_ERROR` | [uc_1.md](uc_1.md) |
| UC-E1 | 未接続で呼び出された | `Success=false, DEVICE_NOT_CONNECTED_ERROR` | [uc_e1.md](uc_e1.md) |
