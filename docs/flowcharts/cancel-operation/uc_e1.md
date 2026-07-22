# cancel-operation -- UC-E1: 未接続で呼び出された

## What This UC Does

**`CancelOperation` 呼び出し時点で `IsConnected == false` だったため、即座にエラーを返す。**

- Precondition: `IsConnected == false`
- Postcondition: 内部状態に変化なし。`CancelCommand` は呼ばれない

## Flowchart

```mermaid
flowchart TD
    Start(["CancelOperation()"])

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
| **このエラーを防ぐには？** | UIの「Cancel」ボタンを `IsConnected == true` の時のみ活性化させることで、通常は発生しない |
| **`DEVICE_NOT_CONNECTED_ERROR` は接続系メソッドと同じコードか？** | はい。`DisconnectDeviceAsync` と同じ `0x0003` を使用している。コード体系はNidecLibに由来する (`NidecLibWrapper.cs:21`) |

## Annotations

- Precondition: `IsConnected == false`
- Postcondition: 内部状態変化なし
