# CapturePinEntryAsync -- overview

## What This API Does (One Sentence)

**Cp0 (EnterPIN) コマンドをデバイスへ送信してデバイス上の PINPAD を開放し、カード所有者の PIN 入力を受け付ける状態にする。**

- コマンドバイトは `'C' 0x70 0x30 0x00 0x04`（5 バイト、-01 §8.18.1）
- デバイスは PINPAD 開放時点で即座に positive を返す
- PIN 入力はデバイス内部で完結し、ホストには渡されない
- HW確認: GPN600 は Cp0(70 30) が正。MPT200 の Cpb(70 62) は無効（error 01）
- OPEN: Cp0 単体だと CpB が error 04。§8.17 同様 Cp0→Cp1(Enter 0x18まで)→CpB が要る可能性（FW確認待ち）

## High-Level Flow

1. 接続チェック
2. Cp0 コマンド（5 バイト）を組み立て、10 秒タイムアウトで送信
3. デバイスから positive を受信 → ログ出力して返す

## Flowchart

```mermaid
flowchart TD
    START(["CapturePinEntryAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        BUILD_CMD["コマンド組み立て<br/>{ 0x43, 0x70, 0x30, 0x00, 0x04 }（Cp0）"]
        LOG_SEND[/"Cp0 + 00 04 送信中 ログ出力"/]
        CHK_OK{"result.Success?"}
        LOG_SUCC[/"PINPAD 開放成功 ログ出力"/]
        LOG_ERR[/"Cp0 失敗 ログ出力"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper P/Invoke"]
        EXEC[/"ExecuteCommand(Cp0, 10000ms)<br/>→ NidecLib.dll ExecuteCommand"/]
    end

    RET_CONN(["return DEVICE_NOT_CONNECTED_ERROR"])
    RET_OK(["return Success=true, NO_ERROR"])
    RET_FAIL(["return Success=false (result)"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RET_CONN
    CHK_CONN -->|"Yes"| BUILD_CMD --> LOG_SEND --> EXEC --> CHK_OK
    CHK_OK -->|"Yes"| LOG_SUCC --> RET_OK
    CHK_OK -->|"No"| LOG_ERR --> RET_FAIL
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 正常完了（PINPAD 開放） | SUCCESS | [uc_1.md](uc_1.md) |
| UC-E1 | 未接続 | DEVICE_NOT_CONNECTED_ERROR | [uc_e1.md](uc_e1.md) |
| UC-E2 | Cp0 失敗（デバイス拒否またはタイムアウト） | NEGATIVE_RESPONSE_ERROR / REPLY_TIMEOUT | [uc_e2.md](uc_e2.md) |
