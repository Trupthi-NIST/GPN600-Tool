# execute-offline-pin-test -- UC-E3: フェーズB PINタイムアウトまたはキャンセル

## What This UC Does

**フェーズAが成功した後、ユーザーがPINを入力しないまま最大時間を超過した、またはキャンセルボタン（Cancel=0x19）を押した場合に失敗を返す。**

- Precondition: フェーズA成功済み、Cp0（PINPADオープン）成功済み
- Postcondition: `PinTestResult.Success == false`、CnF は実行されない

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteOfflinePinFlow(result)"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        CP0[/"Cp0 (43 70 30 00 04): PINPADオープン<br/>→ 成功"/]

        subgraph POLLING ["ExecutePinPolling()"]
            INIT_POLL["pollCount = 0<br/>pinInputCompleted = false<br/>pinInputCanceled = false"]
            CP1[/"Cp1 (43 70 31): キー状態取得<br/>タイムアウト 2000ms"/]
            CHK_SUCCESS{"CP1成功?"}
            CHK_C4{"ErrorMessage に<br/>'C4' 含む?"}
            SET_TIMEOUT_DEV["Message: 'PIN input timeout'<br/>(デバイス側タイムアウト)"]
            SET_CP1_ERR["Message: 'Key input check failed'"]
            READ_KEY{"keyCode?"}
            ENTER["pinInputCompleted = true<br/>(0x18 Enter)"]
            CANCEL["pinInputCanceled = true<br/>(0x19 Cancel)"]
            DIGIT["継続 (0x20 数字)"]
            NOKEY["継続 (0x0A no key)"]
            INC_POLL["pollCount++"]
            CHK_DONE{"完了 or キャンセル<br/>or pollCount >= 600?"}
            CHK_CANCELLED{"pinInputCanceled?"}
            SET_CANCEL["Message: 'PIN input was cancelled'"]
            SET_MAX_TIMEOUT["Message: 'PIN input timeout<br/>— maximum polling attempts reached'"]
        end
    end

    RETURN_FAIL(["return PinTestResult { Success = false }"])

    Start --> CP0 --> INIT_POLL
    INIT_POLL --> CP1 --> CHK_SUCCESS
    CHK_SUCCESS -->|"NG"| CHK_C4
    CHK_C4 -->|"YES"| SET_TIMEOUT_DEV --> RETURN_FAIL
    CHK_C4 -->|"NO"| SET_CP1_ERR --> RETURN_FAIL
    CHK_SUCCESS -->|"OK"| READ_KEY
    READ_KEY -->|"0x18"| ENTER
    READ_KEY -->|"0x19"| CANCEL
    READ_KEY -->|"0x20"| DIGIT
    READ_KEY -->|"0x0A"| NOKEY
    ENTER --> INC_POLL
    CANCEL --> INC_POLL
    DIGIT --> INC_POLL
    NOKEY --> INC_POLL
    INC_POLL --> CHK_DONE
    CHK_DONE -->|"NO"| CP1
    CHK_DONE -->|"YES"| CHK_CANCELLED
    CHK_CANCELLED -->|"YES (キャンセル)"| SET_CANCEL --> RETURN_FAIL
    CHK_CANCELLED -->|"NO (タイムアウト)"| SET_MAX_TIMEOUT --> RETURN_FAIL
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **Cp1 の 2000ms タイムアウトとは?** | `ExecuteCommand` に渡すタイムアウト値。デバイスが1秒間キー入力なしで `0x0A` を返す設計のため、2000ms は余裕を持たせた値 (`PinService.cs:378`) |
| **C4 エラーコードとは?** | デバイス側がPINP入力セッションのタイムアウトを検出した場合のNegative Responseコード。この場合は Cp1 応答の `ErrorMessage` 文字列に "C4" が含まれる (`PinService.cs:381`) |
| **最大60秒（600回 × 100ms）の根拠は?** | テストツールとしての実用的な上限値。仕様書には明示されていない |
| **pollCount が 600 に達した場合でも Enter 受信済みであれば成功になるか?** | ならない。ループ条件は `!pinInputCompleted && !pinInputCanceled && pollCount < maxPollAttempts` であり、Enter受信後は `pinInputCompleted = true` となるためループを正常終了する。600回上限に達するのは Enter も Cancel も受信しなかった場合のみ (`PinService.cs:375`) |

## Annotations

- Precondition: Cp0 成功済み（PINPADが開いた状態）
- Postcondition: `PinTestResult.Success == false`、CnF 未実行
