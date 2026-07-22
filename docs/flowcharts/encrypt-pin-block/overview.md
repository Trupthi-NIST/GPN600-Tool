# EncryptPinBlockAsync -- overview

## What This API Does (One Sentence)

**CpB コマンドをデバイスへ送信し、デバイス内部の PIN と PAN を AES-ECB(Kwp) で暗号化した 16 バイトの ISO 9564-1 フォーマット 4 PIN ブロックを取得する（スペック §8.1）。**

- コマンドバイト: `'C' 0x70 0x42`（3 バイト）
- レスポンスレイアウト: `'P' 70H 42H st1 st0` + 16 バイト暗号化 PIN ブロック（合計 ≥21 バイト）
- 成功後、デバイスは PIN データおよびデバイス内部 Kwp を消去する

## High-Level Flow

1. 接続チェック
2. CpB コマンド送信（10 秒タイムアウト）
3. negative → エラーログ出力（error 02/04 = PIN/PAN 未取得）
4. positive かつ ≥21 バイト → オフセット 5 から 16 バイト抽出して `_lastEncryptedPinBlock` に保存
5. 結果返却

## Flowchart

```mermaid
flowchart TD
    START(["EncryptPinBlockAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN{"IsConnected?"}
        LOG_SEND[/"CpB 送信中 ログ出力"/]
        CHK_OK{"result.Success?"}
        LOG_ERR[/"CpB 失敗ログ (error 02/04 注記付き)"/]
        CHK_LEN{"ResponseData.Length >= 21?"}
        EXTRACT["Buffer.BlockCopy(response, 5, block, 0, 16)"]
        STORE["StoreLastEncryptedPinBlock(block)"]
        LOG_SUCC[/"SUCC: 16バイト暗号化ブロック ログ出力"/]
        LOG_WARN[/"WARN: ペイロード N バイト (< 21)"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper P/Invoke"]
        EXEC[/"ExecuteCommand({ C 70H 42H }, 10000ms)"/]
    end

    RET_CONN(["return DEVICE_NOT_CONNECTED_ERROR"])
    RET_FAIL(["return result (failure)"])
    RET_WARN(["return Success=true, Data=null"])
    RET_OK(["return Success=true, Data=byte[16]"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RET_CONN
    CHK_CONN -->|"Yes"| LOG_SEND --> EXEC --> CHK_OK
    CHK_OK -->|"No"| LOG_ERR --> RET_FAIL
    CHK_OK -->|"Yes"| CHK_LEN
    CHK_LEN -->|"No"| LOG_WARN --> RET_WARN
    CHK_LEN -->|"Yes"| EXTRACT --> STORE --> LOG_SUCC --> RET_OK
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | 正常完了（16 バイト PIN ブロック取得） | SUCCESS, Data=byte[16] | [uc_1.md](uc_1.md) |
| UC-E1 | 未接続 | DEVICE_NOT_CONNECTED_ERROR | [uc_e1.md](uc_e1.md) |
| UC-E2 | CpB negative（PIN/PAN 未取得） | NEGATIVE_RESPONSE_ERROR | [uc_e2.md](uc_e2.md) |
| UC-E3 | レスポンスペイロード不足（< 21 バイト） | SUCCESS, Data=null（警告） | [uc_e3.md](uc_e3.md) |
