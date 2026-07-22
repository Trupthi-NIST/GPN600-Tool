# EncryptPinBlockAsync -- UC-E3: レスポンスペイロード不足

## What This UC Does

**CpB に対して positive が返ったが、ResponseData が 21 バイト未満だった場合（警告のみ、Success=true で返す）。**

- Precondition: デバイス接続済み。CpB positive だがペイロード短。
- Postcondition: `_lastEncryptedPinBlock` は更新されない（`Data = null`）。

## Flowchart

```mermaid
flowchart TD
    Start(["EncryptPinBlockAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        CHK_OK["result.Success OK"]
        CHK_LEN{"ResponseData.Length >= 21?"}
        LOG_WARN[/"WARN: N バイト (< 21) ペイロード不足"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand(CpB, 10000ms)<br/>← positive, 短いレスポンス"/]
    end

    Return(["return Success=true, Data=null"])

    Start --> CHECK --> EXEC --> CHK_OK --> CHK_LEN
    CHK_LEN -->|"No"| LOG_WARN --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **なぜ Success=true を返すか?** | `DeviceManager.cs:569` は WARN ログのみ。短ペイロードは実運用では未観測であり、将来の仕様変更への対応のため失敗扱いにしていない |

## Annotations

- Source: `DeviceManager.cs:569`
