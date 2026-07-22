# ExecuteAuthenticationSequenceAsync -- UC-E7: 例外発生

## What This UC Does

**認証シーケンスの任意のステップで例外がスローされた場合、`UNKNOWN_ERROR(0x0018)` を返す。`finally` ブロックで全バイト列のゼロ消去を保証する。**

- Precondition: `IsConnected == true`。パラメータ正常。TR-31 暗号化、AES-ECB、NidecLib P/Invoke のいずれかで例外発生
- Postcondition: masterKeyBytes / providedKe / providedKwa / kwaBytes / rndDtA は SecureClear 済み（null 安全）。`_currentKe` / `_currentKwa` の状態は例外発生ステップに依存

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteAuthenticationSequenceAsync"])

    subgraph L2_TRY ["Layer 2 -- DeviceManager (try ブロック任意のステップ)"]
        ANY_STEP["CGQ / CGR / CG7 / CG8<br/>またはヘルパー関数で例外スロー"]
    end

    subgraph L2_CATCH ["Layer 2 -- DeviceManager (catch)"]
        CATCH["catch(Exception ex)<br/>WriteTrace: EXCEPTION in authentication sequence<br/>OnLogMessage: ERROR"]
        BUILD_FAIL["DeviceCommandResult<br/>Success=false, ErrorCode=0x0018, ErrorMessage=ex.Message"]
    end

    subgraph L2_FINALLY ["Layer 2 -- DeviceManager (finally)"]
        SC["SecureClear:<br/>masterKeyBytes, providedKe,<br/>providedKwa, kwaBytes, rndDtA"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0018"])

    Start --> ANY_STEP
    ANY_STEP -->|"Exception"| CATCH --> BUILD_FAIL --> SC --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **catch はどこにあるか?** | `DeviceManager.cs:880-889` — `ExecuteAuthenticationSequenceAsync` の外側 try/catch |
| **EncryptAndInjectKeyAsync 内部の例外は外側 catch に到達するか?** | `EncryptAndInjectKeyAsync` 自身も catch を持ち `UNKNOWN_ERROR` を返す（`DeviceManager.cs:959-967`）。そのため内部例外は通常 `Success=false` として返され、外側 catch には到達しない |
| **SecureClear で null を渡しても安全か?** | 安全。`Aes128Crypto.SecureClear` は `if (data != null)` でガードされている（`Aes128Crypto.cs:69`） |
| **_currentKe はどうなるか?** | CGQ 成功後に例外が発生した場合、`StoreKe` 済みなので `_currentKe` に Ke が残る |

## Annotations

- Precondition: `IsConnected == true`、パラメータ正常、処理中に例外
- Postcondition: 全一時バイト列 SecureClear 済み
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.4, §6.5, §7.1, §7.2
