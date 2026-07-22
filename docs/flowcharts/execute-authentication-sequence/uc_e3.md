# ExecuteAuthenticationSequenceAsync -- UC-E3: CGQ または CGR 失敗（Ke/Kwa 注入エラー）

## What This UC Does

**Step 1（CGQ）または Step 2（CGR）でデバイスがネガティブ応答を返した場合、その結果を直接返してシーケンスを中断する。**

- Precondition: `IsConnected == true`。パラメータ正常。CGQ または CGR に対してデバイスがネガティブ応答
- Postcondition: CGQ 失敗の場合 `_currentKe` は更新されない。CGR 失敗の場合 `_currentKe` は更新済みだが `_currentKwa` は未設定。全バイト列は SecureClear 済み

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteAuthenticationSequenceAsync"])

    subgraph L2_GUARD ["Layer 2 -- DeviceManager"]
        VALIDATE["接続・パラメータ検証 OK"]
        CONV["masterKeyBytes = HexStringToBytes(masterKeyHex)"]
    end

    subgraph L2_CGQ ["Step 1: CGQ"]
        CGQ["EncryptAndInjectKeyAsync(0x51, Ke)"]
        CHK_CGQ{"CGQ 成功?"}
        STORE_KE["StoreKe(keBytes)"]
    end

    subgraph L2_CGR ["Step 2: CGR"]
        CGR["EncryptAndInjectKeyAsync(0x52, Kwa)"]
        CHK_CGR{"CGR 成功?"}
    end

    FINALLY_A["finally: SecureClear"]
    FINALLY_B["finally: SecureClear"]
    RET_CGQ_FAIL(["return (CGQ失敗結果)<br/>ErrorCode=0x0100等"])
    RET_CGR_FAIL(["return (CGR失敗結果)<br/>ErrorCode=0x0100等"])

    Start --> VALIDATE --> CONV --> CGQ --> CHK_CGQ
    CHK_CGQ -->|"No"| FINALLY_A --> RET_CGQ_FAIL
    CHK_CGQ -->|"Yes"| STORE_KE --> CGR --> CHK_CGR
    CHK_CGR -->|"No"| FINALLY_B --> RET_CGR_FAIL
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **CGQ 失敗時に _currentKe は変更されるか?** | されない。`StoreKe` は `CHK_CGQ` 成功後のみ実行される（`DeviceManager.cs:851-854`） |
| **CGR 失敗時に _currentKe はどうなるか?** | `StoreKe` 済みなので CGQ で注入した Ke が `_currentKe` に残る（`DeviceManager.cs:854`） |
| **EncryptAndInjectKeyAsync 内の SecureClear は?** | `EncryptAndInjectKeyAsync` の `finally` で `generated`（自動生成した鍵）が消去される（`DeviceManager.cs:971`）。`ExecuteAuthenticationSequenceAsync` の `finally` は別途 `masterKeyBytes` 等を消去 |
| **ネガティブ応答の ErrorCode は?** | `ExecuteCommand` の `IsNegativeResponse` 判定により `NEGATIVE_RESPONSE_ERROR = 0x0100`（`DeviceManager.cs:1201-1210`） |

## Annotations

- Precondition: パラメータ正常、デバイスが CGQ または CGR を拒否
- Postcondition: CGQ 失敗: `_currentKe` 変化なし。CGR 失敗: `_currentKe` = 新しい Ke
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.4, §6.5
