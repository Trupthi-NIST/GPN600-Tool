# InjectMasterKeyAsync -- overview

## What This API Does (One Sentence)

**Km を Kt 下に TR-31 AES-128 でラップし、CGʹ コマンドとしてデバイスへ送信してマスター鍵を恒久注入する。**

- デバイスライフサイクルに1回だけ有効。既に注入済みの場合はポジティブ応答のみ返す（べき等）
- Kt / Km バイト列は `finally` ブロックで必ず `Aes128Crypto.SecureClear` によりゼロ消去される
- コマンドタイムアウトは 5000ms（`DeviceManager.cs:22`）

## High-Level Flow

1. 接続状態チェック
2. Kt 形式検証（32文字16進）
3. Km 形式検証（32文字16進）
4. Kt / Km を16進文字列からバイト列へ変換
5. `Tr31Aes128Crypto.EncryptKeKeyAes128` で TR-31 ブロック生成（ヘッダ `D0144K1AD00N0000`）
6. コマンドバイト列構築: `'C' 'G' 0x60` + 144バイト TR-31
7. `ExecuteCommand` でデバイスへ送信
8. 応答確認し結果を返す
9. `finally`: Kt / Km / encrypted バイト列を SecureClear

## Flowchart

```mermaid
flowchart TD
    START(["InjectMasterKeyAsync(ktHex, kmHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager (非同期オーケストレーション)"]
        CHK_CONN{"接続済みか?"}
        CHK_KT{"Kt = 32文字16進か?"}
        CHK_KM{"Km = 32文字16進か?"}
        TRACE_START["トレースログ開始<br/>(=== Master Key Injection Started ===)"]
        CONV["Kt/Km を HexString → byte[] に変換"]
    end

    subgraph L3_CRYPTO ["Layer 3 -- Tr31Aes128Crypto / Aes128Crypto"]
        TR31["EncryptKeKeyAes128(ktBytes, kmBytes)<br/>ヘッダ: D0144K1AD00N0000<br/>→ 144バイト TR-31 ブロック生成"]
    end

    subgraph L2_CMD ["Layer 2 -- DeviceManager (コマンド送信)"]
        BUILD_CMD["コマンド構築:<br/>'C' 'G' 0x60 + TR-31 ブロック (147バイト)"]
        EXEC["ExecuteCommand(command, 5000ms)"]
        CHK_RESULT{"成功か?"}
        LOG_SUCC["ログ: Km injection accepted"]
        LOG_FAIL["ログ: Km injection failed"]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper (P/Invoke)"]
        NIDEC["NidecLib.dll ExecuteCommand<br/>→ デバイスへ USB 送信"]
    end

    FINALLY["finally: SecureClear<br/>(ktBytes, kmBytes, encrypted)"]

    RET_OK(["return Success=true, ErrorCode=0x0000"])
    RET_NOT_CONN(["return DEVICE_NOT_CONNECTED_ERROR(0x0003)"])
    RET_INV_KT(["return INVALID_PARAMETER_ERROR(0x0012) Kt不正"])
    RET_INV_KM(["return INVALID_PARAMETER_ERROR(0x0012) Km不正"])
    RET_CMD_FAIL(["return DeviceCommandResult (Success=false)"])
    RET_EX(["return UNKNOWN_ERROR(0x0018) 例外"])

    START --> CHK_CONN
    CHK_CONN -->|"No"| RET_NOT_CONN
    CHK_CONN -->|"Yes"| CHK_KT
    CHK_KT -->|"No"| RET_INV_KT
    CHK_KT -->|"Yes"| CHK_KM
    CHK_KM -->|"No"| RET_INV_KM
    CHK_KM -->|"Yes"| TRACE_START
    TRACE_START --> CONV
    CONV --> TR31
    TR31 --> BUILD_CMD
    BUILD_CMD --> EXEC
    EXEC --> NIDEC
    NIDEC --> CHK_RESULT
    CHK_RESULT -->|"Yes"| LOG_SUCC
    CHK_RESULT -->|"No"| LOG_FAIL
    LOG_SUCC --> FINALLY
    LOG_FAIL --> FINALLY
    FINALLY --> RET_OK
    FINALLY --> RET_CMD_FAIL
    TR31 -->|"例外"| FINALLY
    FINALLY -->|"例外パス"| RET_EX
```

## Use Case Index

| UC | Title | Outcome | File |
|----|-------|---------|------|
| UC-1 | 正常注入（バージン状態のデバイス） | `Success=true, 0x0000` | [uc_1.md](uc_1.md) |
| UC-E1 | デバイス未接続 | `DEVICE_NOT_CONNECTED_ERROR(0x0003)` | [uc_e1.md](uc_e1.md) |
| UC-E2 | Kt パラメータ不正 | `INVALID_PARAMETER_ERROR(0x0012)` | [uc_e2.md](uc_e2.md) |
| UC-E3 | Km パラメータ不正 | `INVALID_PARAMETER_ERROR(0x0012)` | [uc_e3.md](uc_e3.md) |
| UC-E4 | コマンド失敗（ネガティブ応答） | `NEGATIVE_RESPONSE_ERROR(0x0100)` | [uc_e4.md](uc_e4.md) |
| UC-E5 | 例外発生 | `UNKNOWN_ERROR(0x0018)` | [uc_e5.md](uc_e5.md) |
