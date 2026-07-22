# 02 — Progress Dashboard

Status snapshot of the **NIDEC GPN600-001 ICCR Security Test Tool** for the incoming maintainer. Survey date: **2026-07-22**.

This page tells you, feature by feature, *what actually works on hardware* versus *what is only code* versus *what is an empty placeholder*. Read it before you trust any other status text in the repo — several older docs (`docs/index.md`, `.claude/CLAUDE.md`, `docs/internal-design/`, `docs/sequences/`) are stale and describe a pre-refactor architecture or an outdated feature list.

---

## 0. Read this first: the working tree is UNCOMMITTED

**Everything described below as "implemented" exists only in the local working tree. None of it is committed.** The last commit (`8ca12d7`, "Enable Encrypt/Decrypt PIN Block buttons") predates the current module-based architecture entirely.

Verified via `git status`:

| Path | Git state | Meaning |
|---|---|---|
| `Modules/` (framework + all 14 module classes, ~1,350 lines) | **untracked** (`??`) | The entire current architecture is not in any commit |
| `Views/MainWindow.xaml.cs`, `Views/MainWindow.xaml` | modified (`M`) | Rewritten to shared chrome only (large net deletions vs HEAD) |
| `Models/Device/DeviceManager.cs`, `Services/PinService.cs` | modified (`M`) | Extended in place, not rewritten |
| `docs/decisions/ADR-001..003`, `docs/system/components/{dukpt-crypto, dukpt-injection-service, rsa-crypto-manager, tr31-key-block}.md` | deleted (`D`) | MPT200-derived docs removed |
| `docs/api/`, `docs/flowcharts/`, `docs/sequences/`, `docs/spec/`, `docs/internal-design/` | untracked (`??`) | Generated docs not yet committed |

**Practical consequence for the successor:** do a proper review and an initial commit before making changes. A `git checkout .` or a bad merge would erase the entire tool. Treat every claim on this page as "current working tree", not "current HEAD".

---

## 1. Status legend

| State | Meaning |
|---|---|
| **HW-VERIFIED** | Proven working end-to-end on the physical GPN600-001 device |
| **IMPLEMENTED-AWAITING-HW** | Code complete and spec-verified, but not yet successfully run on hardware (or blocked on a hardware/FW limitation) |
| **DISPROVEN** | Implemented and then HW-tested — and shown to be **wrong** (kept as an explicit state so nobody re-tries it thinking it "just needs a HW run") |
| **STUB** | A generic `StubModule` placeholder tab: disabled buttons, no wire logic. Renders in the UI but does nothing |
| **PENDING** | Blocked on missing spec material or reference data |
| **FUTURE** | Planned, not started |

> The spec calls out an extra distinction the code respects: two different PIN-block mechanisms that must **never** be conflated —
> AES / TR-31-Kwp / ISO 9564 **Format 4** (security spec **-03 §8.1**, command `CpB`, **HW-VERIFIED**) versus
> DUKPT / ISO 9564 **Format 0** "Get PIN Block" (interface spec **-01 §8.18**, command `Cp2`, **bytes are bound in `PinOpsModule` (`PinOpsModule.cs:33,52`) but the feature is blocked on the disproven DUKPT/IPEK chain** — see Blocker #3).

---

## 2. Master status table

Covers every feature/module in the tool. Spec refs point at either **-03** (security spec, `ASL-NP-37625-03_PreD.docx`, not fully converted) or **-01** (interface/command spec, converted under `docs/spec/ASL-NP-37625-01/`).

### 2.1 Shared chrome (not a gated module)

| Feature | Spec ref | State | Evidence |
|---|---|---|---|
| USB connect / disconnect | -01 §3 / §10 | **HW-VERIFIED** | PID `1105`, VID `077A` confirmed on hardware (`DeviceManager.cs:18` `Gpn600UsbPid = "1105"`) |
| `C0@2` vendor init on connect | -01 §10 | **HW-VERIFIED** | Sent automatically on connect; positive response observed |

### 2.2 Real, feature-specific modules (7)

| Feature (module) | Spec ref | State | Evidence |
|---|---|---|---|
| Master Key (Km) injection — `KmInjectionModule` | -03 §6.2 (`CGʹ`) | **HW-VERIFIED** | One-shot on virgin units, idempotent no-op afterward. TR-31 AES-128 key block |
| Device Authentication — `DeviceAuthModule` | -03 §6.4/§6.5/§7.1/§7.2 | **HW-VERIFIED** | Full mutual-auth round-trip `CGQ→CGR→CG7→CG8` confirmed (RndDt_B match); `Ke` retained |
| PIN Block AES (§8.1) — `PinBlockAesModule` | -03 §8.1 (`CpB`, ISO 9564 Fmt 4) | **HW-VERIFIED** | Full single-button flow verified end-to-end 2026-06-23. See §3 |
| Offline PIN / EMV-L2 — `OfflinePinModule` (wraps `Services/PinService.cs`) | -01 §8.17.12 OfflinePINVerify | **IMPLEMENTED-AWAITING-HW** (blocked) | Verified against spec through `Cn0→Cn6→CnZ→CnA→CnB→CnC→CnQ` (`Cn6` sets date/time, `PinService.cs:146-161`); **blocked at `Cp0` EnterPIN → error 03**. See Blocker #1 |
| PIN Operation §8.18 — `PinOpsModule` (`Cp0/Cp1/Cp2/Cp3`) | -01 §8.18 | **IMPLEMENTED-AWAITING-HW** | Spec-bound bytes (discrepancies D1–D7 fixed here). `Cp0/Cp1` bytes proven via the §8.1 flow, but the PinOps tab itself has not been separately exercised on HW. `Cp2` effectively blocked (needs DUKPT IPEK, which is disproven) |
| DUKPT IPEK injection — `DukptIpekModule` (`Cna`) | -03 §10.1 | **DISPROVEN → PENDING** | `Cna` HW-tested 2026-06-24 in both byte formats → both returned `Nna04`. Spec cross-check: **`Cna` is not a defined GPN600 command**. Real path is -03 §10 (TR-31/TR-34), spec not yet available. See Blocker #3 |
| Raw Command (diagnostic) — `RawCommandModule` | — (framework diagnostic) | **IMPLEMENTED-AWAITING-HW** | `InternalFull` edition only. Sends arbitrary hex via `DeviceManager.ExecuteCommand` (transport primitive is HW-proven by every module above); the tab itself not separately logged on HW |

### 2.3 Placeholder modules (7 `StubModule` instances — disabled buttons, no wire logic)

| Feature (module) | Spec ref | State | Notes |
|---|---|---|---|
| Kt Load (temporary key / RSA) | -03 §3.1 | **STUB → PENDING** | Frame only (`BindStart/ExchangeAuth/BindExecute/KeyTransport`). Blocked on -03 §3.1 bytes; `RsaCryptoManager` not ported from MPT200 |
| Full EMV L2 (Action Analysis, Get EMV Tag) | -01 §8.17.5/6/10 (`CnD/CnE/CnP`) | **STUB** | Offline-PIN subset of §8.17 is separately done in `OfflinePinModule`; only Action Analysis + Get-EMV-Tag are stub |
| Mag read + IC control | -01 §8.4/§8.7/§8.9 | **STUB** | See caveat below. No dedicated Mag Read / IC power tab exists |
| EMV TAG Encrypt | -03 §8.2 | **STUB → PENDING** | Awaiting -03 §8.2 detail (Kwi loading + tag selection) |
| Online PIN | -01 §8.18 (online) | **STUB / FUTURE** | Deferred per project scope; framed for completeness |
| Encrypted Track (DUKPT) | -03 §11.1/§11.2 | **STUB / FUTURE** | Needs `DukptCrypto` port + DUKPT decrypt from -03 (not available) |
| Fuzzing (logical level) | -01 §3 | **STUB / FUTURE** | Frame lists targets (LEN mutation, R-ID toggle, DLE/EOT injection, undefined cm/pm sweep); engine to be ported from `MPT200FuzzingTool` |

> **Mag-read caveat (important):** although Mag/IC is a stub *as a tab*, the mag-swipe primitives **are** implemented and HW-proven — but only *inside* `DeviceManager.CapturePanAsync()` as used by the §8.1 PIN-Block flow: C90 enable = `43 39 30`, C22 Track2 poll = `43 32 32`, C9A disable = `43 39 41`, plus the `CW0 99` hold timer (§8.11). There is simply no general-purpose Mag Read tab. Plain-text C22 read is eval-FW-only; the production path is §8.17.9 Magnetic Data Notification (unimplemented).

### 2.4 Maturity at a glance (InternalFull edition = 14 modules)

7 real modules + 7 stub modules. Of the 7 real modules: 3 HW-verified, 3 awaiting HW, 1 disproven.

```mermaid
pie showData title InternalFull modules by state (14 total)
    "HW-VERIFIED (real)" : 3
    "AWAITING-HW (real)" : 3
    "DISPROVEN (real)" : 1
    "STUB / FUTURE" : 7
```

Editions ship narrower module sets (all gated by `#if MODULE_*` compile constants in `GPN600-001-Testtool.csproj`, so excluded modules are physically absent from the binary):

| Edition | Modules included |
|---|---|
| `InternalFull` (default) | All 14 (7 real + 7 stub, incl. internal-only Raw Command) |
| `PCILabSecurity` | 8 — Km/Auth/PinBlock/OfflinePin/PinOps (real) + EmvL2/MagIc/EmvTag (stub) |
| `CustomerSubset` (external) | 4, all real — Km/Auth/PinBlock/OfflinePin |
| `Factory` | 4 — Km/Auth (real) + KtLoad (stub) + Dukpt (real DukptIpekModule) |

---

## 3. Verified on hardware

These flows have been confirmed working on the physical GPN600-001. This is the mature, trustworthy core of the tool.

### 3.1 Connection + device init
- USB connect on **PID `1105` / VID `077A`** (device must be on **Port 2** of the GPN600-001 — below OTG/Port 1, above Ethernet).
- Vendor init `C0@2` is sent automatically on connect; positive response observed.

### 3.2 Master Key (Km) injection — -03 §6.2
- Command `CGʹ` with a TR-31 AES-128 key block. **One-shot** on a virgin device; subsequent calls are idempotent no-ops (a negative response here is expected on an already-provisioned unit).

### 3.3 Device Authentication — -03 §6.4/§6.5/§7.1/§7.2
- Full mutual-auth round-trip **`CGQ → CGR → CG7 → CG8`**, confirmed by the `RndDt_B` match. Session key `Ke` is retained for subsequent operations.
- **HW-CRITICAL safety facts:** three consecutive `CG8` failures **erase `Km` on the device** (destructive, requires re-injection). The whole `CGQ→CGR→CG7→CG8` sequence must complete **within 1 minute** of the first `CGQ`.

### 3.4 PIN Block AES (§8.1) — -03 §8.1, command `CpB`
Full single-button flow verified end-to-end 2026-06-23 (user confirmed "正常に動作しました"). Wire sequence:

```
CGS → CGT            Load PIN keys: CGS (C 47H 53H) loads Ke; CGT (C 47H 54H) loads Kwp.
                     The TOOL generates the random Kwp and remembers it for host-side decrypt.
C90 → CW0 99 → C22   Capture PAN: enable mag reader, apply CW0 99 hold timer (§8.11), poll C22 until swipe.
Cp0 → Cp1 (poll)     Capture PIN: open PINPAD, poll Cp1 until Enter (digits report 0x20, Enter = 0x18).
CpB                  Encrypt PIN Block: device returns 16-byte AES(Kwp, ISO 9564 Format 4 block).
host decrypt         Operator types PAN manually; host does the Format-4 reverse and logs plaintext.
```

Two hardware-driven fixes were required to close this flow:
1. **`Cp1` transient-negative handling** — a `Np102` from `Cp1` means "no key yet, keep polling", **not** failure. Treating it as failure aborted the flow prematurely.
2. **`CW0 99` hold timer after `C90`** — the default ~5 s mag-data timeout was expiring the PAN on the device before the (>5 s) PIN entry completed. `CW0 99` holds it.

**Single-use per cycle:** `CpB` clears PIN, PAN, and Kwp on the device after encrypting. Each test run must re-do Load PIN Keys → Capture PIN → Capture PAN → Encrypt.

**Why the operator types the PAN manually:** the device is the only party that ever sees the swiped PAN (it is masked from the host, which only learns that a swipe succeeded). Host-side decrypt is structurally impossible without a manually supplied PAN.

> This supersedes the stale "Implemented, awaiting hardware test" text still present in `docs/index.md`.

---

## 4. Known blockers / open issues

| # | Blocker | Nature | Status |
|---|---|---|---|
| 1 | **Offline PIN — `Cp0` EnterPIN returns error 03** | Hardware/FW, **not** a software defect | Open, with FW engineer |
| 2 | **Mag swipe (standalone) blocked** | Hardware/FW | Open, FW analyzing |
| 3 | **DUKPT crypto / IPEK injection / TR-34** | Missing spec + reference material | Pending |
| 4 | **Stub modules not yet wired** | Not started (no bytes bound) | See §2.3 |

**Blocker #1 — Offline PIN `Cp0` error 03.** The EMV-L2 offline-PIN flow verifies correct up to `CnQ` (the PIN-required flag reads correctly), then `Cp0` (EnterPIN) returns **error 03** ("command to hardware that does not exist"). Root-cause analysis (2026-06-16): the command bytes are verified correct on three independent axes and the flow position matches spec Fig.8-1 — this is a hardware/FW limitation on the eval unit (the PIN-entry screen/keypad subsystem appears inactive), not a code bug. Open question to the FW engineer: whether a §8.19 Screen Control precondition is required before `Cp0`. **No FW resolution has been logged since "already analyzing."**

**Blocker #2 — Mag swipe (independent of PIN Block) blocked.** Bare `CapturePanAsync` swipes *outside* the full §8.1 flow returned only `N2220`/`N2221` (buffer empty / no start sentinel) or an empty positive `P2203` (no track data). Suspected bad mag head on the test unit; logs sent to FW. Note the swipe **does** work inside the full §8.1 flow once `CW0 99` was added (see §3.4), so this blocks only a *standalone* general Mag Read capability.

**Blocker #3 — DUKPT crypto / TR-34, pending spec.** The wired `Cna` IPEK command is **disproven** (not a GPN600 command — see §2.2). The real IPEK-injection path is **-03 §10 (TR-31/TR-34)**, whose byte-level detail is not yet available. DUKPT PIN-block decrypt (`Cp2`, ISO 9564 Format 0) and encrypted-track decrypt (§11) are all gated on the same missing -03 §10 material. A `G:` network drive holding reference DUKPT/ICM330 scripts is also reported **inaccessible** (unresolved risk).

**Blocker #4 — Stub modules.** The 7 `StubModule` tabs in §2.3 render disabled buttons only. Kt Load, EMV TAG Encrypt, Encrypted Track, and Full EMV L2 need byte detail (mostly from -03) and/or ported crypto (`RsaCryptoManager`, `DukptCrypto`) and the fuzzing engine from the sister MPT200 tool — none of which are ported into this repo (and their MPT200-derived design docs were removed in the current working-tree change).

---

## 5. Spec-vs-code discrepancy resolutions (D1–D12)

D1–D12 came from a code-vs-**-01**-spec review (2026-06-03). They fall into two groups.

| Group | State | Resolution |
|---|---|---|
| **D1–D7** | **FIXED** | Applied in `PinOpsModule` and related code: `Cp2`/`Cp3` added to PinOps; Enter-key restricted to `0x18`; the `CnQ` `0x03` interpretation removed; `CnZ` DF27/9F1E removed; `CnF0` bypass variant added |
| **D8, D9** | **OPEN** | Map to the still-stub **Full EMV L2** feature (`CnD`/`CnE`/`CnP` Action Analysis + Get EMV Tag) — §2.3 |
| **D10, D12** | **OPEN** | Map to the still-stub **Mag Read** feature; only partially mitigated *inside* the §8.1 flow's cancel path, not as a general capability — §2.3 |
| **D11** | **OPEN** | Plaintext mag read is **eval-FW-only**; the production path is §8.17.9 Magnetic Data Notification, which is unimplemented |

**Summary:** D1–D7 are resolved in code. D8–D12 remain open and are not standalone bugs — each one is blocked behind a feature that is still a stub (Full EMV L2 or Mag Read). They will close naturally when those stubs are implemented.

---

## 6. Cross-references

| For… | See |
|---|---|
| Architecture, module framework, code map | [`01-architecture.md`](01-architecture.md) |
| Build / run / edition-gated compilation | [`03-build-and-run.md`](03-build-and-run.md) |
| Docs inventory + which docs are stale | [`README.md`](README.md) ("Deeper existing documentation" table) and §0 above |
| Interface/command spec (byte formats) | `docs/spec/ASL-NP-37625-01/` (`INDEX.md`) |
| Security spec (keys, auth, AES, DUKPT, TR-31/34) | `ASL-NP-37625-03_PreD.docx` (project root; not fully converted) |

> **Stale-doc warning:** `.claude/CLAUDE.md` still lists DUKPT IPEK as "Implemented, awaiting hardware test" — that is wrong (it is **DISPROVEN**, Blocker #3). `docs/index.md` still lists PIN Block §8.1 as "awaiting hardware test" — that is wrong (it is **HW-VERIFIED**, §3.4). Trust this dashboard over those two.
