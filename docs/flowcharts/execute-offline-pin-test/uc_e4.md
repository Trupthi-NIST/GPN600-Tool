# execute-offline-pin-test -- UC-E4: CnF失敗またはカードブロック

## What This UC Does

**ポーリングが正常に完了してEnterを受信した後、CnFコマンドが失敗するか、`0x4E`（'N'）応答かつ残試行数0（カードブロック）を返す場合。**

- Precondition: フェーズA成功、Cp0成功、Cp1ポーリングでEnter受信済み
- Postcondition: `PinTestResult.Success == false`。カードブロック時はICCが永続的に使用不能

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteOfflinePinFlow(result)<br/>Cp0/Cp1 成功済み"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        CNF[/"CnF (43 6E 46): OfflinePINVerify"/]
        CHK_SUCCESS{"CnF成功?"}
        SET_CNF_ERR["Message: 'CnF (OfflinePINVerify) failed: ...'"]
        CHK_LEN{"応答 >= 5バイト?"}
        SET_SHORT["Message: 'PIN verification:<br/>invalid response (too short)'"]
        CHK_RESP{"応答[0]?"}
        CHK_REMAIN{"応答[5] > 0?"}
        SET_WRONG["Success=false<br/>Message: FAILED — incorrect PIN<br/>(remaining: N)"]
        SET_BLOCKED["Success=false<br/>Message: FAILED — card blocked<br/>(no attempts remaining)"]
        SET_UNKNOWN["Message: 'PIN verification:<br/>unknown response'"]
    end

    RETURN_FAIL(["return PinTestResult { Success = false }"])

    Start --> CNF --> CHK_SUCCESS
    CHK_SUCCESS -->|"NG"| SET_CNF_ERR --> RETURN_FAIL
    CHK_SUCCESS -->|"OK"| CHK_LEN
    CHK_LEN -->|"<5バイト"| SET_SHORT --> RETURN_FAIL
    CHK_LEN -->|">=5バイト"| CHK_RESP
    CHK_RESP -->|"0x50 'P'"| RETURN_OK(["return PinTestResult {Success=true}"])
    CHK_RESP -->|"0x4E 'N'"| CHK_REMAIN
    CHK_RESP -->|"その他"| SET_UNKNOWN --> RETURN_FAIL
    CHK_REMAIN -->|"YES (残試行あり)"| SET_WRONG --> RETURN_FAIL
    CHK_REMAIN -->|"NO (残試行=0)"| SET_BLOCKED --> RETURN_FAIL
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **CnF Negative Response とはどう区別するか?** | `DeviceCommandResult.Success == false` はP/InvokeエラーまたはNegative Response（'N'で始まるデバイスエラー）。`응答[0] == 0x4E` はPositive Responseのうち「PIN不一致」を意味するアプリケーションレベルの失敗。両者は異なるレイヤーで処理される (`PinService.cs:315,329,335`) |
| **カードブロック時に応答[5]を参照する根拠は?** | `PinService.cs:337`: `int remaining = responseVerify.ResponseData.Length > 5 ? responseVerify.ResponseData[5] : 0`。仕様書（-01）でのCnF応答フォーマット定義が確認できていない（UNKNOWNSを参照） |
| **応答が5バイト未満の「too short」はいつ発生するか?** | 通常は発生しない。デバイスが壊れたフレームを返した場合のガード (`PinService.cs:323`) |
| **「unknown response」はいつ発生するか?** | 応答[0]が `0x50` でも `0x4E` でもない場合。通常のデバイス動作では発生しないが、プロトコル違反のガードとして存在する (`PinService.cs:345`) |

## Annotations

- Precondition: Cp0成功、Cp1でEnter受信済み
- Postcondition: `PinTestResult.Success == false`。`0x4E` + 残試行0の場合はICCがブロック状態になる
