# CapturePinEntryAsync -- UC-E1: 未接続

## What This UC Does

**`IsConnected == false` の状態で呼び出された場合、即座に DEVICE_NOT_CONNECTED_ERROR を返す。**

- Precondition: デバイス未接続
- Postcondition: 状態変化なし

## Flowchart

```mermaid
flowchart TD
    Start(["CapturePinEntryAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK{"IsConnected?"}
        FAIL["Fail(DEVICE_NOT_CONNECTED_ERROR)"]
    end

    Return(["return Success=false,<br/>DEVICE_NOT_CONNECTED_ERROR (0x0003)"])

    Start --> CHK -->|"No"| FAIL --> Return
```

## Annotations

- Precondition: `IsConnected == false`
- Source: `DeviceManager.cs:434`
