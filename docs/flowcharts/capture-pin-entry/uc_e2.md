# CapturePinEntryAsync -- UC-E2: Cp0 失敗

## What This UC Does

**Cp0 コマンドに対してデバイスが negative response を返した、またはタイムアウトした場合。**

- Precondition: デバイス接続済み。Cp0 でデバイスが拒否またはタイムアウト。
- Postcondition: PINPAD は開放されない。ホスト状態変化なし。

## Flowchart

```mermaid
flowchart TD
    Start(["CapturePinEntryAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        LOG_ERR[/"Cp0 失敗ログ出力"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand(Cp0, 10000ms)<br/>← negative / timeout"/]
    end

    Return(["return Success=false,<br/>NEGATIVE_RESPONSE_ERROR (0x0100)<br/>または REPLY_TIMEOUT (0x0009)"])

    Start --> CHECK --> EXEC --> LOG_ERR --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **negative の原因は何か?** | Kwp がデバイスに注入されていない、またはデバイスの内部状態が不正 |
| **タイムアウトの場合は?** | `NidecLibWrapper.ExecuteCommand` が REPLY_TIMEOUT を返し、`ExecuteCommand` がそのコードで Fail を返す |

## Annotations

- Precondition: デバイス接続済み
- Postcondition: PINPAD 未開放、状態変化なし
