# PinService

## Responsibility

Offline PIN verification using EMV Level-2 commands on the GPN600-001 ICCR. Orchestrates
the full EMV card transaction sequence required to perform an offline PIN verify against an
inserted ICC card.

There is no online PIN, no DUKPT decryption, and no KSN/IPEK handling in this class.

## Public Interface

```csharp
public class PinService
{
    public PinService(DeviceManager deviceManager);

    // Set / get CAPK config used in CnC command
    void SetCapkConfig(CapkConfig capk);
    CapkConfig GetCapkConfig();

    // Run the full offline PIN test (EMV Level-2 + PIN entry + CnF verify)
    Task<PinTestResult> ExecuteOfflinePinTestAsync();

    // Send only CnC (Set EMV Config) — useful as a standalone setup step
    Task<bool> ExecuteSetEmvConfigAsync(CapkConfig capk = null);
}
```

## Offline PIN Test Flow

```
┌───────────────────────────────────────────────────────────────────┐
│ Phase 1: EMV Level-2 Setup (ExecuteEMVLevel2Commands)             │
├───────────────────────────────────────────────────────────────────┤
│ Cn0:  Memory initialization (43 6E 30)                            │
│ Cn6:  Set device date/time (43 6E 36 + YY MM DD HH mm SS)        │
│ CnZ:  Terminal config TLV                                         │
│       Terminal caps byte 2 = 0x98 (Offline PIN)                  │
│ CnA:  Start payment — discover AIDs on ICC card                   │
│       5 supported: Mastercard, Visa, JCB, UnionPay, Discover      │
│       Retried up to 5 times if no applications found              │
│ CnB:  Read record for selected application                        │
│ CnC:  Set EMV config + CAPK (TLV-encoded, from CapkConfig)       │
│ CnQ:  Transaction info                                            │
│       → PinRequired: 0x01=Offline, 0x03=Online, 0x00=None        │
└───────────────────────────────────────────────────────────────────┘
                               │  (PinRequired == 0x01)
                               ▼
┌───────────────────────────────────────────────────────────────────┐
│ Phase 2: PIN Entry (ExecuteOfflinePinFlow)                        │
├───────────────────────────────────────────────────────────────────┤
│ Cp0:  Open PINPAD offline mode                                    │
│       (43 70 30 00 04) — mode 0x00, 4-digit PIN                   │
│ Cp1:  Poll keystrokes until Enter (0x18) or Cancel (0x19) │
│       Max 600 poll attempts × 100ms = ~60s window                │
└───────────────────────────────────────────────────────────────────┘
                               │
                               ▼
┌───────────────────────────────────────────────────────────────────┐
│ Phase 3: Verification                                             │
├───────────────────────────────────────────────────────────────────┤
│ CnF:  Offline PIN verify (43 6E 46)                               │
│       P → Success                                                 │
│       N → Failure; response[5] = remaining retry count            │
└───────────────────────────────────────────────────────────────────┘
```

## EMV Command Details

### CnA — Start Payment

Command: `43 6E 41` + Number of AIDs (1 byte) + AID entries.

Each AID entry: Priority (1) + Additional Condition (1) + AID Length (1) + AID value.
There is no leading "Application Selection Method" byte — including it causes error C5
(invalid length) on GPN600 (PinService.cs:196).

Supported AIDs (PinService.cs:199–205):

| Priority | Scheme | AID |
|----------|--------|-----|
| 1 | Mastercard | A0000000031010 |
| 2 | Visa | A0000000041010 |
| 3 | JCB | A0000000251010 (6 bytes) |
| 4 | UnionPay | A0000000651010 |
| 5 | Discover | A0000001523010 |

### CnB — Read Record

Command: `43 6E 42` + AppVersion(2) + AIDTag(2) + AIDLength(1) + AID + AdditionalCondition(1)
+ NumberOfTagsForNotification(1).

The final "Number of tags" byte is required on GPN600; omitting it causes error CA
(invalid command data length) (PinService.cs:525).

### CnC — Set EMV Config

TLV-encoded command containing transaction amounts, floor limit, DDOL, TAC values, and the
CAPK (FFA1=RID, FFA2=Index, FFA3=Modulus, FFA4=Exponent, FFA5=Hash). Built from `CapkConfig`
by `BuildCnCCommand` (PinService.cs:586).

### CnQ — Transaction Info

Command: `43 6E 51` (3 bytes, no payload).
Response (at offset 5): TVR(5) + TSI(2) + PinTriesRemaining(1) + PinRequired(1).

### Key Code Values (Cp1 response[5])

Per ASL-NP-37625-01 §8.18.2 (08-18-pin-operation-command.md). 0x17 is NOT a defined key code (D4 — removed; was an MPT200 carry-over).

| Code | Meaning |
|------|---------|
| 0x16 | Backspace |
| 0x18 | Enter key |
| 0x19 | Cancel key |
| 0x20 | Digit key (0–9) pressed |
| 0x23 | "#" key |
| 0x2A | "*" key |
| 0x0A | No key (1-second internal timeout; continue polling) |

`ExecutePinPolling` also treats a NEGATIVE Cp1 response that is not C4 and not device-disconnect as a
transient "no keystroke buffered yet" (GPN600 returns Np102 = error 02 between keystrokes) and keeps
polling — only C4 (device 1-min timeout), disconnect, Cancel (0x19), Enter (0x18), or the 600-attempt
cap end the loop. Matches the §8.1 `DeviceManager.WaitForPinEntryAsync` behavior.

## Data Models

### PinTestResult

```csharp
public class PinTestResult
{
    bool Success { get; set; }
    string Message { get; set; }
    List<ApplicationInfo> Applications { get; }
    ApplicationInfo SelectedApplication { get; set; }
    TransactionInfo Transaction { get; set; }
}
```

### ApplicationInfo

```csharp
public class ApplicationInfo
{
    ushort AIDTag { get; set; }          // 0x0084 or 0x004F
    byte[] AID { get; set; }
    string AIDHex { get; }               // hex representation
    string Label { get; set; }
    byte PriorityIndicator { get; set; }
}
```

### CapkConfig

```csharp
public class CapkConfig
{
    byte[] Rid { get; set; }             // 5 bytes — Registered Application Provider ID
    byte Index { get; set; }             // CAPK index
    byte[] Modulus { get; set; }         // RSA public key modulus (1–248 bytes)
    byte[] Exponent { get; set; }        // RSA public key exponent (1–3 bytes)
    byte[] Hash { get; set; }            // SHA-1 hash of CAPK (20 bytes)

    static CapkConfig GetDefaultConfig();  // Mastercard test CAPK (RID A000000004, index 0x99)
}
```

### TransactionInfo

```csharp
public class TransactionInfo
{
    byte[] TVR { get; set; }             // Terminal Verification Results (5 bytes)
    byte[] TSI { get; set; }             // Transaction Status Information (2 bytes)
    byte PinTriesRemaining { get; set; }
    byte PinRequired { get; set; }       // 0x00=None, 0x01=Offline, 0x03=Online
    string TVRHex { get; }
    string TSIHex { get; }
    string PinRequiredStatus { get; }
}
```

## Dependencies

- `DeviceManager` — command execution and trace logging

## File Location

`Services/PinService.cs`
