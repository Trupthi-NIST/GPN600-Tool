# disconnect-device -- UC-E1: 未接続で呼び出された

## What This UC Does

**`DisconnectDeviceAsync` 呼び出し時点で `IsConnected == false` だったため、即座にエラーを返す。**

- Precondition: `IsConnected == false`
- Postcondition: 内部状態に変化なし。`Task.Run` は起動されず、`DisconnectDevice` は呼ばれない

## Flowchart

```mermaid
flowchart TD
    Start(["DisconnectDeviceAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK{"IsConnected == true?"}
        BUILD_ERR["DeviceOperationResult 生成<br/>Success=false<br/>ErrorCode=DEVICE_NOT_CONNECTED_ERROR (0x0003)<br/>ErrorMessage='Device not connected'"]
    end

    Return(["return {Success=false,<br/>ErrorCode=DEVICE_NOT_CONNECTED_ERROR}"])

    Start --> CHK
    CHK -->|"No"| BUILD_ERR --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **このエラーを受けた呼び出し側はどう対処すべきか？** | `IsConnected` を確認し、未接続ならDisconnect操作は不要。UIボタンの活性制御で通常は防げる |
| **`DEVICE_NOT_CONNECTED_ERROR` は `ConnectUsbDeviceAsync` でも使われるか？** | いいえ。`ConnectUsbDeviceAsync` が使うのは `DEVICE_ALREADY_CONNECTED_ERROR`。両者は逆の状態チェックをしている |

## Annotations

- Precondition: `IsConnected == false`
- Postcondition: 内部状態変化なし
