# CapturePanAsync -- UC-E4: C22 ハードエラー

## What This UC Does

**C22 ポーリング中に NEGATIVE_RESPONSE_ERROR でも NO_ERROR でもないエラーコードが返った場合、ループを即時中断する。**

- Precondition: C90 成功。C22 でハードエラー（タイムアウト、通信断等）が発生。
- Postcondition: `OnMagSwipePollingEnded(false)` 発火。

## Flowchart

```mermaid
flowchart TD
    Start(["CapturePanAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        C90_OK["C90 成功 → OnMagReadEnabled 発火"]
        LOOP["C22 ループ"]
        CHK_ERR{"errorCode == NO_ERROR<br/>または NEGATIVE_RESPONSE_ERROR?"}
        LOG_ERR[/"C22 polling failed ログ出力"/]
        FIRE_END[/"OnMagSwipePollingEnded(false)"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        C22[/"ExecuteCommand(C22, 5000ms)<br/>← ハードエラー (REPLY_TIMEOUT 等)"/]
    end

    Return(["return result (Success=false, ハードエラーコード)"])

    Start --> C90_OK --> LOOP --> C22 --> CHK_ERR
    CHK_ERR -->|"Neither"| LOG_ERR --> FIRE_END --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **分岐条件はどこか?** | `DeviceManager.cs:745` — `result.ErrorCode != NO_ERROR && result.ErrorCode != NEGATIVE_RESPONSE_ERROR` のとき即 return |
| **NEGATIVE_RESPONSE_ERROR は継続するか?** | する。negative は「スワイプなし」の正常応答として扱い、次のポーリングへ進む（`DeviceManager.cs:745`） |

## Annotations

- Source: `DeviceManager.cs:745`
