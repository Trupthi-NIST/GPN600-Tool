# ReadPinKeystrokeAsync -- overview

## What This API Does (One Sentence)

**Cp1 コマンドでデバイスの PIN 入力バッファから次のキーストロークを 1 件取得し、0x20（数字）または 0x18（Enter）を判別して返す診断 API。**

- 通常の §8.1 フロー（Cp0 → C90/C22 → CpB）には含まれない診断専用 API
- Cp1 の呼び出しが CpB 用 PIN データを破壊するかどうかは未検証
- 4 桁 PIN では Cp1 を 5 回成功させると 6 回目は negative（Np102 キュー空）

## High-Level Flow

1. 接続チェック
2. Cp1 コマンド（3 バイト）を 5 秒タイムアウトで送信
3. negative → WARN ログ出力して返す
4. positive だがペイロード < 6 バイト → WARN ログ出力して返す
5. `response[5]` を 0x20/0x18/その他で判別してログ出力

## Flowchart

```mermaid
flowchart TD
    START(["ReadPinKeystrokeAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        BUILD["{ 0x43, 0x70, 0x31 }"]
        LOG_SEND[/"Cp1 送信中 ログ出力"/]
        CHK_OK{"result.Success?"}
        LOG_WARN_NEG[/"negative WARN ログ出力"/]
        CHK_LEN{"ResponseData.Length >= 6?"}
        LOG_WARN_SHORT[/"ペイロード不足 WARN ログ出力"/]
        DECODE{"response[5] の値?"}
        LOG_DIGIT[/"0x20: 数字キャプチャ SUCC ログ"/]
        LOG_ENTER[/"0x18: Enter SUCC ログ"/]
        LOG_UNK[/"その他: WARN ログ"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper P/Invoke"]
        EXEC[/"ExecuteCommand(Cp1, 5000ms)"/]
    end

    RET_CONN(["return DEVICE_NOT_CONNECTED_ERROR"])
    RET_NEG(["return result (negative)"])
    RET_SHORT(["return result (短ペイロード)"])
    RET_OK(["return result (Success=true)"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RET_CONN
    CHK_CONN -->|"Yes"| BUILD --> LOG_SEND --> EXEC --> CHK_OK
    CHK_OK -->|"No"| LOG_WARN_NEG --> RET_NEG
    CHK_OK -->|"Yes"| CHK_LEN
    CHK_LEN -->|"No"| LOG_WARN_SHORT --> RET_SHORT
    CHK_LEN -->|"Yes"| DECODE
    DECODE -->|"0x20"| LOG_DIGIT --> RET_OK
    DECODE -->|"0x18"| LOG_ENTER --> RET_OK
    DECODE -->|"other"| LOG_UNK --> RET_OK
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 数字キーストローク取得 | SUCCESS (0x20) | [uc_1.md](uc_1.md) |
| UC-2 | Enter キーストローク取得 | SUCCESS (0x18) | [uc_2.md](uc_2.md) |
| UC-E1 | 未接続 | DEVICE_NOT_CONNECTED_ERROR | [uc_e1.md](uc_e1.md) |
| UC-E2 | Cp1 negative（バッファ空等） | NEGATIVE_RESPONSE_ERROR | [uc_e2.md](uc_e2.md) |
| UC-E3 | ペイロード不足 | SUCCESS (短ペイロード警告) | [uc_e3.md](uc_e3.md) |
