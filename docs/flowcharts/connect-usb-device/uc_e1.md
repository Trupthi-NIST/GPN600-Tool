# connect-usb-device -- UC-E1: 既に接続済みで呼び出された

## What This UC Does

**`ConnectUsbDeviceAsync` 呼び出し時点で `IsConnected == true` だったため、即座にエラーを返す。**

- Precondition: `IsConnected == true`
- Postcondition: 内部状態に変化なし。`Task.Run` は起動されず、`TraceOpen` / `ConnectDevice` は呼ばれない

## Flowchart

```mermaid
flowchart TD
    Start(["ConnectUsbDeviceAsync(pid, serialNumber)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK{"IsConnected == true?"}
        BUILD_ERR["DeviceConnectionResult 生成<br/>Success=false<br/>ErrorCode=DEVICE_ALREADY_CONNECTED_ERROR (0x0004)<br/>ErrorMessage='Device already connected'"]
    end

    Return(["return {Success=false,<br/>ErrorCode=DEVICE_ALREADY_CONNECTED_ERROR}"])

    Start --> CHK
    CHK -->|"Yes"| BUILD_ERR --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **なぜ Task.Run を起動しないのか？** | 既に接続済みであることは同期的に判断できるため、バックグラウンドスレッドの起動コストを避けている (`DeviceManager.cs:74-82`) |
| **このエラーを受けた呼び出し側はどう対処すべきか？** | `IsConnected` を確認し、必要なら `DisconnectDeviceAsync` を呼び出してから再接続する |

## Annotations

- Precondition: `IsConnected == true`
- Postcondition: 内部状態変化なし
