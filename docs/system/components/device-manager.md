# DeviceManager

## Responsibility

USB connection orchestration and security command execution for the GPN600-001 ICCR. Implements
the connect/disconnect lifecycle, all key injection flows (Master Key, Device Auth, PIN keys), the
PIN Block Encryption sequence (§8.1), and provides the raw command gateway used by services.

## Public Interface

```csharp
public class DeviceManager
{
    // USB PID for GPN600-001 (DeviceManager.cs:16)
    public const string Gpn600UsbPid = "1105";

    // Connection state
    bool IsConnected { get; }
    string ConnectedPortName { get; }
    DeviceInfo CurrentDeviceInfo { get; }

    // Events
    event Action<bool> OnConnectionStateChanged;
    event Action<string, string> OnLogMessage;     // (level, message)
    event Action OnMagReadEnabled;                 // Fires when C90 returns positive
    event Action<bool> OnMagSwipePollingEnded;     // true = swipe captured

    // --- Connection ---
    Task<DeviceConnectionResult> ConnectUsbDeviceAsync(
        string pid = Gpn600UsbPid, uint serialNumber = 0);
    Task<DeviceOperationResult> DisconnectDeviceAsync();
    bool CheckConnectionStatus();
    string GetDllVersion();

    // --- Cancel ---
    DeviceOperationResult CancelOperation();

    // --- Master Key Injection (spec §6.2) ---
    Task<DeviceCommandResult> InjectMasterKeyAsync(string ktHex, string kmHex);

    // --- Device Authentication (spec §6.4, §6.5, §7.1, §7.2) ---
    Task<DeviceCommandResult> ExecuteAuthenticationSequenceAsync(
        string masterKeyHex, string keHex = null, string kwaHex = null);

    // --- PIN Block Encryption (spec §8.1) ---
    Task<DeviceCommandResult> LoadPinKeysAsync(
        string masterKeyHex, string keHex = null, string kwpHex = null);
    Task<DeviceCommandResult> CapturePinEntryAsync();
    Task<DeviceCommandResult> ReadPinKeystrokeAsync();
    Task<DeviceCommandResult> WaitForPinEntryAsync(CancellationToken token);
    Task<DeviceCommandResult> CapturePanAsync();
    Task<DeviceCommandResult> EncryptPinBlockAsync();
    DeviceCommandResult DecryptPinBlock(string panString);

    // --- Raw command gateway (used by PinService) ---
    DeviceCommandResult ExecuteCommand(
        byte[] commandData, uint timeoutMs = 5000);

    // --- Trace / Log (for service layer use) ---
    void TraceWrite(string message);
    void Log(LogLevel level, string message);
}
```

## Connection Flow

TraceOpen is called before ConnectDevice so that trace logging is available from the first byte.
After a successful connect the vendor init command C0@2 is sent automatically (DeviceManager.cs:114).

```
ConnectUsbDeviceAsync
  │
  ├─ TraceOpen("0", "GPN600-001.log")
  ├─ ConnectDevice("USB", pid, serialNumber, portNameOut)
  │    └─ returns serialNumber string used as portName for all subsequent calls
  ├─ IsConnected = true, CurrentDeviceInfo populated
  └─ SendDeviceInitCommand()   ← C0@2 (43 30 40 32), non-fatal if negative
```

Disconnection clears all stored key material before calling DisconnectDevice (DeviceManager.cs:178).

## Key Lifecycle in Memory

| Field | Populated by | Cleared by |
|-------|-------------|------------|
| `_currentKe` | `ExecuteAuthenticationSequenceAsync` (Step 1) | `DisconnectDeviceAsync` |
| `_currentKwa` | `ExecuteAuthenticationSequenceAsync` (Step 2) | `DisconnectDeviceAsync` |
| `_currentKwp` | `LoadPinKeysAsync` (Step 2) | `DisconnectDeviceAsync` or next `LoadPinKeysAsync` |
| `_lastEncryptedPinBlock` | `EncryptPinBlockAsync` | `LoadPinKeysAsync` or `DisconnectDeviceAsync` |

All fields are zeroed with `Aes128Crypto.SecureClear` before being set to null (DeviceManager.cs:1268–1293).

## Master Key Injection (InjectMasterKeyAsync)

Wraps Km under Kt using `Tr31Aes128Crypto.EncryptKeKeyAes128` (header `D0144K1AD00N0000`) and
sends CGʹ (`C G 0x60` + 144-byte TR-31 block). Per spec §6.2 this command is one-shot per device
lifecycle; subsequent calls return positive without altering Km (DeviceManager.cs:262).

## Device Authentication (ExecuteAuthenticationSequenceAsync)

Four-step mutual authentication per spec §6.4, §6.5, §7.1, §7.2 (DeviceManager.cs:813):

1. **CGQ** (`C G 0x51`): Wrap Ke under Km (K1/D header) → inject into device
2. **CGR** (`C G 0x52`): Wrap Kwa under Ke (D0/B header) → inject into device
3. **CG7** (`C G 0x37`): Device returns AES-ECB(Kwa, RndDt_A); host decrypts to get RndDt_A
4. **CG8** (`C G 0x38`): Host generates RndDt_B, sends AES-ECB(Kwa, interleave(B,A));
   device verifies and returns AES-ECB(Kwa, RndDt_B); host verifies byte-by-byte

Warning: Three consecutive CG8 negative responses will erase Km and permanently brick the device
(DeviceManager.cs:1057). Do not auto-retry CG8.

## PIN Block Encryption (§8.1)

Four calls in sequence; each must succeed before the next:

1. **LoadPinKeysAsync**: CGS (`C G 0x53`) loads Ke for PIN; CGT (`C G 0x54`) loads Kwp.
   Kwp is retained in `_currentKwp` for the subsequent `DecryptPinBlock` call.
2. **CapturePinEntryAsync** then **WaitForPinEntryAsync**: Cp0 (`C p 0x30 0x00 0x04`) opens the
   PINPAD; the cardholder types the PIN + Enter. WaitForPinEntryAsync then polls Cp1 (`43 70 31`,
   Get Key Code §8.18.2) until Enter (0x18). Confirmed sequence: Cp0 → 4 digits + Enter → Cp1 returns
   0x20 ×4 then 0x18 → CpB. A negative Cp1 (Np102 = error 02 "no keystroke buffered yet") is TRANSIENT
   — keep polling; only C4 (device 1-min timeout), disconnect or operator-cancel end the wait.
3. **CapturePanAsync**: C90 enables mag reader; then **CW0 99** (`43 57 30 39 39`, §8.11 Timer Set)
   extends the read-data hold from the default 5s to 99s — required because PIN entry takes >5s and
   the PAN would otherwise expire before CpB (CpB then returns error 02). C22 is polled every 500ms
   up to 20 times until a positive swipe response is received.
4. **EncryptPinBlockAsync**: CpB (`C 0x70 0x42`) returns a 16-byte AES-ECB(Kwp, ISO 9564 format 4
   PIN block) at response bytes [5..20], sent only after Cp1 reports Enter.

Host-side decryption (`DecryptPinBlock`) reverses the device's ISO 9564 format 4 encipherment
using the stored Kwp without any device round-trip (DeviceManager.cs:594).

## Response Format

All device responses begin with 'P' (0x50) for positive or 'N' (0x4E) for negative.
Negative response layout: N cm pm e1 e0 (5 bytes); e1 e0 is ASCII error code (DeviceManager.cs:1201).
Payload data starts at byte index 5.

## Error Codes (NidecLibWrapper constants)

| Code | Constant | Meaning |
|------|----------|---------|
| 0x0000 | NO_ERROR | Success |
| 0x0002 | CANNOT_OPEN_PORT_ERROR | Port open failed |
| 0x0003 | DEVICE_NOT_CONNECTED_ERROR | Not connected |
| 0x0004 | DEVICE_ALREADY_CONNECTED_ERROR | Already connected |
| 0x0009 | REPLY_TIMEOUT | Command timeout |
| 0x0100 | NEGATIVE_RESPONSE_ERROR | Device returned 'N' response |

## Dependencies

- `NidecLibWrapper` — P/Invoke surface for NidecLib.dll
- `Tr31Aes128Crypto` — TR-31 key block construction
- `Aes128Crypto` — AES-128 ECB operations and key utilities

## File Location

`Models/Device/DeviceManager.cs`
