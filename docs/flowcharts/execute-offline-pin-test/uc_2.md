# execute-offline-pin-test -- UC-2: オフラインPIN必須、PIN不一致（残試行あり）

## What This UC Does

**EMV Level-2が成功し、CnFが `0x4E`（'N'）を返したが、応答バイト[5]（残試行数）が1以上の場合。カードはブロックされていない。**

- Precondition: UC-1と同じ。ICCカード挿入済み、接続済み
- Postcondition: `PinTestResult.Success == false`、残試行数がメッセージに含まれる。デバイス内ICCのPIN試行カウンタが1減る

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteOfflinePinTestAsync()"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        PHASE_A["フェーズA (UC-1と同一)<br/>Cn0 → Cn6 → CnZ → CnA → CnB → CnC → CnQ"]

        subgraph PHASE_B ["Phase B -- ExecuteOfflinePinFlow"]
            CP0[/"Cp0 (43 70 30 00 04): PINPADオープン"/]
            POLL["Cp1 ポーリング<br/>→ Enter (0x18) 受信"]
            CNF[/"CnF (43 6E 46): OfflinePINVerify<br/>→ 応答[0] = 0x4E ('N')"/]
            CHK_REMAIN{"応答[5] (残試行数) > 0?"}
            SET_FAIL["Success=false<br/>Message: FAILED — incorrect PIN<br/>(remaining attempts: N)"]
        end
    end

    Return(["return PinTestResult { Success = false }"])

    Start --> PHASE_A --> CP0 --> POLL --> CNF
    CNF --> CHK_REMAIN
    CHK_REMAIN -->|"YES (残試行あり)"| SET_FAIL
    SET_FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **CnF 応答[5] で残試行数を読む根拠は?** | `PinService.cs:337`: `int remaining = responseVerify.ResponseData.Length > 5 ? responseVerify.ResponseData[5] : 0` |
| **残試行数が 0 の場合は別 UC になる理由は?** | 応答 `0x4E` かつ残試行数0はカードブロックを意味し、メッセージとログレベルが異なる（`PinService.cs:339-342`） → [uc_e4.md](uc_e4.md) 参照 |
| **このUCでカードのPIN試行カウンタは消費されるか?** | はい。CnFがカード内でPINを照合するため、不一致のたびにICCのカウンタが1減る。ソースコード上の制御は不要（ICC が自律的に管理する） |

## Annotations

- Precondition: デバイス接続済み、ICC カード挿入済み、カードブロック未
- Postcondition: `PinTestResult.Success == false`、ICC PIN試行カウンタが減少
