# execute-set-emv-config -- UC-E2: 予期しない応答

## What This UC Does

**ExecuteCommand は成功（Positive Response）だが、応答データの先頭バイトが `0x50`（'P'）でない場合。**

- Precondition: デバイス接続済み、CnCコマンドはデバイスに届いたがCAPK設定が拒否された
- Postcondition: `false` を返す。応答HEXがトレースログに記録される

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteSetEmvConfigAsync(capk)"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        BUILD["BuildCnCCommand(capk)"]
        SEND[/"CnC送信 (43 6E 43 + payload)<br/>→ Positive Response (Success=true)"/]
        CHK_RESP{"応答[0] == 0x50?"}
        LOG_HEX["TRACE: 'CnC unexpected response: {HEX}'"]
        LOG_WARN["WARN: 'EMV configuration: unexpected response'"]
    end

    Return(["return false"])

    Start --> BUILD --> SEND --> CHK_RESP
    CHK_RESP -->|"0x50以外"| LOG_HEX --> LOG_WARN --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **応答が null の場合はどうなるか?** | `PinService.cs:104`: `responseC.ResponseData != null && responseC.ResponseData.Length > 0 && responseC.ResponseData[0] == 0x50` のため、null または長さ0の場合も「予期しない応答」としてこのUCの分岐に入り `false` を返す |
| **このUCが発生する典型的なケースは?** | CAPKのModulusまたはHashが正しくない場合にデバイスがアプリケーションレベルの拒否応答を返す可能性がある。ただし具体的なエラー応答フォーマットは仕様書 -01 未確認 |

## Annotations

- Precondition: デバイス接続済み
- Postcondition: `return false`
