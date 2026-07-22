# LoadPinKeysAsync -- UC-E7: 例外

## What This UC Does

**暗号処理中（TR-31 生成、AES 演算）に例外が発生した場合、UNKNOWN_ERROR を返す。**

- Precondition: デバイス接続済み。パラメータ有効。暗号処理中に例外が発生。
- Postcondition: `finally` ブロックで中間鍵バイトが `SecureClear` により消去される。`_currentKwp` は変化しない。

## Flowchart

```mermaid
flowchart TD
    Start(["LoadPinKeysAsync(masterKeyHex, ...)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECKS["接続・パラメータチェック OK"]
        TRY["try ブロック実行中"]
        EX["Exception 発生<br/>(ArgumentException 等)"]
        CATCH["catch(Exception ex)<br/>OnLogMessage ERROR ログ出力"]
        FINALLY["finally: SecureClear<br/>(masterKeyBytes, providedKe, providedKwp,<br/>keBytes, kwpBytes)"]
    end

    Return(["return Success=false,<br/>UNKNOWN_ERROR (0x0018)"])

    Start --> CHECKS --> TRY --> EX --> CATCH --> FINALLY --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **例外 catch の場所はどこか?** | `DeviceManager.cs:404` — `catch (Exception ex)` |
| **finally はどこか?** | `DeviceManager.cs:414` — masterKeyBytes・providedKe・providedKwp・keBytes・kwpBytes を SecureClear |
| **Kwp は finally でクリアされるか?** | コメント通り意図的に除外（`DeviceManager.cs:415`）。Kwp は `_currentKwp` フィールドに保持し続ける |

## Annotations

- Precondition: 暗号処理中に任意の例外が発生
- Postcondition: 中間バイトは消去済み。`_currentKwp` は変化しない
