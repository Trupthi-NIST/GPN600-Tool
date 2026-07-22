# disconnect-device -- UC-1: 正常切断

## What This UC Does

**接続中のデバイスを正常に切断し、鍵データをクリアして内部状態をリセットする。**

- Precondition: `IsConnected == true`
- Postcondition: `IsConnected == false`, `_connectedPortName == string.Empty`, `_currentKe / _currentKwa / _currentKwp / _lastEncryptedPinBlock` がゼロクリアされる, `OnConnectionStateChanged(false)` が発火済み

## Flowchart

```mermaid
flowchart TD
    Start(["DisconnectDeviceAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK["IsConnected == true → 通過"]
        LOG1["INFO: 切断開始ログ"]
        DISC[/"DisconnectDevice(_connectedPortName) → NO_ERROR"/]
        SAVE_SERIAL["disconnectedSerial = _connectedPortName を保存"]
        TRACE[/"TraceClose(_connectedPortName) → NO_ERROR (またはWARN)"/]
        CLEAR["ClearStoredKeys()<br/>Ke / Kwa / Kwp / EncPinBlock をゼロクリア"]
        RESET["_connectedPortName = string.Empty<br/>CurrentDeviceInfo = new DeviceInfo()<br/>IsConnected = false<br/>→ OnConnectionStateChanged(false) 発火"]
        LOG2["INFO: 切断完了ログ (Serial付き)"]
    end

    Return(["return {Success=true, ErrorCode=NO_ERROR}"])

    Start --> CHK --> LOG1 --> DISC --> SAVE_SERIAL --> TRACE --> CLEAR --> RESET --> LOG2 --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **なぜ TraceClose の前にシリアル番号を保存するのか？** | `_connectedPortName` は `RESET` ステップで空文字にクリアされるため、ログ出力に使うシリアル番号をあらかじめローカル変数に退避している (`DeviceManager.cs:170`) |
| **TraceClose 失敗時でも鍵クリアは行われるか？** | はい。WARNログを出力した後に `ClearStoredKeys` へ進む。切断済みならトレースは残っても問題ない (`DeviceManager.cs:172-176`) |
| **`IsConnected = false` の時点で何が起きるか？** | `IsConnected` セッターが `OnConnectionStateChanged?.Invoke(false)` を発火させ、UIのConnect/Disconnectボタン状態が更新される (`DeviceManager.cs:46-48`) |

## Annotations

- Precondition: `IsConnected == true`
- Postcondition: `IsConnected == false`, 鍵データゼロクリア済み, `OnConnectionStateChanged(false)` 発火済み
