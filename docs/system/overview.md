# System Overview

## What This System Does

GPN600-001 Test Tool is a Windows desktop application for validating the security command interface of the **NIDEC GPN600-001 ICCR** (IC Card Reader). It connects to the device's Security CPU over USB and exercises security-command sequences defined in spec ASL-NP-37625-03.

## Capabilities

| Feature | Description | Status |
|---------|-------------|--------|
| USB Connect / Disconnect | Connect to GPN600-001 via NidecLib.dll (PID: 1105) | Verified on hardware |
| Vendor init C0@2 | Sent automatically after connect to ready the Security CPU | Verified on hardware |
| Master Key Injection | Injects Km via CGʹ (TR-31 AES-128 block wrapped under Kt) | Verified on hardware |
| Device Authentication | 4-step mutual auth: CGQ → CGR → CG7 → CG8 | Verified on hardware |
| PIN Block Encryption | 4-step flow: CGS → CGT → Cp0/C90/C22 → CpB; host decrypts with ISO 9564 format 4 | Implemented, awaiting hardware test |
| Offline PIN Verify | EMV Level-2 flow: Cn0 → Cn6 → CnZ → CnA → CnB → CnC → CnQ → Cp0 → Cp1 → CnF | Implemented, awaiting hardware test |
| EMV TAG Encryption (§8.2) | Requires Kwi loading (Section 6) | Pending |
| Mag-stripe Encrypted Read (§8.3) | Requires Kwm loading (Section 6) | Pending |
| DUKPT / Online PIN | Not in current scope | Future |

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                         Views Layer                              │
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │               MainWindow.xaml/cs                          │  │
│  │  - Connection Control (Connect/Disconnect)                │  │
│  │  - Master Key Injection UI (Tab 1)                        │  │
│  │  - Device Authentication UI (Tab 1)                       │  │
│  │  - PIN Block Encryption/Decryption UI (Tab 1)             │  │
│  │  - Offline PIN Test UI (Tab 2)                            │  │
│  │  - Log Monitor                                            │  │
│  └──────────────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │               AlertWindow.xaml/cs                         │  │
│  │  - Modal alerts for destructive operations               │  │
│  └──────────────────────────────────────────────────────────┘  │
└──────────────────────────────┬──────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│                       Services Layer                             │
│                                                                  │
│  ┌────────────────────────────────────────────────────────┐    │
│  │ PinService                                              │    │
│  │ - Offline PIN test (Cn0→Cn6→CnZ→CnA→CnB→CnC→CnQ→      │    │
│  │                     Cp0→Cp1→CnF)                        │    │
│  │ - Set EMV Config standalone (CnC)                       │    │
│  │ - CAPK config management                                │    │
│  └────────────────────────┬───────────────────────────────┘    │
│                            │                                     │
└────────────────────────────┼─────────────────────────────────────┘
                             │
┌────────────────────────────▼─────────────────────────────────────┐
│                        Models Layer                               │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────┐    │
│  │                    Device                                │    │
│  │  ┌──────────────────────────────────────────────────┐   │    │
│  │  │ DeviceManager                                     │   │    │
│  │  │ - Connect/disconnect orchestration (PID 1105)     │   │    │
│  │  │ - InjectMasterKeyAsync (CGʹ)                      │   │    │
│  │  │ - ExecuteAuthenticationSequenceAsync (CGQ→CG8)    │   │    │
│  │  │ - LoadPinKeysAsync / CapturePinEntryAsync         │   │    │
│  │  │ - CapturePanAsync / EncryptPinBlockAsync          │   │    │
│  │  │ - DecryptPinBlock (host-side ISO 9564 fmt 4)      │   │    │
│  │  │ - CancelOperation / ExecuteCommand                │   │    │
│  │  └──────────────────────────────────────────────────┘   │    │
│  └─────────────────────────────────────────────────────────┘    │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────┐    │
│  │                  Cryptography                            │    │
│  │  ┌────────────────────┐  ┌──────────────────────────┐   │    │
│  │  │ Tr31Aes128Crypto   │  │ Aes128Crypto             │   │    │
│  │  │ - TR-31 Version D  │  │ - AES-128 ECB encrypt    │   │    │
│  │  │ - CMAC-AES-128     │  │   /decrypt               │   │    │
│  │  │ - 144-byte ASCII   │  │ - GenerateRandomKey       │   │    │
│  │  │   block            │  │ - SecureClear             │   │    │
│  │  └────────────────────┘  └──────────────────────────┘   │    │
│  └─────────────────────────────────────────────────────────┘    │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────┐    │
│  │                  Communication                           │    │
│  │  ┌──────────────────────────────────────────────────┐   │    │
│  │  │ NidecLibWrapper (P/Invoke)                        │   │    │
│  │  │ - ConnectDevice / DisconnectDevice                │   │    │
│  │  │ - CheckConnection / GetDllRevision               │   │    │
│  │  │ - TraceOpen / TraceClose / TraceWrite             │   │    │
│  │  │ - ExecuteCommand / CancelCommand                  │   │    │
│  │  └──────────────────────────────────────────────────┘   │    │
│  └─────────────────────────────────────────────────────────┘    │
│                                                                   │
│  ┌─────────────────────────────────────────────────────────┐    │
│  │                    Data                                  │    │
│  │  - DeviceConnectionResult / DeviceOperationResult        │    │
│  │  - DeviceCommandResult                                   │    │
│  │  - ApplicationInfo / PinTestResult / CapkConfig          │    │
│  └─────────────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────┐
│                     External Dependencies                        │
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │              NidecLib.dll (USB Communication)             │  │
│  │  - ConnectDevice / DisconnectDevice                       │  │
│  │  - CheckConnection / GetDllRevision                       │  │
│  │  - ExecuteCommand / CancelCommand                         │  │
│  │  - TraceOpen / TraceClose / TraceWrite                    │  │
│  └──────────────────────────────────────────────────────────┘  │
│                 GPN600-001 Security CPU (USB PID 1105)           │
└─────────────────────────────────────────────────────────────────┘
```

## Components

| Component | Purpose | Details |
|-----------|---------|---------|
| DeviceManager | Connection orchestration + all security command flows | [Link](components/device-manager.md) |
| NidecLibWrapper | P/Invoke wrapper for NidecLib.dll | [Link](components/nideclib-wrapper.md) |
| Tr31Aes128Crypto | TR-31 key block generation (AES-128, Version D) | [Link](components/tr31-aes128-crypto.md) |
| Aes128Crypto | AES-128 ECB encrypt/decrypt + utilities | [Link](components/aes128-crypto.md) |
| PinService | Offline PIN / EMV Level-2 test orchestration | [Link](components/pin-service.md) |

## Technical Stack

| Layer | Technology |
|-------|------------|
| Framework | .NET Framework 4.8 |
| UI | WPF (Windows Presentation Foundation) |
| Language | C# |
| IDE | Visual Studio 2022 |
| Communication | NidecLib.dll (USB, PID: 1105) |
| Target OS | Windows 10/11 |

## Cryptographic Specifications

| Algorithm | Specification | Usage |
|-----------|---------------|-------|
| AES-128 ECB | FIPS 197 | CG7/CG8 challenge encrypt/decrypt; CpB PIN block host-decrypt |
| AES-128 CBC | FIPS 197 | TR-31 key block ciphertext (MAC as IV) |
| CMAC-AES-128 | RFC 4493 | TR-31 subkey derivation and MAC computation |
| TR-31 | ASC X9 TR 31-2018 (Version D header) | Key block format for all key injection commands |
| ISO 9564-1 format 4 | ISO 9564-1 | PIN block format returned by CpB; host decryption |

There is no Triple-DES, no RSA, no DUKPT, and no online PIN in this codebase.

## Key Flows

### Master Key Injection (CGʹ, spec §6.2)

```
1. Host wraps Km under Kt using TR-31 AES-128 (header: D0144K1AD00N0000)
2. Send CGʹ (C G 0x60) + 144-byte ASCII TR-31 block to device
3. Device decrypts and stores Km permanently (one-shot per device lifecycle)
```

### Device Authentication (spec §6.4, §6.5, §7.1, §7.2)

```
1. CGQ: Host wraps Ke under Km (TR-31, header D0144K1AD00N0000) → device stores Ke
2. CGR: Host wraps Kwa under Ke (TR-31, header D0144D0AB00N0000) → device stores Kwa
3. CG7: Device generates RndDt_A, returns AES-ECB(Kwa, RndDt_A)
4. CG8: Host generates RndDt_B, sends AES-ECB(Kwa, interleave(B,A))
        Device verifies and returns AES-ECB(Kwa, RndDt_B); host verifies → mutual auth done
```

### PIN Block Encryption (spec §8.1)

```
1. CGS: Load Ke for PIN (TR-31 under Km)
2. CGT: Load Kwp (TR-31 under Ke)
3. Cp0: Open PINPAD on device → cardholder enters PIN
4. C90: Enable magnetic-stripe read → C22 polling until swipe
5. CpB: Device returns AES-ECB(Kwp, ISO 9564 format 4 PIN block)
6. Host decrypts: AES-decrypt(block, Kwp) XOR PAN field → AES-decrypt → plain PIN digits
```

### Offline PIN Test (EMV Level-2)

```
1. Cn0:  Memory initialization
2. Cn6:  Set device date/time
3. CnZ:  Terminal config + EMV parameters (TLV)
4. CnA:  Start payment → discover AIDs on card (5 supported: MC, Visa, JCB, UnionPay, Discover)
5. CnB:  Read record for selected AID
6. CnC:  Set EMV config + CAPK (TLV)
7. CnQ:  Transaction info → PIN requirement flag (0x00=none, 0x01=offline/requested; spec §8.17.11 defines only these — 0x03 "online" was MPT200-only, removed D5)
8. Cp0:  Open PINPAD (offline mode 0x30, 4-digit)
9. Cp1:  Poll keystrokes until Enter (0x18) or Cancel (0x19)
10. CnF: Verify PIN against ICC → P (success) or N + remaining tries
```

## File Structure

```
GPN600-001-Testtool/
├── Views/
│   ├── MainWindow.xaml/cs     # Main UI
│   └── AlertWindow.xaml/cs    # Modal alerts
├── Models/
│   ├── Cryptography/
│   │   ├── Tr31Aes128Crypto.cs    # TR-31 AES-128 key block
│   │   └── Aes128Crypto.cs        # AES-128 ECB + utilities
│   ├── Communication/
│   │   └── NidecLibWrapper.cs     # P/Invoke wrapper
│   ├── Device/
│   │   ├── DeviceManager.cs       # Main orchestrator
│   │   ├── DeviceInfo.cs
│   │   └── DeviceOperationResults.cs
│   ├── Logging/
│   │   ├── LogEntry.cs
│   │   └── LogLevel.cs
│   └── Data/
│       ├── ApplicationInfo.cs
│       ├── CapkConfig.cs
│       └── PinTestResult.cs
├── Services/
│   └── PinService.cs          # Offline PIN / EMV Level-2
└── Lib/
    ├── NidecLib.dll
    └── NIDECLIB_CONFIG.INI
```

## References

- ASL-NP-37625-03 — Security CPU command spec (key injection, auth, PIN block, §6–§8)
- ASL-NP-37625-01 — Interface spec (USB transport, EMV commands §8.17–§8.18)
- ASC X9 TR 31-2018 — TR-31 Key Block Specification
- RFC 4493 — CMAC-AES-128
- ISO 9564-1 — PIN block format 4
