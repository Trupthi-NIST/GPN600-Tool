# EncryptPinBlockAsync -- UC-1: 正常完了

## What This UC Does

**CpB positive かつレスポンスが ≥21 バイトで、16 バイトの暗号化 PIN ブロックを取得して保存する。**

- Precondition: デバイス接続済み。Kwp 注入済み（CGT 完了）。PIN 入力済み（Cp0→Enter 完了）。PAN 取得済み（C22 positive 5 秒以内）。
- Postcondition: `_lastEncryptedPinBlock` に 16 バイトの暗号化 PIN ブロックが保存。デバイス内 PIN データおよび Kwp が消去。

## Flowchart

```mermaid
flowchart TD
    Start(["EncryptPinBlockAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        LOG[/"CpB 送信中 ログ"/]
        CHK_LEN["ResponseData.Length >= 21 OK"]
        EXTRACT["Buffer.BlockCopy(response, 5, block, 0, 16)"]
        STORE["StoreLastEncryptedPinBlock(block)<br/>_lastEncryptedPinBlock 更新"]
        LOG_SUCC[/"SUCC: 16バイト暗号化 PIN ブロック ログ"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand({ C 70H 42H }, 10000ms)<br/>← P 70H 42H st1 st0 + 16bytes encrypted block"/]
    end

    Return(["return Success=true, Data=byte[16]"])

    Start --> CHECK --> LOG --> EXEC --> CHK_LEN --> EXTRACT --> STORE --> LOG_SUCC --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **レスポンスレイアウトの詳細は?** | `'P' 70H 42H st1 st0` + 16 バイト暗号化ブロック = 最低 21 バイト（`DeviceManager.cs:558`） |
| **デバイス側の Kwp は消去されるか?** | CpB 実行後にデバイスが消去する（スペック §8.1）。次回の PIN 暗号化には再度 CGT が必要 |
| **ホスト側 Kwp は消去されるか?** | されない。`_currentKwp` は `DecryptPinBlock` のために保持する（`DeviceManager.cs:35`） |

## Annotations

- Precondition: PIN・PAN デバイスバッファ双方に保持済み、C22 positive から 5 秒以内
- Postcondition: `_lastEncryptedPinBlock != null`
- Verification test: ハードウェアテスト待ち
