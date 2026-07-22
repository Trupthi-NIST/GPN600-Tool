# GPN600-001 Test Tool Overview

A Windows desktop tool that validates the Security CPU of the NIDEC GPN600-001 ICCR (IC Card Reader) over USB. It executes the security command sequences (key injection, device authentication, PIN/EMV operations) from spec ASL-NP-37625-03 directly from the host PC.

## Responsibilities

- Connecting/disconnecting to the GPN600-001 over USB, and post-connection vendor initialization (`C0@2`).
- Master Key (Km) injection (CGʹ, spec §6.2).
- Mutual authentication via the device authentication sequence CGQ → CGR → CG7 → CG8 (spec §6.4, §6.5, §7.1, §7.2).
- PIN block encryption flow (CGS/CGT → C90/C22 → Cp0 → CpB, spec §8.1) and host-side ISO 9564-1 Format 4 decryption.
- Offline PIN verification (EMV Level-2 transaction Cn0 → … → CnF).
- Logging all command send/receive traffic to the on-screen log and to `NidecLib.dll`'s trace file.

## Explicit Non-Responsibilities

- Online PIN and DUKPT are not implemented (future work; present in the sister MPT200 project but not ported to this tool).
- RSA / Triple-DES class ciphers are not used. Key protection is entirely AES-128-based.
- EMV TAG encryption (§8.2) and encrypted magnetic-stripe read (§8.3) are not implemented (Pending).
- No communication with the Android application layer. Security commands talk directly to the Security CPU.

## System Position

```mermaid
graph TD
    USER["Operator / Cardholder"]
    APP["GPN600-001 Test Tool (.exe)\nWPF / .NET Framework 4.8"]
    NLIB["NidecLib.dll\n(Vendor USB library)"]
    SCPU["GPN600-001 Security CPU\n(USB PID 1105)"]

    USER --> APP
    APP -->|P/Invoke| NLIB
    NLIB -->|USB| SCPU
```

## Dependencies

| Dependency | Linkage | Purpose | Source |
|---|---|---|---|
| `NidecLib.dll` | Dynamic (P/Invoke `DllImport`, load-time binding) | USB transport (connect, command send/receive, tracing) | `Models/Communication/NidecLibWrapper.cs:13`, `:33` |
| `System.Security.Cryptography` (`Aes`) | System (.NET BCL) | AES-128 ECB/CBC, CMAC, random number generation | `Models/Cryptography/Aes128Crypto.cs:2`, `Tr31Aes128Crypto.cs:2` |
| WPF (`PresentationFramework` etc.) | System (.NET BCL) | UI framework | `GPN600-001-Testtool.csproj:6` (`<UseWPF>true`) |

`NidecLib.dll` is referenced via P/Invoke `[DllImport("NidecLib.dll")]` rather than `LoadLibrary`/`GetProcAddress` (`NidecLibWrapper.cs:33-89`). Since the CLR loads it on first call, if `NidecLib.dll` is not in the same folder as the `.exe`, the app crashes with a `DllNotFoundException` immediately after startup. The `PostBuild` target copies `Lib\NidecLib.dll` and `NIDECLIB_CONFIG.INI` to the output directory (`GPN600-001-Testtool.csproj:40-42`).

## Build Settings

| Setting | Value | Source | Reason |
|---|---|---|---|
| Target Framework | .NET Framework 4.8 | `GPN600-001-Testtool.csproj:5` | Required for WPF + Win32 DLL (P/Invoke). Windows-only |
| Output Type | WinExe | `GPN600-001-Testtool.csproj:4` | GUI app (no console window) |
| UI | WPF | `GPN600-001-Testtool.csproj:6` | XAML-based UI |
| RootNamespace | `GPN600_001_Testtool` | `GPN600-001-Testtool.csproj:7` | Avoids the hyphen in the assembly name |
| Version | 1.1.1 | `GPN600-001-Testtool.csproj:11` | Release version |
| Post-Build | Copies `NidecLib.dll` + `NIDECLIB_CONFIG.INI` to the output directory | `GPN600-001-Testtool.csproj:40-42` | Without this, the app crashes at startup |

Cannot be built on Linux (.NET Framework 4.8 + WPF + Win32 DLL are all Windows-dependent).

## Related Documentation

- Internal design index: [INDEX.md](INDEX.md)
- API specification: [docs/api/](../api/)
- Architecture: [02_architecture.md](02_architecture.md)
- Glossary: [01_glossary.md](01_glossary.md)
- Known issues: [06_known_issues.md](06_known_issues.md)
- External specifications: `ASL-NP-37625-03` (security spec), `ASL-NP-37625-01` (interface spec, not yet obtained)
