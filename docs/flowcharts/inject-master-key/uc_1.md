# InjectMasterKeyAsync -- UC-1: 正常注入（バージン状態のデバイス）

## What This UC Does

**有効な Kt / Km を与え、接続済みのバージン状態デバイスへ Km を恒久注入して成功を返す。**

- Precondition: `IsConnected == true`。Kt・Km が32文字の正しい16進文字列。デバイスは Km 未設定（またはKm設定済みでべき等応答）
- Postcondition: デバイス内に Km が書き込まれる。kt/km/encrypted バイト列は SecureClear 済み。`Success=true` を返す

## Flowchart

```mermaid
flowchart TD
    Start(["InjectMasterKeyAsync(ktHex, kmHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN["接続チェック: IsConnected = true"]
        CHK_KT["IsValidHexString(ktHex, 16) = true"]
        CHK_KM["IsValidHexString(kmHex, 16) = true"]
        TRACE["トレース: === Master Key Injection Started ==="]
        CONV["HexStringToBytes: ktBytes, kmBytes"]
        BUILD["コマンド構築:<br/>'C''G'0x60 + TR-31ブロック"]
        EXEC["ExecuteCommand(command, 5000ms)"]
        CHK_RES["応答: ポジティブ (Success=true)"]
        LOG["ログ: Km injection accepted"]
        FINALLY["finally: SecureClear(ktBytes, kmBytes, encrypted)"]
    end

    subgraph L3_CRYPTO ["Layer 3 -- Tr31Aes128Crypto"]
        TR31["EncryptKeKeyAes128(ktBytes, kmBytes)<br/>CMAC-AES-128 → ENC/MAC鍵導出<br/>CBC暗号化(IV=MAC)<br/>→ 144バイト ASCII TR-31"]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper / NidecLib.dll"]
        NIDEC[/"NidecLib ExecuteCommand<br/>USB送信: 'C''G'0x60 + TR-31<br/>USB受信: 'P''G'0x60 st1 st0"/]
    end

    Return(["return Success=true, ErrorCode=0x0000"])

    Start --> CHK_CONN --> CHK_KT --> CHK_KM --> TRACE
    TRACE --> CONV --> TR31 --> BUILD --> EXEC
    EXEC --> NIDEC --> CHK_RES --> LOG --> FINALLY --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **CGʹ コマンドのバイト列は?** | `'C'(43H) 'G'(47H) 0x60` + 144バイト TR-31 ASCII ブロック（`DeviceManager.cs:292-296`） |
| **TR-31 ヘッダの意味は?** | `D0144K1AD00N0000` — Version D, 144バイト, KeyUsage=K1(Ke), Algorithm=A(AES), ModeOfUse=D(Derive), 鍵数00, Export=N, Optional=0000（`Tr31Aes128Crypto.cs:29`） |
| **既に Km が設定済みのデバイスへ送ると?** | デバイスはポジティブ応答を返す（べき等）。Km は変更されない。仕様書 §6.2 に明記（`DeviceManager.cs:257-263`） |
| **SecureClear のタイミングは?** | try/catch の後 `finally` で必ず実行。例外発生時もゼロ消去される（`DeviceManager.cs:324-328`） |
| **タイムアウトは?** | `CommandTimeoutMs = 5000` ms（`DeviceManager.cs:22`） |

## Annotations

- Precondition: `IsConnected == true`、Kt/Km が正しい32文字16進文字列
- Postcondition: デバイスに Km 書き込み完了（不可逆）。`Success=true`
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.2
