# ReadPinKeystrokeAsync -- UC-E3: ペイロード不足

## What This UC Does

**Cp1 に対して positive が返ったが、ResponseData の長さが 6 バイト未満だった場合。**

- Precondition: デバイス接続済み。Cp1 positive だがレスポンスが短い。
- Postcondition: result は Success=true のまま返る（警告ログのみ）。

## Flowchart

```mermaid
flowchart TD
    Start(["ReadPinKeystrokeAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        CHK_OK["result.Success OK"]
        CHK_LEN{"ResponseData.Length >= 6?"}
        LOG_WARN[/"WARN: ペイロード N バイト (< 6) ログ出力"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand(Cp1, 5000ms)<br/>← positive, 短いレスポンス"/]
    end

    Return(["return result (Success=true, 短ペイロード)"])

    Start --> CHECK --> EXEC --> CHK_OK --> CHK_LEN
    CHK_LEN -->|"No"| LOG_WARN --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **なぜ Success=true のまま返すか?** | `DeviceManager.cs:481` は警告ログを出力するだけで result を返す。エラーとして扱う設計ではない |

## Annotations

- Source: `DeviceManager.cs:481`
