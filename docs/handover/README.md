# GPN600-001 Test Tool — Handover Package (Start Here)

Welcome. You are taking over development of the **NIDEC GPN600-001 ICCR security test tool**. This folder is your onboarding path. Read this page fully, then follow the reading map below. It assumes strong C#/.NET but **zero** prior knowledge of this tool or the NIDEC `ASL-NP-37625` specifications.

> **Survey date:** 2026-07-22 — this package describes the current working tree.

## What is this tool?

A Windows desktop application (WPF, C#, .NET Framework 4.8) that validates the security-command behavior of the **GPN600-001 ICCR** (IC Card Reader). The GPN600-001 is an i.MX8MM Android-based payment device, but **Android is not in the security path**: the tool talks from the host PC directly to a separate **Security CPU** inside the device over a vendor USB endpoint, using the vendor `NidecLib.dll` via P/Invoke. Through that channel it drives the spec's security sequences — master-key injection, mutual device authentication, PIN-block encryption/decryption, offline PIN (EMV Level 2), and (partially) DUKPT and magnetic/IC operations — logging every command/response byte pair for verification.

```mermaid
flowchart LR
    A[This tool<br/>Windows PC] -->|P/Invoke| B[NidecLib.dll]
    B -->|vendor USB endpoint| C[Security CPU<br/>inside GPN600-001]
    D[Android / i.MX8MM app CPU] -.->|NOT in the security path| C
```

> ### Current state at a glance (read this before anything else)
>
> - The **`Modules/` modular refactor is the LIVE architecture** — a 3-layer design (shared chrome → `Modules/ITestModule` framework → reused `Models`/`Services` core) with build-time **Edition** gating of features. Everything in the reading map below describes this architecture.
> - **But it is currently UNCOMMITTED in the working tree.** The entire `Modules/` folder is untracked, and `Views/MainWindow.xaml(.cs)`, `Models/Device/DeviceManager.cs`, and `Services/PinService.cs` have large uncommitted modifications. Treat every claim in these docs as **"current working tree," not "current HEAD."**
> - The **last released version is v1.1.1** (HEAD commit `1d5ca64`), which is the **pre-refactor flat, tab-per-feature architecture**. Releases here are marked by commit-message prefix (`[v1.1.1] …`), not by git tags — there are no git tags in this repo. So the shipped binary and the code you will actually work in differ by one big uncommitted change set.
> - **How to obtain this code:** because the refactor is uncommitted, a fresh `git clone` gives you only `HEAD` — the old flat v1.1.1 architecture — which will **not** match these docs. You must receive the actual working-tree folder as part of the handover (machine/folder transfer), not by cloning. See `03-build-and-run.md` §1.
> - Consequence: **commit the refactor early** (after you understand it), and be aware that several older docs still describe the flat v1.1.1 architecture and are stale — see `02-status.md` and `04-remaining-work.md` for the specific stale files.

## Read in this order

| # | Document | What it tells you |
|---|----------|-------------------|
| 1 | [01-architecture.md](01-architecture.md) | The 3-layer design, the `Modules/` framework, the module → `DeviceManager` → `NidecLibWrapper` → `NidecLib.dll` call path, and the full code map. |
| 2 | [02-status.md](02-status.md) | Per-feature reality check: what is **HW-verified**, **implemented-awaiting-HW**, **stub**, **pending**, or **disproven** — plus known blockers. |
| 3 | [03-build-and-run.md](03-build-and-run.md) | How to build (MSBuild, not `dotnet`), the **Edition**-gated builds, the `NidecLib.dll` PostBuild copy, how to run against hardware, and environment gotchas. |
| 4 | [04-remaining-work.md](04-remaining-work.md) | What is left: the task backlog, open discrepancies, and the specs/materials you are still blocked on. |

## Deeper existing documentation

These already exist under `docs/` and go beyond the handover summary. Note the language and staleness caveats.

| Resource | Language | Use it for |
|----------|----------|------------|
| [`docs/index.md`](../index.md) | English | The original docs landing page. **Partly stale** — its status table and directory diagram predate the `Modules/` refactor. |
| [`docs/spec/ASL-NP-37625-01/INDEX.md`](../spec/ASL-NP-37625-01/INDEX.md) | English | The **interface / command spec** (Rev B draft), converted to markdown (42+ files, 76 QA-verified tables). Byte-format source of truth for framing, EMV L2 (§8.17), PIN ops (§8.18), mag/IC, and error codes. |
| [`docs/development/gpn600-unified-testtool-plan.md`](../development/gpn600-unified-testtool-plan.md) | Japanese | The **exhaustive design record** for the Modules/Edition refactor — the one doc that *correctly* describes the current architecture. Deepest reference when the summaries are not enough. |
| [`docs/system/`](../system/) | English | Component-level reference (`overview.md` + per-component docs for DeviceManager, NidecLibWrapper, crypto, PinService). Method-level content is accurate; `overview.md`'s diagram omits the `Modules/` layer. |
| [`docs/api/`](../api/) | Mixed JP/EN | Method-level API contracts for `DeviceManager` / `PinService` / `NidecLibWrapper` (16 files). Accurate at the method level; some `(file.cs:NN)` citations have drifted. |
| [`docs/flowcharts/`](../flowcharts/) | Mixed JP/EN | Per-API Mermaid flowcharts (overview + use-case files across 16 API folders). Accurate at the method level; silent about the new `Modules/` UI wiring. |

> **Second spec — not in this repo.** The command spec above (`ASL-NP-37625-01`) is only half the story. The **security spec `ASL-NP-37625-03`** (key exchange §6, device auth §7, AES PIN block §8.1, DUKPT/TR-31/TR-34 §10–§11) is the source of truth for the crypto, and exists **only as the Word file `ASL-NP-37625-03_PreD.docx` at the project root** (not fully converted to markdown, managed separately). You will need it for anything crypto-related. Do not conflate the two specs.

## Glossary

Minimum vocabulary to read the rest of the package. Details are in `01-architecture.md` and the specs.

| Term | Meaning |
|------|---------|
| **ICCR** | IC Card Reader — the product class. Here, the NIDEC **GPN600-001** unit under test. |
| **Security CPU** | A separate processor inside the device that runs all security commands. The tool talks to it over a vendor USB endpoint; the device's Android/app CPU is **not** involved. |
| **Km** | Master Key. Injected once per virgin device (`CGʹ`, security spec §6.2); the root of the key ladder. |
| **Ke** | Session/encryption key derived from Km during device authentication and retained for the session. |
| **Kwa** | Key-wrap key on the **authentication** path (ladder `Km → Ke → Kwa`). |
| **Kwp** | Key-wrap key on the **PIN** path (ladder `Km → Ke → Kwp`). The tool generates a random Kwp and remembers it to perform the later host-side PIN-block decrypt. |
| **TR-31** | ANSI key-block format used to wrap keys for exchange (here, AES-128). Governs how Km and PIN keys are transported. |
| **CGQ / CGR / CG7 / CG8** | The four-command **mutual device-authentication** sequence (security spec §6.4/6.5/7.1/7.2). Success is confirmed by an `RndDt_B` match. *(Safety: three consecutive CG8 failures erase Km on the device, and the whole sequence must finish within 1 minute.)* |
| **Cp0 / Cp1** | PIN-operation commands. `Cp0` opens the device PINPAD for PIN entry; `Cp1` polls for each keystroke (`0x20` = a masked digit, `0x18` = Enter). |
| **EMV L2** | EMV **Level 2** kernel / contact-card transaction processing (command spec §8.17), the context for offline PIN verification. |
| **DUKPT** | Derived Unique Key Per Transaction — a key-management scheme. Backs the "Get PIN Block" path (ISO 9564 **Format 0**, command spec §8.18) and encrypted-track data — **distinct** from the AES/Kwp PIN block (ISO 9564 **Format 4**, security spec §8.1). Mostly unimplemented here. |
| **Edition** | A build-time MSBuild property (`-p:Edition=…`) that sets `MODULE_*` compile constants, deciding which feature modules are compiled into the binary. Editions: `InternalFull` (default, all 14 modules), `PCILabSecurity`, `CustomerSubset`, `Factory`. Excluded modules are physically absent from the build, not just hidden. |
