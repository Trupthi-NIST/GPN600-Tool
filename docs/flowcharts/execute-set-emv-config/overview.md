# execute-set-emv-config -- overview

## What This API Does (One Sentence)

**`BuildCnCCommand` でTLVエンコードしたCAPK設定コマンドを構築してデバイスに送信し、応答の先頭バイトで成否を判定する。**

- フルの Offline PIN テストを実行せず CAPK のみを設定したい場合に使用する
- `capk == null` の場合は `CapkConfig.GetDefaultConfig()` を使用する（Mastercard RID + index 0x99）
- 内部で `BuildCnCCommand` が唯一のコマンドを構築し、`ExecuteCommand` 1回で完結する

## High-Level Flow

1. `Task.Run` でバックグラウンドスレッドに移行
2. `BuildCnCCommand(capk)` でCnCコマンドバイト列を構築（固定TLVフィールド + CAPKフィールド）
3. `DeviceManager.ExecuteCommand(commandC, 5000)` でデバイスに送信
4. `DeviceCommandResult.Success == false` → `return false`
5. 応答データ[0] == `0x50` → `return true`
6. それ以外 → `return false`

## Flowchart

```mermaid
flowchart TD
    START(["ExecuteSetEmvConfigAsync(capk)"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        BUILD["BuildCnCCommand(capk)<br/>固定TLV + CAPK TLV を構築<br/>(FFA1:RID / FFA2:Index / FFA3:Modulus<br/>FFA4:Exponent / FFA5:Hash)"]
        SEND[/"CnC送信 (43 6E 43 + TLVペイロード)<br/>タイムアウト 5000ms"/]
        CHK_SUCCESS{"ExecuteCommand<br/>成功?"}
        LOG_ERR["ERROR ログ: 失敗メッセージ"]
        CHK_RESP{"応答[0] == 0x50?"}
        LOG_SUCC["SUCC ログ: 設定完了"]
        LOG_WARN["WARN ログ: unexpected response<br/>TRACE: 応答HEXを記録"]
    end

    RETURN_TRUE(["return true"])
    RETURN_FALSE(["return false"])

    START --> BUILD --> SEND --> CHK_SUCCESS
    CHK_SUCCESS -->|"NG"| LOG_ERR --> RETURN_FALSE
    CHK_SUCCESS -->|"OK"| CHK_RESP
    CHK_RESP -->|"0x50"| LOG_SUCC --> RETURN_TRUE
    CHK_RESP -->|"その他"| LOG_WARN --> RETURN_FALSE
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | CAPK設定成功 | `true` | [uc_1.md](uc_1.md) |
| UC-E1 | CnCコマンド失敗（Negative Response / タイムアウト） | `false` | [uc_e1.md](uc_e1.md) |
| UC-E2 | 予期しない応答（先頭バイトが `0x50` 以外） | `false` | [uc_e2.md](uc_e2.md) |
