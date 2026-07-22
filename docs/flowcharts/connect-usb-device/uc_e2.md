# connect-usb-device -- UC-E2: ConnectDevice がエラーを返した

## What This UC Does

**`NidecLibWrapper.ConnectDevice` が非ゼロのエラーコードを返し、接続が確立されない。**

- Precondition: `IsConnected == false`, `NidecLib.dll` が存在する, USBデバイスが見つからないか接続拒否される
- Postcondition: `IsConnected` は変化なし（`false` のまま）, 内部状態は変更されない

## Flowchart

```mermaid
flowchart TD
    Start(["ConnectUsbDeviceAsync(pid, serialNumber)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK["IsConnected == false → 通過"]
        TRACE[/"TraceOpen → 成功またはWARN (続行)"/]
        CONN[/"ConnectDevice('USB', pid, serialNumber, out portName) → errorCode != NO_ERROR"/]
        GET_MSG["GetErrorMessage(errorCode) でメッセージ取得"]
        ERR_LOG["ERROR: 接続失敗ログ (errorCode付き)"]
    end

    Return(["return {Success=false,<br/>ErrorCode=errorCode,<br/>ErrorMessage=errorMessage}"])

    Start --> CHK --> TRACE --> CONN --> GET_MSG --> ERR_LOG --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **よく発生するエラーコードは？** | `CANNOT_OPEN_PORT_ERROR (0x0002)` — 指定PIDのUSBデバイスが見つからない場合。`CANNOT_OPEN_DRIVER_ERROR (0x0015)` — ドライバ未インストール時 |
| **TraceOpen 失敗時も ConnectDevice は呼ばれるか？** | はい。TraceOpen のエラーはWARNのみで、続行する (`DeviceManager.cs:91-94`) |
| **このパスで IsConnected は変化するか？** | 変化しない。`IsConnected = true` は `DeviceManager.cs:110` で `ConnectDevice` 成功後にのみ設定される |

## Annotations

- Precondition: `IsConnected == false`, `NidecLib.dll` が存在するがUSBデバイスが未接続または拒否
- Postcondition: 内部状態変化なし (`IsConnected == false`)
