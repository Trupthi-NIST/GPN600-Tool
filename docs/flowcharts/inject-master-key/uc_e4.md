# InjectMasterKeyAsync -- UC-E4: コマンド失敗（ネガティブ応答）

## What This UC Does

**TR-31 ブロック送信後にデバイスがネガティブ応答（NpXXX）を返した場合、`NEGATIVE_RESPONSE_ERROR` を返す。**

- Precondition: `IsConnected == true`。Kt / Km 正常。TR-31 生成成功。しかしデバイスが CGʹ を拒否（例: Kt が不一致）
- Postcondition: Km は変更されない。ktBytes / kmBytes / encrypted は SecureClear 済み

## Flowchart

```mermaid
flowchart TD
    Start(["InjectMasterKeyAsync(ktHex, kmHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN["IsConnected = true (通過)"]
        VALIDATE["Kt/Km 検証 OK"]
        CONV["HexStringToBytes"]
    end

    subgraph L3_CRYPTO ["Layer 3 -- Tr31Aes128Crypto"]
        TR31["EncryptKeKeyAes128 成功<br/>→ 144バイト TR-31"]
    end

    subgraph L2_CMD ["Layer 2 -- DeviceManager"]
        BUILD["コマンド構築: 'C''G'0x60 + TR-31"]
        EXEC["ExecuteCommand(command, 5000ms)"]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper / NidecLib.dll"]
        NIDEC[/"USB送信 → デバイスから<br/>ネガティブ応答 'N'pXXX を受信"/]
        IS_NEG["IsNegativeResponse = true<br/>ErrorCode = NEGATIVE_RESPONSE_ERROR(0x0100)"]
    end

    subgraph L2_LOG ["Layer 2 -- DeviceManager"]
        LOG_ERR["ログ: Km injection failed"]
        FINALLY["finally: SecureClear(ktBytes, kmBytes, encrypted)"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0100"])

    Start --> CHK_CONN --> VALIDATE --> CONV --> TR31
    TR31 --> BUILD --> EXEC --> NIDEC --> IS_NEG
    IS_NEG --> LOG_ERR --> FINALLY --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **ネガティブ応答の判定はどこで行われるか?** | `DeviceManager.cs:1201-1210` — `NidecLibWrapper.IsNegativeResponse(response)` が true の場合に `NEGATIVE_RESPONSE_ERROR(0x0100)` を返す |
| **どのような原因でネガティブ応答になるか?** | Kt の値がデバイスに設定されたものと不一致。デバイスが既に特定のエラー状態にある等 |
| **SecureClear は実行されるか?** | はい。`finally` ブロックは成功・失敗・例外いずれの場合も実行される（`DeviceManager.cs:324-328`） |

## Annotations

- Precondition: `IsConnected == true`、Kt/Km 正常、TR-31 生成成功、デバイスが拒否
- Postcondition: Km 変更なし。ktBytes/kmBytes/encrypted SecureClear 済み
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.2
