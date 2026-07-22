# InjectMasterKeyAsync -- UC-E5: 例外発生

## What This UC Does

**TR-31 暗号化または `ExecuteCommand` 中に例外がスローされた場合、`UNKNOWN_ERROR(0x0018)` を返す。**

- Precondition: `IsConnected == true`。Kt / Km 正常。しかし `Tr31Aes128Crypto.EncryptKeKeyAes128` または NidecLib P/Invoke で例外発生
- Postcondition: ktBytes / kmBytes / encrypted は `finally` で SecureClear 済み（null の場合は SafeNull 処理）

## Flowchart

```mermaid
flowchart TD
    Start(["InjectMasterKeyAsync(ktHex, kmHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN["IsConnected = true (通過)"]
        VALIDATE["Kt/Km 検証 OK"]
        CONV["HexStringToBytes"]
    end

    subgraph L3_CRYPTO ["Layer 3 -- Tr31Aes128Crypto / Aes128Crypto"]
        TR31["EncryptKeKeyAes128 or<br/>ExecuteCommand → 例外スロー"]
    end

    subgraph L2_CATCH ["Layer 2 -- DeviceManager (catch / finally)"]
        CATCH["catch(Exception ex)<br/>ログ: Exception during Km injection"]
        FINALLY["finally: SecureClear(ktBytes, kmBytes, encrypted)"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0018, ErrorMessage=ex.Message"])

    Start --> CHK_CONN --> VALIDATE --> CONV --> TR31
    TR31 -->|"Exception"| CATCH
    CATCH --> FINALLY --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **どのような例外が発生しうるか?** | `Tr31Aes128Crypto.EncryptKeKeyAes128` の引数チェック例外（16バイト以外）、`RandomNumberGenerator` の初期化失敗、`NidecLibWrapper.ExecuteCommand` の P/Invoke 例外等 |
| **finally ブロックは例外時も実行されるか?** | はい。`finally` は catch の後に必ず実行される（`DeviceManager.cs:323-328`） |
| **null のバイト配列に SecureClear を呼ぶと?** | `Aes128Crypto.SecureClear` は `if (data != null)` でガードされているため安全（`Aes128Crypto.cs:69`） |

## Annotations

- Precondition: `IsConnected == true`、Kt/Km 正常
- Postcondition: 全バイト配列 SecureClear 済み
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.2
