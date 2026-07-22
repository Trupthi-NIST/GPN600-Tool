# 03 - Build and Run

How to build, package, and run the **GPN600-001 ICCR Security Test Tool**. This document is written for an engineer with strong C#/.NET experience but no prior context on this tool.

The tool is a single WPF executable that talks to the NIDEC GPN600-001 IC Card Reader's Security CPU over USB (via a vendor P/Invoke DLL). It ships in four **build-time editions** that physically include or exclude feature modules from the binary.

---

## 1. Prerequisites

| Requirement | Detail |
|---|---|
| OS | **Windows only** (Windows 10 / 11). The tool uses WPF + a Win32 vendor DLL. |
| Target framework | **.NET Framework 4.8** (`net48`) - see `GPN600-001-Testtool.csproj:5`. |
| UI stack | WPF (`UseWPF=true`, `GPN600-001-Testtool.csproj:6`). |
| IDE | **Visual Studio 2022** (any edition: Community / Professional / Enterprise). |
| Build engine | **MSBuild** from VS 2022. The `dotnet` CLI is present on the dev machine but the project targets `net48`, so use **MSBuild**, not `dotnet build`. |
| Vendor DLL | `Lib\NidecLib.dll` (~1.76 MB), `Lib\NIDECLIB_CONFIG.INI`, `Lib\NidecLib.h` are committed in the repo. The DLL is required at runtime. |
| Hardware (to run against a device) | A GPN600-001 ICCR connected over USB. Not needed to build. |

> **Cannot be built on Linux / macOS / CI-without-Windows.** .NET Framework 4.8 + WPF + the Win32 `NidecLib.dll` all require a Windows host. There is no cross-platform build path.

> **You need the specific working tree, not a fresh clone.** The `Modules/` architecture this document describes is **uncommitted** (see `02-status.md` §0). A fresh `git clone` gives you only `HEAD` — the pre-refactor flat v1.1.1 architecture — which will **not** match these docs and will not build the module-based tool. Obtain the actual working-tree folder as part of the handover (machine/folder transfer), and **commit it as your first action**.

---

## 2. Editions (build-time feature gating)

The tool is one assembly, but each feature is a **module** guarded by a `MODULE_*` compilation symbol. An edition is just a named set of those symbols. A symbol left undefined means the module's source is `#if`-excluded and its type is **physically absent from the shipped binary** - not merely hidden at runtime.

Two layers enforce this (both keyed on the same symbol):

1. **Registry gate** - `Modules/ModuleRegistry.cs:18-82` wraps every `list.Add(new XxxModule())` in `#if MODULE_XXX`.
2. **File-level gate** - each module's own source file opens with `#if MODULE_XXX` (e.g. `Modules/KmInjection/KmInjectionModule.cs:1`, `Modules/DukptIpek/DukptIpekModule.cs:1`). So when the symbol is undefined, the class does not compile into the DLL at all.

The symbol sets are defined per edition in the csproj:

| Edition | Defined where | Purpose |
|---|---|---|
| `InternalFull` | `GPN600-001-Testtool.csproj:33-35` | **Default.** All 14 modules. Internal engineering build. |
| `PCILabSecurity` | `GPN600-001-Testtool.csproj:36-38` | Security-lab build: key injection, auth, PIN block, PIN ops, EMV L2, mag/IC, EMV TAG. |
| `CustomerSubset` | `GPN600-001-Testtool.csproj:39-41` | Minimal external build: Km injection, device auth, PIN block, offline PIN only. |
| `Factory` | `GPN600-001-Testtool.csproj:42-44` | Production-line build: Km injection, device auth, Kt load, DUKPT IPEK injection. |

The default is applied when `-p:Edition=` is not passed (`GPN600-001-Testtool.csproj:31`: `Edition = InternalFull`).

> **For development and orientation, build `InternalFull`** (the default) — it contains every module, so you can see and exercise the entire test surface. Use the narrower editions only when producing a lab/customer/factory drop.

---

## 3. Building

### 3.1 In Visual Studio

1. Open `GPN600-001-Testtool.sln` in Visual Studio 2022.
2. Build (F6 / Build Solution).
3. Run `bin\Debug\net48\GPN600-001-Testtool.exe`.

> Visual Studio's default build produces the **`InternalFull`** edition (no `Edition` property is set in the IDE, so the csproj default takes over). To build a different edition from the IDE, add `/p:Edition=<name>` under Project Properties -> Build -> "Additional MSBuild arguments", or use the command line below.

### 3.2 From the command line (per-edition)

Build the **`.csproj` directly** (not the `.sln`) to avoid solution-platform (`MSB1008`) issues. Per project rule 14 (always clean-rebuild), use `-t:Rebuild`, never a bare incremental build.

**Locate MSBuild** (path varies by VS edition):

```
C:\Program Files\Microsoft Visual Studio\2022\<Edition>\MSBuild\Current\Bin\MSBuild.exe
```

`<Edition>` is `Community`, `Professional`, or `Enterprise` depending on what is installed.

**Exact commands** (Release, from a Developer Command Prompt or any shell):

```
MSBuild GPN600-001-Testtool.csproj -t:Rebuild -p:Configuration=Release -p:Edition=InternalFull
MSBuild GPN600-001-Testtool.csproj -t:Rebuild -p:Configuration=Release -p:Edition=PCILabSecurity
MSBuild GPN600-001-Testtool.csproj -t:Rebuild -p:Configuration=Release -p:Edition=CustomerSubset
MSBuild GPN600-001-Testtool.csproj -t:Rebuild -p:Configuration=Release -p:Edition=Factory
```

For a debug build swap `-p:Configuration=Debug`. There is **no `-p:Platform`** to set - the project is `AnyCPU` (the csproj declares no `Platform`).

**First build of a fresh checkout** must restore packages first, or you get `NETSDK1047 ... project.assets.json ... net48`:

```
MSBuild GPN600-001-Testtool.csproj -t:Restore
MSBuild GPN600-001-Testtool.csproj -t:Rebuild -p:Configuration=Release -p:Edition=InternalFull
```

> **git-bash switch quirk:** if you build from Git Bash, MSBuild's `/t:` `/p:` `/nologo` slash-switches get mangled into POSIX paths (e.g. `/nologo` becomes `C:/Program Files/Git/nologo`). **Always use the dash form** (`-t:` `-p:` `-nologo`) shown above. The dash form also works fine in cmd/PowerShell/Developer Command Prompt.

> **All editions write to the same output folder** (`bin\<Config>\net48\`). `Edition` only changes `DefineConstants`, not the output path, so rebuilding a different edition **overwrites** the previous edition's `.exe` in place. If you need several editions side by side, copy each build out before building the next.

### 3.3 Build flow

```mermaid
flowchart TD
    A[MSBuild -p:Edition=X] --> B{Edition property}
    B -->|sets DefineConstants| C[MODULE_* symbols]
    C --> D[Compile: modules with defined symbol only]
    D --> E[GPN600-001-Testtool.exe in bin/Config/net48]
    E --> F[PostBuild: copy NidecLib.dll + INI next to exe]
    F --> G[Runnable package]
```

---

## 4. Edition to module matrix

Modules are listed in registration (tab) order. Legend for status: **HW-VERIFIED** = confirmed on real hardware; **IMPL / AWAITING-HW** = implemented, not yet hardware-verified; **DISPROVEN** = implemented and then HW-tested and shown to be wrong (kept as an explicit state so nobody re-tries it thinking it just needs a hardware run); **STUB** = UI frame + command catalog only, wire bytes not yet bound; **INTERNAL DIAG** = internal diagnostic utility. **`02-status.md` is the single source of truth for feature state** — this column is only a quick tag.

| Module (class) | Gate symbol | Status | InternalFull | PCILabSecurity | CustomerSubset | Factory |
|---|---|---|:---:|:---:|:---:|:---:|
| KmInjection (`KmInjectionModule`) | `MODULE_KMINJECTION` | HW-VERIFIED | Yes | Yes | Yes | Yes |
| DeviceAuth (`DeviceAuthModule`) | `MODULE_DEVICEAUTH` | HW-VERIFIED | Yes | Yes | Yes | Yes |
| PinBlockAes (`PinBlockAesModule`) | `MODULE_PINBLOCK` | HW-VERIFIED | Yes | Yes | Yes | - |
| OfflinePin (`OfflinePinModule`) | `MODULE_OFFLINEPIN` | AWAITING-HW — **BLOCKED** ¹ | Yes | Yes | Yes | - |
| PinOps (`PinOpsModule`) | `MODULE_PINOPS` | IMPL / AWAITING-HW ² | Yes | Yes | - | - |
| DukptIpek (`DukptIpekModule`) | `MODULE_DUKPT` | **DISPROVEN** ³ | Yes | - | - | Yes |
| KtLoad (`StubModule`) | `MODULE_KTLOAD` | STUB | Yes | - | - | Yes |
| EmvL2 (`StubModule`) | `MODULE_EMVL2` | STUB | Yes | Yes | - | - |
| MagIc (`StubModule`) | `MODULE_MAGIC` | STUB | Yes | Yes | - | - |
| EmvTag (`StubModule`) | `MODULE_EMVTAG` | STUB | Yes | Yes | - | - |
| OnlinePin (`StubModule`) | `MODULE_ONLINEPIN` | STUB | Yes | - | - | - |
| EncryptedTrack (`StubModule`) | `MODULE_ENCTRACK` | STUB | Yes | - | - | - |
| Fuzzing (`StubModule`) | `MODULE_FUZZING` | STUB | Yes | - | - | - |
| RawCommand (`RawCommandModule`) | `MODULE_RAWCOMMAND` | INTERNAL DIAG | Yes | - | - | - |

Module counts: **InternalFull = 14, PCILabSecurity = 8, CustomerSubset = 4, Factory = 4.** Source of truth: the `DefineConstants` lists at `GPN600-001-Testtool.csproj:33-44` cross-referenced with the `#if MODULE_*` gates in `Modules/ModuleRegistry.cs:18-82`.

¹ OfflinePin is code-complete but **hardware-BLOCKED** at `Cp0` EnterPIN → error 03. ² PinOps' `Cp2` (Get PIN Block) is blocked on the disproven DUKPT chain. ³ DukptIpek's `Cna` was HW-tested 2026-06-24 and disproven — `Cna` is not a GPN600 command; do **not** re-attempt it as a hardware run. See `02-status.md` §4 (blockers) and `04-remaining-work.md` §4.1 — that dashboard is the single source of truth for these states.

> The connect/disconnect/log chrome (in `MainWindow`) is **not** a module and cannot be gated - it exists in every edition.

---

## 5. PostBuild packaging (required for the exe to start)

The vendor USB DLL is not embedded; it is copied next to the `.exe` after every build by a `PostBuild` target (`GPN600-001-Testtool.csproj:61-63`):

```
if exist "$(ProjectDir)Lib\NidecLib.dll"        copy "...Lib\NidecLib.dll"        "$(TargetDir)NidecLib.dll" /Y
if exist "$(ProjectDir)Lib\NIDECLIB_CONFIG.INI" copy "...Lib\NIDECLIB_CONFIG.INI" "$(TargetDir)NIDECLIB_CONFIG.INI" /Y
```

So a correct build folder (`bin\<Config>\net48\`) contains:

| File | Origin | Needed at runtime? |
|---|---|---|
| `GPN600-001-Testtool.exe` | build output | - |
| `NidecLib.dll` | copied from `Lib\` | **Yes** |
| `NIDECLIB_CONFIG.INI` | copied from `Lib\` | **Yes** |

> **DllNotFoundException at startup:** if `NidecLib.dll` (or its INI) is missing next to the `.exe`, the app **crashes on launch** with `DllNotFoundException` (the P/Invoke into `NidecLib.dll` fails on first call during device-layer init). If this happens, either rebuild (the PostBuild target re-copies), or manually copy both files from `Lib\` into the exe folder. When distributing the tool, always ship the `.exe`, `NidecLib.dll`, and `NIDECLIB_CONFIG.INI` together.

---

## 6. Running the tool

1. Connect a GPN600-001 ICCR over USB.
2. Launch `bin\<Config>\net48\GPN600-001-Testtool.exe`.
3. Click **Connect**. The tool enumerates the device by its USB product ID and sends the vendor init (`C0@2`) automatically.
4. The available feature tabs depend on the edition the binary was built with (see the matrix in section 4).

**USB identity of the target device:**

| Field | Value | Source |
|---|---|---|
| Product ID (PID) | `1105` | `Models/Device/DeviceManager.cs:18` (`Gpn600UsbPid = "1105"`) |
| Vendor ID (VID) | `077A` | Confirmed from hardware (NIDEC SANKYO); handled inside `NidecLib.dll`, not a code constant here |

If Connect fails, verify the device is the GPN600-001 (VID `077A` / PID `1105`), that its USB driver is installed, and that only one such device is attached.

**USB driver.** The device driver is provided with the vendor/device package — it is **not** in this repo. Confirm it is installed by opening Windows **Device Manager** and checking that the unit enumerates under **VID `077A` / PID `1105`** before clicking Connect. (The exact driver package/INF was not part of this handover; obtain it from the device/vendor materials if the unit does not enumerate.)

**Running without a device.** The tool **launches and renders all of the edition's feature tabs without a device attached** — tabs are built from the module registry at startup, independent of connection state. Only **Connect** and device operations require the physical GPN600-001. This makes it safe to build, launch, and explore the UI on any Windows machine.

---

## 7. Developer-environment notes

| Topic | Note |
|---|---|
| Build engine | Use **MSBuild** from VS 2022, not `dotnet build` (project is `net48`). |
| Build the `.csproj`, not the `.sln` | Avoids `MSB1008` solution-platform errors from the command line. |
| Clean rebuild only | Project rule 14: always `-t:Rebuild`. Incremental builds can silently link stale objects and mask regressions. |
| Restore first on fresh checkout | Run `-t:Restore` once before the first `-t:Rebuild`, or you hit `NETSDK1047`. |
| Git Bash switches | Use dash-prefixed switches (`-t:` `-p:`); slash switches get rewritten into paths in git-bash. |
| Edition default | Omitting `-p:Edition=` yields `InternalFull` (`GPN600-001-Testtool.csproj:31`). |
| Output path is edition-independent | All editions land in `bin\<Config>\net48\`; a new edition overwrites the previous exe. |

---

## 8. Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `DllNotFoundException` immediately on launch | `NidecLib.dll` / `NIDECLIB_CONFIG.INI` not next to the `.exe` | Rebuild (PostBuild re-copies) or manually copy both from `Lib\`. Always distribute all three files together. |
| `NETSDK1047 ... project.assets.json ... net48` | Packages not restored on a fresh checkout | Run `MSBuild GPN600-001-Testtool.csproj -t:Restore` first, then rebuild. |
| `MSB1008: Only one project can be specified` | Building the `.sln` with a bad platform, or passing multiple targets | Build the `.csproj` directly with a single `-p:Configuration=` and `-p:Edition=`. |
| Slash switches turn into paths (e.g. `C:/Program Files/Git/nologo`) | Building from Git Bash | Use dash-prefixed switches: `-t:Rebuild -p:Configuration=Release -nologo`. |
| A feature tab you expected is missing | The edition you built excludes that module by design | Rebuild with an edition that includes it (e.g. `-p:Edition=InternalFull`). See the matrix in section 4. |
| "Build succeeded" but old behavior persists | An incremental build reused stale `.obj`/`.dll` | Rerun with `-t:Rebuild`; never trust an incremental build (rule 14). |
| Connect does nothing / device not found | Wrong device, missing driver, or multiple devices | Confirm VID `077A` / PID `1105`, install the USB driver, attach only one GPN600-001. |
| A module tab shows disabled buttons / "Awaiting spec" badges | That module is a **STUB** (wire bytes not yet bound) | Expected. See status column in section 4; stubs are UI frames only. |

---

## 9. Quick reference

```
# Fresh checkout, full internal build (Release):
MSBuild GPN600-001-Testtool.csproj -t:Restore
MSBuild GPN600-001-Testtool.csproj -t:Rebuild -p:Configuration=Release -p:Edition=InternalFull

# Output:
bin\Release\net48\GPN600-001-Testtool.exe   (+ NidecLib.dll + NIDECLIB_CONFIG.INI)

# Editions:  InternalFull (14) | PCILabSecurity (8) | CustomerSubset (4) | Factory (4)
# Device:    USB VID 077A / PID 1105
```
