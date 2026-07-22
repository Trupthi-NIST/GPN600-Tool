# execute-set-emv-config -- UC-E1: CnCコマンド失敗

## What This UC Does

**ExecuteCommand が `Success == false` を返した場合（Negative Response、P/Invokeエラー、タイムアウト等）。**

- Precondition: デバイス接続済みだが、CnCコマンドをデバイスが受け付けない
- Postcondition: `false` を返す。デバイスのCAPK状態は不定

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteSetEmvConfigAsync(capk)"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        BUILD["BuildCnCCommand(capk)"]
        SEND[/"CnC送信 (43 6E 43 + payload)"/]
        CHK_SUCCESS{"DeviceCommandResult<br/>.Success?"}
        LOG_ERR["ERROR: 'EMV configuration failed: {ErrorMessage}'"]
    end

    Return(["return false"])

    Start --> BUILD --> SEND --> CHK_SUCCESS
    CHK_SUCCESS -->|"false"| LOG_ERR --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **Negative Response（'N'始まり）はここに来るか?** | はい。`DeviceManager.ExecuteCommand` が `IsNegativeResponse` を検出した場合は `Success = false, ErrorCode = 0x0100` を返す (`DeviceManager.cs:1201`) |
| **例外はこのUCか?** | いいえ。`ExecuteSetEmvConfigAsync` の最外部 `catch` が処理する。`catch` 節は `return false` し、`Log(ERROR, ...)` する (`PinService.cs:119-122`) |

## Annotations

- Precondition: デバイス接続済み
- Postcondition: `return false`、デバイスCAPK状態不定
