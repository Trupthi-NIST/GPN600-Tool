# NidecLibWrapper

## Responsibility

P/Invoke wrapper for `NidecLib.dll` — the vendor USB communication library for the GPN600-001
ICCR. Provides the complete set of extern declarations, error code constants, and response-parsing
helpers used by `DeviceManager`.

## Public Interface

```csharp
public static class NidecLibWrapper
{
    // Buffer size constants (NidecLibWrapper.cs:15-16)
    public const int MAX_PORT_NAME_SIZE = 256;
    public const int MAX_DATA_ARRAY_SIZE = 8192;

    // Error code constants
    public const uint NO_ERROR                      = 0x0000;
    public const uint CANNOT_CREATE_OBJECT_ERROR    = 0x0001;
    public const uint CANNOT_OPEN_PORT_ERROR        = 0x0002;
    public const uint DEVICE_NOT_CONNECTED_ERROR    = 0x0003;
    public const uint DEVICE_ALREADY_CONNECTED_ERROR= 0x0004;
    public const uint REPLY_TIMEOUT                 = 0x0009;
    public const uint TRACE_FILE_OPEN_ERROR         = 0x000C;
    public const uint ACCESS_VIOLATION_ERROR        = 0x000D;
    public const uint INVALID_DEVICE_TYPE_ERROR     = 0x000E;
    public const uint INVALID_PARAMETER_ERROR       = 0x0012;
    public const uint CANNOT_OPEN_DRIVER_ERROR      = 0x0015;
    public const uint INVALID_DATA_ERROR            = 0x0017;
    public const uint UNKNOWN_ERROR                 = 0x0018;
    public const uint NEGATIVE_RESPONSE_ERROR       = 0x0100;

    // --- P/Invoke: Connection ---
    static uint ConnectDevice(
        string deviceType,           // "USB"
        string portNameIn,           // PID string, e.g. "1105"
        uint connectionParam,        // serial number filter (0 = any)
        StringBuilder portNameOut);  // receives the connected port/serial string

    static uint DisconnectDevice(string portName);

    static bool CheckConnection(string portName);

    static string GetDllRevision();

    // --- P/Invoke: Trace logging ---
    static uint TraceOpen(string portName, string filePath);
    static uint TraceClose(string portName);
    static uint TraceWrite(string portName, string message);

    // --- P/Invoke: Command execution ---
    static uint ExecuteCommand(
        string portName,
        byte[] sendData,
        uint sendDataLen,
        byte[] receiveBuffer,
        uint receiveBufferLen,
        out uint receivedLen,
        uint timeoutMs);

    static uint CancelCommand(string portName);

    // --- Helpers ---
    static string GetErrorMessage(uint errorCode);
    static bool IsNegativeResponse(byte[] responseData);
    static string GetNegativeResponseMessage(byte[] responseData);
    static string BytesToHexString(byte[] bytes, bool withSpaces = true);
    static byte[] HexStringToBytes(string hexString);
    static bool IsDllAvailable();
}
```

## P/Invoke Declarations

All imports use `CallingConvention.StdCall` and `CharSet.Ansi`. The receive buffer for
`ExecuteCommand` is allocated as `byte[MAX_DATA_ARRAY_SIZE]` (8192 bytes) by `DeviceManager`
(DeviceManager.cs:1183).

```csharp
[DllImport("NidecLib.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
public static extern uint ConnectDevice(
    [MarshalAs(UnmanagedType.LPStr)] string deviceType,
    [MarshalAs(UnmanagedType.LPStr)] string portNameIn,
    uint connectionParam,
    [MarshalAs(UnmanagedType.LPStr)] StringBuilder portNameOut);

[DllImport("NidecLib.dll", CallingConvention = CallingConvention.StdCall)]
public static extern uint ExecuteCommand(
    [MarshalAs(UnmanagedType.LPStr)] string portName,
    [MarshalAs(UnmanagedType.LPArray)] byte[] sendData,
    uint sendDataLen,
    [MarshalAs(UnmanagedType.LPArray)] byte[] receiveBuffer,
    uint receiveBufferLen,
    out uint receivedLen,
    uint timeoutMs);
```

## Connection Parameters

| Parameter | Value | Description |
|-----------|-------|-------------|
| deviceType | `"USB"` | Transport type |
| portNameIn | `"1105"` | USB PID for GPN600-001 |
| connectionParam | `0` | Serial number (0 = connect to first found) |

The string returned in `portNameOut` after a successful `ConnectDevice` is the port/serial
identifier. This string must be passed as `portName` to every subsequent call
(NidecLibWrapper.cs:34–39, DeviceManager.cs:97–101).

## Response Parsing

Per spec ASL-NP-37625-03 §5, every response begins with 'P' (0x50, positive) or 'N' (0x4E,
negative). Negative response layout: `N cm pm e1 e0` (5 bytes), where e1 e0 is a 2-character
ASCII error code (NidecLibWrapper.cs:113–133).

Known negative response codes:

| Code | Meaning |
|------|---------|
| "01" | Undefined command |
| "02" | Command execution impossible (prerequisite key missing) |
| "03" | Not implemented hardware |
| "04" | Command data error (key integrity / weak key) |
| "74" | Security error — device in terminal state, restart required |

## Trace Logging

`TraceOpen` / `TraceClose` / `TraceWrite` wrap NidecLib's built-in trace facility. The trace log
captures every raw send/receive byte sequence. `DeviceManager` opens the trace file as
`"GPN600-001.log"` immediately before `ConnectDevice` and closes it after `DisconnectDevice`
(DeviceManager.cs:90–92, 172–175).

## CancelCommand

Aborts whatever command is currently executing on the device — useful for unblocking a pending
Cp0 (PINPAD open), C22 (mag-swipe poll), or any long timeout. It is safe to call when no command
is in progress (NidecLibWrapper.cs:87–89).

## Required Files

```
Lib/
├── NidecLib.dll           # Must be next to the .exe (copied by PostBuild)
└── NIDECLIB_CONFIG.INI    # Required by NidecLib at startup
```

`IsDllAvailable()` tests DLL presence by calling `GetDllRevision()` and catching
`DllNotFoundException` (NidecLibWrapper.cs:157–166).

## File Location

`Models/Communication/NidecLibWrapper.cs`
