# EncryptPinBlockAsync -- UC-E2: CpB negative（PIN/PAN 未取得）

## What This UC Does

**CpB に対してデバイスが negative response を返した場合（error 02 = PIN 未取得、error 04 = PAN 未取得）。**

- Precondition: デバイス接続済み。PIN または PAN がデバイスバッファにない。
- Postcondition: `_lastEncryptedPinBlock` は変化しない。デバイスの PIN/PAN バッファ状態は不定。

## Flowchart

```mermaid
flowchart TD
    Start(["EncryptPinBlockAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        CHK_OK{"result.Success?"}
        LOG_ERR[/"ERROR: CpB failed<br/>error 02/04 = PIN or PAN missing ログ"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand(CpB, 10000ms)<br/>← negative (Np02 or Np04 or other)"/]
    end

    Return(["return result (Success=false,<br/>NEGATIVE_RESPONSE_ERROR 0x0100)"])

    Start --> CHECK --> EXEC --> CHK_OK
    CHK_OK -->|"No"| LOG_ERR --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **error 02/04 の意味は?** | スペック §8.1 より: error 02 = PIN データなし、error 04 = PAN データなし（`DeviceManager.cs:553`、ソースコメント） |
| **失敗後に再実行できるか?** | Capture PAN（C90→C22）と Capture PIN（Cp0）をやり直してから CpB を再実行する必要がある |

## Annotations

- Source: `DeviceManager.cs:549`
