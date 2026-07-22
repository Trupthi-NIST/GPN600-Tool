# ReadPinKeystrokeAsync -- UC-E2: Cp1 negative（バッファ空等）

## What This UC Does

**Cp1 に対してデバイスが negative response を返した場合（Np102 キュー空、または PINPAD 未開放）。**

- Precondition: デバイス接続済み。PIN バッファが空、または Enter がまだ押されていない。
- Postcondition: 状態変化なし。

## Flowchart

```mermaid
flowchart TD
    Start(["ReadPinKeystrokeAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        CHK_OK{"result.Success?"}
        LOG_WARN[/"WARN: no data ログ<br/>(PINPAD 未クローズ or キュー空)"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand(Cp1, 5000ms)<br/>← negative (Np102 etc.)"/]
    end

    Return(["return Success=false,<br/>NEGATIVE_RESPONSE_ERROR (0x0100)"])

    Start --> CHECK --> EXEC --> CHK_OK
    CHK_OK -->|"No"| LOG_WARN --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **4 桁 PIN の場合 5 回目以降は?** | 正常動作として 6 回目の Cp1 は negative（Np102 キュー空）が返る（`DeviceManager.cs:460`、ソースコメント参照） |

## Annotations

- Source: `DeviceManager.cs:473`
