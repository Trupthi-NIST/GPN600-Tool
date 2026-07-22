# ConnectUsbDeviceAsync Sequence

## Overview

USB connection establishment sequence. Shows the full flow from the moment the user presses the "Connect" button, through physically connecting the device via NidecLib.dll, to sending the vendor initialization command (C0@2). On successful connection, the UI is notified via the `OnConnectionStateChanged` event.

## Trigger

The `Connect_Click` handler at `MainWindow.xaml.cs:628`. Fires when the user presses the "Connect" button, or selects "Connect" from the menu (`MenuConnect_Click` delegates to `Connect_Click`, `MainWindow.xaml.cs:354`).

## Sequence Diagram

```mermaid
sequenceDiagram
    actor User
    participant UI as MainWindow
    participant DM as DeviceManager
    participant NW as NidecLibWrapper
    participant DLL as NidecLib.dll
    participant DEV as GPN600 (Security CPU)

    User->>UI: Press Connect button
    activate UI
    UI->>UI: ConnectButton.IsEnabled = false (MainWindow.xaml.cs:630)
    UI->>DM: ConnectUsbDeviceAsync(pid="1105") (MainWindow.xaml.cs:638)
    activate DM

    DM->>DM: Check IsConnected (DeviceManager.cs:74)
    note over DM: If already connected, immediately returns DEVICE_ALREADY_CONNECTED_ERROR

    DM->>NW: TraceOpen("0", "GPN600-001.log") (DeviceManager.cs:90)
    activate NW
    NW->>DLL: TraceOpen [P/Invoke] (NidecLibWrapper.cs:57)
    DLL-->>NW: uint result
    NW-->>DM: uint traceResult
    deactivate NW
    note over DM: Even if traceResult ≠ NO_ERROR, only a WARN log is emitted and processing continues (DeviceManager.cs:92)

    DM->>NW: ConnectDevice("USB", "1105", 0, serialNumberOut) (DeviceManager.cs:97)
    activate NW
    NW->>DLL: ConnectDevice [P/Invoke] (NidecLibWrapper.cs:34)
    DLL->>DEV: USB enumeration / open endpoint
    DEV-->>DLL: Connection response
    DLL-->>NW: uint errorCode, serialNumberOut populated
    NW-->>DM: uint errorCode
    deactivate NW

    alt errorCode == NO_ERROR (DeviceManager.cs:99)
        DM->>DM: _connectedPortName = serialNumberOut (DeviceManager.cs:101)
        DM->>DM: Set CurrentDeviceInfo (DeviceManager.cs:102-109)
        DM->>DM: IsConnected = true → fires OnConnectionStateChanged (DeviceManager.cs:110)
        DM-->>UI: OnConnectionStateChanged(true) event (DeviceManager.cs:46)
        UI->>UI: UpdateConnectionUi(true) (MainWindow.xaml.cs:106)

        DM->>DM: SendDeviceInitCommand() (DeviceManager.cs:114)
        activate DM
        DM->>NW: ExecuteCommand(["C","0","@","2"], 5000ms) (DeviceManager.cs:797)
        activate NW
        NW->>DLL: ExecuteCommand [P/Invoke] (NidecLibWrapper.cs:74)
        DLL->>DEV: C0@2 (43 30 40 32) vendor initialization
        DEV-->>DLL: Response (P or N)
        DLL-->>NW: errorCode, receiveBuffer, receivedLen
        NW-->>DM: DeviceCommandResult
        deactivate NW
        note over DM: Even on failure, only a WARN is emitted — processing continues (DeviceManager.cs:801)
        deactivate DM

        DM-->>UI: DeviceConnectionResult { Success=true } (DeviceManager.cs:116-123)
    else errorCode ≠ NO_ERROR (DeviceManager.cs:126)
        DM->>NW: GetErrorMessage(errorCode) (DeviceManager.cs:126)
        NW-->>DM: string errorMessage
        DM-->>UI: DeviceConnectionResult { Success=false, ErrorCode, ErrorMessage } (DeviceManager.cs:128-133)
    end

    deactivate DM

    alt result.Success == false (MainWindow.xaml.cs:639)
        UI->>UI: StatusBadgeText = "Failed", SetStatus Error (MainWindow.xaml.cs:641-643)
        UI->>User: Show MessageBox error (MainWindow.xaml.cs:644-647)
        UI->>UI: ConnectButton.IsEnabled = true (MainWindow.xaml.cs:659)
    end

    deactivate UI
```

## Step Details

1. **Connect_Click fires** (`MainWindow.xaml.cs:628`)
   - What: Receives the user action, disables the button, and changes the status to "Connecting".
   - Why: Prevents double-clicking while the operation is in progress.

2. **ConnectUsbDeviceAsync call** (`DeviceManager.cs:72`)
   - What: Dispatches the work to a background thread via `Task.Run` so the UI thread is not blocked.
   - Why: The USB open in NidecLib.dll can be blocking I/O.

3. **TraceOpen** (`DeviceManager.cs:90`)
   - What: Calls `NidecLibWrapper.TraceOpen("0", "GPN600-001.log")` to open the log file.
   - Why: `"0"` is passed instead of the port name because portName has not yet been determined. Failure is non-fatal (WARN only).

4. **ConnectDevice P/Invoke** (`DeviceManager.cs:97`, `NidecLibWrapper.cs:34`)
   - What: Calls `NidecLibWrapper.ConnectDevice("USB", "1105", 0, serialNumberOut)`. The USB PID is `"1105"` (VID `077A`, confirmed on hardware).
   - Why: NidecLib.dll opens the USB endpoint and writes the device-specific serial number into `serialNumberOut`. This becomes the `portName` used by all subsequent commands.

5. **IsConnected set → event fired** (`DeviceManager.cs:110`, `DeviceManager.cs:46`)
   - What: Setting `IsConnected = true` fires `OnConnectionStateChanged(true)`.
   - Why: The UI thread receives the event via `Dispatcher.Invoke` (`MainWindow.xaml.cs:106`) and toggles button enable/disable state.

6. **SendDeviceInitCommand** (`DeviceManager.cs:793`)
   - What: Sends the byte sequence `43 30 40 32` (ASCII "C0@2") as a command.
   - Why: Vendor-specified initialization. Not documented in spec ASL-NP-37625-03. Puts the Security CPU into a state where it can accept key operations. Even on failure, only a WARN is emitted and the connection is still treated as successful (`DeviceManager.cs:801`).

7. **ExecuteCommand internal flow** (`DeviceManager.cs:1174`, `NidecLibWrapper.cs:74`)
   - What: Calls `NidecLibWrapper.ExecuteCommand(portName, sendData, sendLen, receiveBuffer, bufLen, out receivedLen, timeoutMs)` via P/Invoke.
   - Why: All device commands go through this single entry point. The receive buffer size is `MAX_DATA_ARRAY_SIZE = 8192` bytes.

## Error Branches

| Branch Point | Condition | Result |
|--------|------|------|
| `IsConnected` check (`DeviceManager.cs:74`) | Already connected | Immediately returns `DEVICE_ALREADY_CONNECTED_ERROR (0x0004)` |
| `TraceOpen` failure (`DeviceManager.cs:91`) | Return value ≠ `NO_ERROR` | Only a WARN log is emitted; connection processing continues |
| `ConnectDevice` failure (`DeviceManager.cs:126`) | `errorCode ≠ NO_ERROR` (e.g. no USB device → `CANNOT_OPEN_PORT_ERROR 0x0002`) | Returns `DeviceConnectionResult { Success=false }`. The UI displays it in a MessageBox |
| C0@2 send failure (`DeviceManager.cs:801`) | `ExecuteCommand` returns an error | WARN log only. The connection is still treated as successful and `DeviceConnectionResult { Success=true }` is returned |
| Exception (`DeviceManager.cs:135`) | `DllNotFoundException`, etc. | Wrapped and returned as `ACCESS_VIOLATION_ERROR (0x000D)` |

## Related

- API spec: [../api/connect-usb-device.md](../api/connect-usb-device.md)
- Flowchart: [../flowcharts/connect-usb-device/overview.md](../flowcharts/connect-usb-device/overview.md)
