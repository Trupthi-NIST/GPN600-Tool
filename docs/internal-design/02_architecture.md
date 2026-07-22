# Architecture

## Component Diagram

```mermaid
graph TD
    subgraph VIEW ["Layer 1 -- View (WPF)"]
        MW["MainWindow"]
        AW["AlertWindow"]
    end

    subgraph SVC ["Layer 2 -- Service"]
        PS["PinService"]
    end

    subgraph DEV ["Layer 3 -- Device Orchestration"]
        DM["DeviceManager"]
    end

    subgraph ADAPT ["Layer 4 -- Crypto + Transport"]
        AES["Aes128Crypto"]
        TR31["Tr31Aes128Crypto"]
        NLW["NidecLibWrapper (P/Invoke)"]
    end

    NLIB["NidecLib.dll (native)"]

    MW --> PS
    MW --> DM
    PS --> DM
    DM --> AES
    DM --> TR31
    DM --> NLW
    TR31 --> AES
    TR31 --> NLW
    NLW --> NLIB
    DM -. events .-> MW
    DM -. OnMagReadEnabled .-> AW
```

The dashed lines represent event-based notifications to the upper layer (`DeviceManager`'s `OnLogMessage`/`OnConnectionStateChanged`/`OnMagReadEnabled`/`OnMagSwipePollingEnded`). Synchronous calls always flow top-to-bottom only.

## Module Responsibilities

### View (`Views/MainWindow.xaml.cs`, `Views/AlertWindow.xaml.cs`)

Role: Receives button events, invokes the async methods on `DeviceManager`/`PinService`, and reflects the results in the status display, dialogs, and the log grid. Controls button enabled/disabled state during each operation.

Primary types:
- `MainWindow` (`Views/MainWindow.xaml.cs:15`) -- UI event handlers for all commands. `UpdateConnectionUi` (`:108`) batches button control based on connection state. `TryReadCapkFromUi` (`:296`) validates CAPK input.
- `AlertWindow` (`Views/AlertWindow.xaml.cs:14`) -- A modal prompting "Enter PIN" / "Swipe card". Has two modes: auto-close (Capture PIN) and host-controlled close (Capture PAN).

Collaborates with: `DeviceManager`, `PinService`.

### PinService (`Services/PinService.cs`)

Role: Orchestrates the EMV Level-2 transaction for offline PIN verification. Builds commands and parses TLV responses; delegates actual transmission to `DeviceManager.ExecuteCommand`.

Primary types:
- `PinService` (`Services/PinService.cs:16`) -- `ExecuteOfflinePinTestAsync` (`:34`), `ExecuteSetEmvConfigAsync` (`:87`). Internally holds `ExecuteEMVLevel2Commands` (`:127`), `ExecuteOfflinePinFlow` (`:286`), the TLV parser group, and the command builder group.

Collaborates with: `DeviceManager` (command transmission, tracing, logging), `CapkConfig`/`PinTestResult`/`ApplicationInfo` (data).

### DeviceManager (`Models/Device/DeviceManager.cs`)

Role: The core class that orchestrates connect/disconnect, Km injection, device authentication (CGQ→CGR→CG7→CG8), and the PIN block encryption flow. Holds key state and sends all commands through `ExecuteCommand`. Notifies the UI of state changes via events.

Primary types:
- `DeviceManager` (`Models/Device/DeviceManager.cs:14`) -- Connection group (`ConnectUsbDeviceAsync:72`, `DisconnectDeviceAsync:148`, `CheckConnectionStatus:215`, `CancelOperation:1139`), key group (`InjectMasterKeyAsync:264`, `ExecuteAuthenticationSequenceAsync:813`, `LoadPinKeysAsync:348`), PIN group (`CapturePinEntryAsync:432`, `ReadPinKeystrokeAsync:464`, `CapturePanAsync:510`, `EncryptPinBlockAsync:541`, `DecryptPinBlock:594`), low-level (`ExecuteCommand:1174`).
- Held state: `_currentKe`/`_currentKwa` (`:29-30`), `_currentKwp` (`:35`), `_lastEncryptedPinBlock` (`:36`).

Collaborates with: `Aes128Crypto`, `Tr31Aes128Crypto`, `NidecLibWrapper`.

### Crypto (`Models/Cryptography/Aes128Crypto.cs`, `Tr31Aes128Crypto.cs`)

Role: Protocol-pure cryptographic processing.

Primary types:
- `Aes128Crypto` (`Models/Cryptography/Aes128Crypto.cs:6`) -- AES-128 ECB (no padding) encryption/decryption, `GenerateRandomKey`, `SecureClear`, hex conversion.
- `Tr31Aes128Crypto` (`Models/Cryptography/Tr31Aes128Crypto.cs:12`) -- TR-31 AES-128 key block generation. `EncryptKeKeyAes128` (K1/D header), `EncryptKwaKeyAes128`/`EncryptKwpKeyAes128` (D0/B header), with internal CMAC-AES-128 (`:99`).

Collaborates with: `NidecLibWrapper` (trace writing only).

### Transport (`Models/Communication/NidecLibWrapper.cs`)

Role: P/Invoke declarations for `NidecLib.dll`, plus response-interpretation helpers (negative-response detection, error message conversion, hex conversion).

Primary types:
- `NidecLibWrapper` (`Models/Communication/NidecLibWrapper.cs:11`) -- A static class. `DllImport`s for `ConnectDevice`/`DisconnectDevice`/`CheckConnection`/`GetDllRevision`/`TraceOpen`/`TraceClose`/`TraceWrite`/`ExecuteCommand`/`CancelCommand`, plus `GetErrorMessage`/`IsNegativeResponse`/`GetNegativeResponseMessage`.

Collaborates with: `NidecLib.dll` (native).

### Data / Logging (`Models/Data/`, `Models/Logging/`)

- `CapkConfig` (`Models/Data/CapkConfig.cs:9`) -- CAPK parameters. `GetDefaultConfig` provides test defaults.
- `PinTestResult` / `TransactionInfo` (`Models/Data/PinTestResult.cs:9`,`:32`) -- PIN test results and CnQ parse results.
- `ApplicationInfo` (`Models/Data/ApplicationInfo.cs:8`) -- EMV application info obtained via CnA.
- `LogEntry` (`Models/Logging/LogEntry.cs:3`), `LogLevel` (`Models/Logging/LogLevel.cs:3`) -- DTO and enum for on-screen logging.

## Layering

```
Layer 1 (View)               : MainWindow, AlertWindow
Layer 2 (Service)            : PinService
Layer 3 (Device Orchestration): DeviceManager
Layer 4 (Crypto + Transport) : Aes128Crypto, Tr31Aes128Crypto, NidecLibWrapper
Layer 5 (Native)             : NidecLib.dll
```

Synchronous calls flow top-to-bottom only. Bottom-to-top communication is limited to notifications via `DeviceManager`'s events (`Action<...>`). `PinService` consolidates actual command transmission into `DeviceManager.ExecuteCommand` (Layer 3) and never calls P/Invoke directly itself. `Tr31Aes128Crypto` uses `Aes128Crypto` (same Layer 4) internally, and references `NidecLibWrapper` only for trace writing.
