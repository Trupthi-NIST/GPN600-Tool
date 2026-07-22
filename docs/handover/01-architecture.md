# GPN600-001 Test Tool — Architecture (Handover)

> **Audience:** an engineer taking over development of this tool with strong C#/.NET but no prior context on the GPN600-001 or the NIDEC ASL-NP-37625 specs.
>
> **Scope:** this document describes the **current working-tree architecture** (post-refactor into a module framework). It is deliberately about *shape and wiring*, not per-feature protocol detail. For feature-by-feature status and wire bytes, see the other handover docs.
>
> **Survey date:** 2026-07-22 (working tree). Every `(file.cs:NN)` citation is relative to the current **uncommitted** tree; after the first commit, re-verify each against the cited symbol name (the stable anchor), since line numbers drift.

---

## 0. Read this first (two framing facts)

**0.1 The module architecture is live but 100% uncommitted.** Everything described below — the entire `Modules/` framework and every module class — exists **only in the local working tree**, not in any git commit. `Modules/` is untracked; `Views/MainWindow.xaml(.cs)` is heavily modified vs `HEAD` (the old monolithic tab-per-feature code-behind). Treat every claim here as "current working tree," not "current HEAD." Commit before you do anything else.

**0.2 What the device actually is.** The GPN600-001 is an i.MX8MM, Android-based ICCR (IC Card Reader). But the security commands this tool sends (key injection, device authentication, PIN/EMV) go from the host PC **directly to a separate Security CPU** over a vendor USB endpoint. **Android is not in that path.** Do not look for an Android/network component — there is none in this tool's flow.

---

## 1. System position

The tool is a Windows desktop app that talks to the device's Security CPU through a vendor USB library (`NidecLib.dll`). Nothing in the security path touches the device's Android side.

```mermaid
graph LR
    subgraph Host["Host PC — Windows 10/11"]
        APP["GPN600-001-Testtool.exe<br/>WPF / .NET Framework 4.8"]
        DLL["NidecLib.dll<br/>vendor USB library"]
        APP -->|"P/Invoke (StdCall)"| DLL
    end

    subgraph Dev["GPN600-001 ICCR — i.MX8MM"]
        SEC["Security CPU<br/>key inject / auth / PIN / EMV"]
        AND["Android application CPU"]
    end

    DLL -->|"USB vendor endpoint<br/>PID 1105 / VID 077A"| SEC
    AND -. "not in the security path" .- SEC
```

| Fact | Value | Source |
|---|---|---|
| USB Product ID (PID) | `"1105"` | `Models/Device/DeviceManager.cs:18` (`Gpn600UsbPid`) |
| USB Vendor ID (VID) | `077A` (hex) | `.claude/CLAUDE.md`; confirmed on HW |
| Transport | USB via vendor DLL, P/Invoke `StdCall` | `Models/Communication/NidecLibWrapper.cs:13,33` |
| Physical port | GPN600-001 **Port 2** (below OTG/Port 1, above Ethernet) | v1.1.0 HANDBOOK |

USB connect/disconnect and the `C0@2` vendor-init-on-connect are **HW-VERIFIED**.

---

## 2. Module architecture

The old design had one giant `MainWindow` with a tab and click-handlers per feature. The current design splits that into **three layers**: shared UI chrome, a module framework, and reused core services.

```mermaid
graph TD
    subgraph L1["Views/ — shared chrome ONLY"]
        MW["MainWindow.xaml(.cs)<br/>connect bar · log grid · empty TabControl · status bar"]
        AW["AlertWindow<br/>swipe / PIN prompts"]
    end
    subgraph L2["Modules/ — framework + per-feature modules"]
        REG["ModuleRegistry<br/>#if MODULE_* gated list"]
        HOST["ModuleHost : IModuleHost"]
        IFACE["ITestModule / IModuleHost / IReadOnlyKeyState"]
        MODS["14 modules<br/>7 real + 7 StubModule"]
    end
    subgraph L3["Reused core"]
        DM["DeviceManager"]
        PS["PinService"]
        CR["Aes128Crypto / Tr31Aes128Crypto"]
        NW["NidecLibWrapper"]
    end
    MW -->|InitializeModules| REG
    REG -->|CreateModules host| MODS
    MW --> HOST
    HOST --> DM
    MODS -->|host.Device| DM
    MODS -. OfflinePin only .-> PS
    PS --> DM
    DM --> NW
```

### 2.1 The contracts (`Modules/*.cs`)

| Type | File | What it is |
|---|---|---|
| `ITestModule` | `Modules/ITestModule.cs:11` | The interface **every feature tab implements**. Members: `ModuleId`, `TabHeader`, `SpecReference`, `Catalog`, `CreateView(IModuleHost) → UserControl`, `OnConnectionChanged(bool)`. A module builds its own UI in code and is handed the host at view-creation time. |
| `IModuleHost` | `Modules/IModuleHost.cs:11` | The **narrow surface** a module is allowed to touch: `Device` (the single `DeviceManager`), `Keys` (`IReadOnlyKeyState`), `Log(level,message)`, `SetBusy(command)` / `ClearBusy()`, `ShowBlockingPrompt(header,message) → AlertWindow`. Routing all access through this keeps modules away from `NidecLibWrapper` and gives one place to swap logging/prompting. |
| `IReadOnlyKeyState` | `Modules/IReadOnlyKeyState.cs:8` | Read-only projection of the key material held privately by `DeviceManager`: `HasKe`, `HasKwa`, `HasKwp`, `HasEncryptedPinBlock`. Lets a module check prerequisites ("is Kwp loaded?") without ever seeing key bytes. **Implemented by `DeviceManager`** (`DeviceManager.cs:16`). |

### 2.2 The framework (`Modules/*.cs`)

| Type | File | Role |
|---|---|---|
| `ModuleRegistry` | `Modules/ModuleRegistry.cs:11` | Static build-time registry. `CreateModules(IModuleHost)` returns `IReadOnlyList<ITestModule>`, each `list.Add(...)` wrapped in `#if MODULE_*`. **Tab order = registration order** (not alphabetical). |
| `ModuleHost` | `Modules/ModuleHost.cs:11` | Concrete `IModuleHost`. Constructed once by `MainWindow.InitializeModules()` with delegates for log/prompt/busy wired to the shared chrome. Its `Keys` is just the same `DeviceManager` (which implements `IReadOnlyKeyState`) — see `ModuleHost.cs:28`. |
| `ModuleUi` | `Modules/ModuleUi.cs` | `internal static` WPF-builder helpers (`Panel()`, `Header()`, `Label()`, `Input()`, `PrimaryButton()`, `Output()`, `Scroll()`). Lets each module build its tab body in C#, so a module stays a **single build-gated `.cs` file** with no per-module `.xaml`. |
| `CommandCatalog` | `Modules/CommandCatalog.cs` | Ordered, append-only `List<CommandDescriptor>` a module *may* declare. Populated with real entries **only by `PinOpsModule`** today; the other real modules leave it empty and drive the device directly. Every `StubModule` fills it with unbound descriptors. |
| `CommandDescriptor` | `Modules/CommandDescriptor.cs:13` | One command's metadata: `Id`, `Label`, `SpecRef`, `BuildBytes` (`Func<byte[]>`; **null = "not yet spec-bound"**), `ParseResponse`, `TimeoutMs` (default 5000), and `IsBound => BuildBytes != null` (`CommandDescriptor.cs:42`). This is the layer that lets a feature be *framed* (visible, disabled) before its GPN600 command bytes are known. |
| `StubModule` | `Modules/StubModule.cs:14` | Generic placeholder `ITestModule`. Renders its header, a note, and **one disabled button per planned step** ("— Awaiting binding / hardware", gray). It is **always compiled (no `#if`)** — it is shared infrastructure; the registry gates each *use* of it. Instantiated **7×**. |

### 2.3 `MainWindow` = shared chrome only

`MainWindow` no longer contains any feature-specific handlers, tab XAML, or crypto/device calls. It owns only the chrome that is common to every test:

- Menu bar, Connect / Disconnect / Cancel bar, status badge (`MainWindow.xaml.cs`, e.g. `Connect_Click:240`, `Disconnect_Click:277`, `Cancel_Click:225`)
- The Activity Log `DataGrid` (level filter, auto-scroll, colored level pills)
- Multi-segment status bar (`Command:` / device state)
- **The module tabs, built in a loop.** `MainWindow.xaml` declares only an empty `<TabControl x:Name="MainTabControl" .../>` (`MainWindow.xaml:420`).

The constructor creates the single `DeviceManager`, wires its events, then calls `InitializeModules()` (`MainWindow.xaml.cs:50-78`): it builds the `ModuleHost`, calls `ModuleRegistry.CreateModules(host)` (`:65`), and for each returned module creates a `TabItem` whose `Content = module.CreateView(_moduleHost)` (`:68-77`). Connection-state changes are fanned out to every module via `module.OnConnectionChanged(isConnected)` (`MainWindow.xaml.cs:156-158`). Operator prompts (swipe / PIN) surface through `AlertWindow`, either via `IModuleHost.ShowBlockingPrompt` or MainWindow's own swipe events.

---

## 3. How a module reaches the hardware

The standard path is four hops. A module never sees `NidecLib.dll` or even `NidecLibWrapper` — it only holds `IModuleHost`.

```mermaid
graph TD
    M["Test Module<br/>e.g. KmInjectionModule"]
    HOST["IModuleHost (ModuleHost)"]
    DM["DeviceManager<br/>~1537 lines"]
    NW["NidecLibWrapper<br/>P/Invoke, ~233 lines"]
    ND["NidecLib.dll<br/>vendor USB library"]
    PS["PinService<br/>~715 lines"]

    M -->|"host.Device.&lt;Async flow&gt;"| HOST
    HOST -->|"Device property"| DM
    M -.->|"OfflinePinModule only<br/>(one hop deeper)"| PS
    PS -->|"ctor-injected DeviceManager"| DM
    DM -->|"ExecuteCommand(bytes, timeout)<br/>the single chokepoint (:1402)"| NW
    NW -->|"DllImport StdCall"| ND
```

| Layer | File | Responsibility |
|---|---|---|
| `DeviceManager` | `Models/Device/DeviceManager.cs` (~1537 ln) | Orchestration. High-level async flows (`ConnectUsbDeviceAsync`, `InjectMasterKeyAsync`, `ExecuteAuthenticationSequenceAsync`, `LoadPinKeysAsync`, `CapturePanAsync`, `CapturePinEntryAsync`, `EncryptPinBlockAsync`, `DecryptPinBlock`, `InjectDukptIpekAsync`, `CancelOperation`, …). The **one low-level primitive** is `ExecuteCommand(byte[], uint timeoutMs)` at `:1402` — the single chokepoint that logs SEND/RECV hex and classifies positive/negative responses per spec §5. Also holds key state and implements `IReadOnlyKeyState`. |
| `NidecLibWrapper` | `Models/Communication/NidecLibWrapper.cs` (~233 ln) | All the P/Invoke `DllImport`s (`ConnectDevice`, `DisconnectDevice`, `CheckConnection`, `GetDllRevision`, `Trace*`, `ExecuteCommand`, `CancelCommand`), the response/error-code catalog (`DescribeErrorCode`, §7.3/§9), and hex helpers. |
| `NidecLib.dll` | `Lib/NidecLib.dll` | Vendor USB library. Resolved **by bare name** — must sit next to the `.exe` (PostBuild copies it; see §4). |

**Two caveats the next developer must internalize:**

1. **One-hop-deeper exception.** `OfflinePinModule` goes `Module → PinService → DeviceManager → NidecLibWrapper → NidecLib.dll`. `PinService` takes a `DeviceManager` by constructor injection and drives the EMV-L2 offline-PIN sequence (Cn0…CnF) over the same `ExecuteCommand` path. `OfflinePinModule` instantiates its own `PinService`.
2. **The "narrow surface" is a convention, not a type constraint.** `IModuleHost.Device` returns the **concrete `DeviceManager`**, not an interface — so a module can call *any* public `DeviceManager` method, including the raw `ExecuteCommand`. `PinOpsModule` and `RawCommandModule` both do exactly that. The restriction is enforced by the doc comment on `IModuleHost` and by code review, **not** by the C# type system.

---

## 4. Build-time edition mechanism (how modules are physically excluded)

Different customers/labs get different subsets of the tool. This is done at **compile time**, not at runtime — an excluded module's type is **physically absent from the binary**, not merely hidden.

The mechanism has two co-operating parts:

**(a) The `.csproj` maps an `Edition` MSBuild property → a set of `MODULE_*` compile symbols.**

```
msbuild GPN600-001-Testtool.csproj -t:Rebuild -p:Configuration=Debug -p:Edition=<edition>
```

If `-p:Edition` is omitted it defaults to `InternalFull` (`GPN600-001-Testtool.csproj:31`). Each edition is a `PropertyGroup` with a `Condition` that appends symbols to `DefineConstants` (`.csproj:33-44`).

**(b) `#if MODULE_*` guards consume those symbols in two places:**

- **Registration guard** — each `list.Add(new SomeModule())` in `ModuleRegistry.cs` is wrapped in `#if MODULE_X` (`ModuleRegistry.cs:18-82`). No symbol → the module is never registered → no tab.
- **File-body guard (real modules only)** — the entire source of a real module is wrapped in `#if MODULE_X` (e.g. `KmInjectionModule.cs:1`/`:104`). No symbol → the type does not even compile into the assembly.

`StubModule.cs` has **no** `#if` — only its per-feature *registration* in `ModuleRegistry` is gated.

### Edition → module map

| Edition | csproj | `MODULE_*` symbols | Modules included |
|---|---|---|---|
| `InternalFull` (default) | `:34` | KMINJECTION, DEVICEAUTH, PINBLOCK, OFFLINEPIN, PINOPS, KTLOAD, EMVL2, MAGIC, EMVTAG, ONLINEPIN, DUKPT, ENCTRACK, FUZZING, RAWCOMMAND | All 14 (7 real + 7 stub), incl. internal-only Raw Command |
| `PCILabSecurity` | `:37` | KMINJECTION, DEVICEAUTH, PINBLOCK, OFFLINEPIN, PINOPS, EMVL2, MAGIC, EMVTAG | 8: Km/Auth/PinBlock/OfflinePin/PinOps (real) + EmvL2/MagIc/EmvTag (stub). No DUKPT, RawCommand, or Fuzzing |
| `CustomerSubset` (external) | `:40` | KMINJECTION, DEVICEAUTH, PINBLOCK, OFFLINEPIN | 4, all real: Km/Auth/PinBlock/OfflinePin |
| `Factory` | `:43` | KMINJECTION, DEVICEAUTH, KTLOAD, DUKPT | 4: Km/Auth (real) + KtLoad (stub) + DukptIpek (real) |

`MODULE_RAWCOMMAND` is present **only** in `InternalFull`.

> **Known gating gap (pre-existing).** Physical exclusion currently relies **only** on the `#if` file-body guards. The belt-and-suspenders "Layer 2" the unified plan calls for — `<Compile Remove>` / `<Page Remove>` ItemGroups in the `.csproj` — **does not exist** in the current `.csproj`. It happens to be safe today because every real module wraps its whole file body in `#if`, but any future module that forgets that guard would leak its type into every edition.

### PostBuild — the DLL that must travel with the .exe

`GPN600-001-Testtool.csproj:61-63` runs a PostBuild `copy` that puts `Lib\NidecLib.dll` and `Lib\NIDECLIB_CONFIG.INI` next to the built `.exe` (`$(TargetDir)`, e.g. `bin\Debug\net48\`). **Without these two files the .exe crashes at startup with `DllNotFoundException`** — the P/Invoke resolves `NidecLib.dll` by bare name (`NidecLibWrapper.cs:13`) and `ConnectDevice` reads the INI. `Lib/NidecLib.h` is reference-only (not compiled).

---

## 5. Real modules vs `StubModule`

There are **14 modules in `InternalFull`: 7 real + 7 stub.** "Real" means a dedicated `*Module.cs` class with wired device logic; "stub" means an instance of the generic `StubModule` with disabled placeholder buttons and no wire logic.

### 5.1 The 7 real modules (tab/registration order)

| # | Module | File | Backing logic | HW status |
|---|---|---|---|---|
| 1 | `KmInjectionModule` | `Modules/KmInjection/KmInjectionModule.cs` | `DeviceManager.InjectMasterKeyAsync` (CGʹ, §6.2) | **HW-VERIFIED** |
| 2 | `DukptIpekModule` | `Modules/DukptIpek/DukptIpekModule.cs` | `DeviceManager.InjectDukptIpekAsync` (`Cna`) | **DISPROVEN** — HW-tested 2026-06-24, both byte formats returned error; spec cross-check shows `Cna` is **not a GPN600 command**. Real path is -03 §10 (TR-31/34), not yet available. |
| 3 | `DeviceAuthModule` | `Modules/DeviceAuth/DeviceAuthModule.cs` | `DeviceManager.ExecuteAuthenticationSequenceAsync` (CGQ→CGR→CG7→CG8) | **HW-VERIFIED** |
| 4 | `PinBlockAesModule` | `Modules/PinBlockAes/PinBlockAesModule.cs` | `DeviceManager` PIN-key load / capture / encrypt / decrypt (§8.1, `CpB`, ISO 9564 Format 4) | **HW-VERIFIED** (end-to-end, 2026-06-23) |
| 5 | `OfflinePinModule` | `Modules/OfflinePin/OfflinePinModule.cs` | `Services/PinService.ExecuteOfflinePinTestAsync` (EMV-L2 §8.17.12) | **IMPLEMENTED — AWAITING-HW / BLOCKED** at EnterPIN (Cp0)=error 03 (suspected PIN-screen subsystem inactive on eval unit) |
| 6 | `PinOpsModule` | `Modules/PinOps/PinOpsModule.cs` | `DeviceManager.ExecuteCommand` directly; spec-bound `CommandCatalog` (Cp0/Cp1/Cp2/Cp3, -01 §8.18) | **IMPLEMENTED — AWAITING-HW** (tab not separately exercised) |
| 7 | `RawCommandModule` | `Modules/RawCommand/RawCommandModule.cs` | `DeviceManager.ExecuteCommand` directly; free-form hex. `InternalFull`-only diagnostic | **IMPLEMENTED — AWAITING-HW** (transport primitive proven by every module above) |

> Registration order in `ModuleRegistry.cs` places DUKPT IPEK second (right under Master Key), which is why the table order differs from the `.csproj` symbol order.

### 5.2 The 7 `StubModule` placeholder tabs

No dedicated class — the same generic `StubModule` type each time, registered in `ModuleRegistry.cs:40-77`. All are **STUB** (disabled buttons, no bytes bound).

| Registered as | ModuleId | Spec reference | Gate symbol |
|---|---|---|---|
| Kt Load | `KtLoad` | ASL-NP-37625-03 §3.1 (Load Temporary Key) | `MODULE_KTLOAD` |
| EMV L2 | `EmvL2` | ASL-NP-37625-01 §8.17 (Action Analysis / Get EMV Tag) | `MODULE_EMVL2` |
| Mag / IC | `MagIc` | ASL-NP-37625-01 §8.4 / §8.7 / §8.9 | `MODULE_MAGIC` |
| EMV TAG Encrypt | `EmvTag` | ASL-NP-37625-03 §8.2 | `MODULE_EMVTAG` |
| Online PIN | `OnlinePin` | ASL-NP-37625-01 §8.18 (online) | `MODULE_ONLINEPIN` |
| Encrypted Track | `EncryptedTrack` | ASL-NP-37625-03 §11.1 / §11.2 | `MODULE_ENCTRACK` |
| Fuzzing | `Fuzzing` | ASL-NP-37625-01 §3 (logical level) | `MODULE_FUZZING` |

> **Careful:** the "EMV L2" and "Mag / IC" stubs do **not** mean those areas are entirely unimplemented. The *offline-PIN slice* of §8.17 is implemented in `OfflinePinModule`, and the mag-swipe primitives (C90/C22/C9A + the `CW0 99` hold timer) are implemented and HW-proven **inside `DeviceManager.CapturePanAsync`** as used by the §8.1 flow. The stubs are the *remaining* pieces (Action Analysis, Get EMV Tag Info, a general-purpose Mag/IC tab), not the whole area.

---

## 6. Code map

```
GPN600-001-Testtool/
├── GPN600-001-Testtool.csproj      # Edition PropertyGroups + MODULE_* DefineConstants; PostBuild DLL copy
├── GPN600-001-Testtool.sln         # single-project solution (VS2022)
├── App.xaml(.cs)                   # WPF application entry (theme resources)
├── Views/
│   ├── MainWindow.xaml             # SHARED CHROME ONLY: menu, connect bar, empty <TabControl>, Activity Log grid, status bar
│   ├── MainWindow.xaml.cs (307 ln) # Creates DeviceManager, wires events, InitializeModules() builds ModuleHost + tabs; Connect/Disconnect/Cancel; log grid. Zero feature/crypto logic
│   └── AlertWindow.xaml(.cs)       # Non-modal operator prompt (swipe / PIN); used via IModuleHost.ShowBlockingPrompt + MainWindow swipe events
├── Modules/                        # (ENTIRELY UNTRACKED — see §0.1)
│   ├── ITestModule.cs              # module contract (tab)
│   ├── IModuleHost.cs              # narrow host surface handed to each module
│   ├── IReadOnlyKeyState.cs        # read-only key-presence flags (impl by DeviceManager)
│   ├── ModuleRegistry.cs           # #if MODULE_* gated list; registration order = tab order
│   ├── ModuleHost.cs               # concrete IModuleHost (delegates to chrome + DeviceManager)
│   ├── ModuleUi.cs                 # code-only WPF builder helpers (no per-module .xaml)
│   ├── CommandCatalog.cs           # ordered CommandDescriptor list (real only in PinOps + all stubs)
│   ├── CommandDescriptor.cs        # one command's metadata; BuildBytes null = unbound (disabled)
│   ├── StubModule.cs               # generic disabled-button placeholder; always compiled; used 7x
│   ├── KmInjection/KmInjectionModule.cs      # REAL — Km injection (§6.2)
│   ├── DeviceAuth/DeviceAuthModule.cs        # REAL — device auth (CGQ→CGR→CG7→CG8)
│   ├── PinBlockAes/PinBlockAesModule.cs      # REAL — AES PIN block (§8.1, CpB)
│   ├── OfflinePin/OfflinePinModule.cs        # REAL — offline PIN via PinService (§8.17.12)
│   ├── PinOps/PinOpsModule.cs                # REAL — §8.18 Cp0/Cp1/Cp2/Cp3, spec-bound bytes
│   ├── DukptIpek/DukptIpekModule.cs          # REAL but DISPROVEN — Cna IPEK inject
│   └── RawCommand/RawCommandModule.cs        # REAL — arbitrary-hex diagnostic (InternalFull only)
├── Models/
│   ├── Device/
│   │   ├── DeviceManager.cs (~1537 ln)  # orchestration; ExecuteCommand primitive (:1402); key state; impl IReadOnlyKeyState; Gpn600UsbPid="1105" (:18)
│   │   ├── DeviceInfo.cs                 # connected-device metadata (PID, serial, port, connect time)
│   │   └── DeviceOperationResults.cs     # DeviceConnectionResult / DeviceOperationResult / DeviceCommandResult
│   ├── Communication/
│   │   └── NidecLibWrapper.cs (~233 ln) # all P/Invoke DllImports + error-code catalog + hex helpers; NIDEC_LIB_DLL="NidecLib.dll" (:13)
│   ├── Cryptography/
│   │   ├── Aes128Crypto.cs               # AES-128 primitives + hex validate/convert
│   │   └── Tr31Aes128Crypto.cs           # TR-31 AES-128 key-block wrap/unwrap
│   ├── Data/
│   │   ├── CapkConfig.cs                 # CAPK (RID/Index/Exponent/Hash/Modulus) for PinService/OfflinePin
│   │   ├── PinTestResult.cs              # result DTO for the offline-PIN flow
│   │   └── ApplicationInfo.cs            # parsed EMV application-selection data (from CnB)
│   └── Logging/
│       ├── LogEntry.cs                   # bound to the Activity Log DataGrid
│       └── LogLevel.cs                   # log-level enum
├── Services/
│   └── PinService.cs (~715 ln)          # EMV-L2 offline-PIN orchestration (Cn0→Cn6→CnZ→CnA→CnB→CnC→CnQ→Cp00→Cp1 poll→CnF; Cn6 sets date/time, PinService.cs:146-161); ctor-injected DeviceManager; instantiated by OfflinePinModule
├── Lib/
│   ├── NidecLib.dll                     # vendor USB library (copied next to .exe by PostBuild — required at runtime)
│   ├── NidecLib.h                        # C header, reference-only (not compiled)
│   └── NIDECLIB_CONFIG.INI               # [USB] CommandToCommandInterval=5; read by ConnectDevice
├── Properties/AssemblyInfo.cs           # manual assembly attributes (SDK auto-gen disabled for net48 — see .csproj:19-22)
├── Resources/                           # AppIcon.ico + bundled Inter font (embedded <Resource>)
├── ASL-NP-37625-03_PreD.docx            # Security spec (source of truth; not fully converted to markdown)
└── docs/                                # design docs, converted -01 spec, this handover set
```

### Layer responsibilities at a glance

| Directory / file | Responsibility |
|---|---|
| `Views/` | Shared chrome only (window, menu, connect bar, log grid, status bar, alert prompts). No feature logic. |
| `Modules/` (framework) | Contracts (`ITestModule` / `IModuleHost` / `IReadOnlyKeyState`), build-time registry, host bridge, UI helpers, declarative command catalog. |
| `Modules/<Feature>/*Module.cs` | One feature = one build-gated tab. Real modules wire to `DeviceManager` / `PinService`; stubs render disabled placeholders. |
| `Models/Device/` | Device orchestration + the single `ExecuteCommand` transport chokepoint + key state. |
| `Models/Communication/` | P/Invoke boundary to `NidecLib.dll` + error/hex helpers. |
| `Models/Cryptography/` | Protocol-pure AES-128 and TR-31 crypto (portable verbatim from the sister MPT200 tool). |
| `Models/Data/`, `Models/Logging/` | DTOs and log/enum types. |
| `Services/` | `PinService` — the one multi-command EMV-L2 flow that lives outside `DeviceManager`. |
| `Lib/` | Vendor DLL + header + INI. The DLL and INI must be deployed next to the `.exe`. |

---

## 7. Quick orientation for the new owner

1. **Commit the working tree first** — the whole `Modules/` framework is untracked (§0.1).
2. **To add a feature:** create `Modules/<Feature>/<Feature>Module.cs` implementing `ITestModule`, wrap its body in `#if MODULE_<X>`, register it in `ModuleRegistry.cs` (also `#if`-guarded, at the position you want its tab), and add `MODULE_<X>` to the relevant edition(s) in the `.csproj`. Build the tab UI with `ModuleUi` helpers; reach hardware only through `IModuleHost.Device`.
3. **To add a "coming soon" tab:** just register a `new StubModule(...)` in `ModuleRegistry.cs` under a new `MODULE_<X>` symbol — no new class needed.
4. **The single transport chokepoint** is `DeviceManager.ExecuteCommand` (`:1402`). Every wire byte goes through it and is logged SEND/RECV. Start debugging there.
5. **`NidecLib.dll` + `NIDECLIB_CONFIG.INI` must sit next to the `.exe`** or it crashes at startup — PostBuild handles this for normal builds.
