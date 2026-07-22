# GPN600-001 Test Tool - Documentation

> ## 👉 New here / taking over the project? Start with the Handover Package
>
> **[`docs/handover/README.md`](handover/README.md)** is the maintained entry point for the current (module-based) tool:
> [Architecture](handover/01-architecture.md) · [Status dashboard](handover/02-status.md) · [Build & run](handover/03-build-and-run.md) · [Remaining work](handover/04-remaining-work.md).
>
> The rest of *this* page is older reference material. **The status table below is stale** — trust [`handover/02-status.md`](handover/02-status.md) instead.

## Quick Links

| Document | Description |
|----------|-------------|
| [System Overview](system/overview.md) | What the system does |
| [Internal Design](internal-design/INDEX.md) | Internal design docs (class diagrams, API specs, flowcharts) |
| [Backlog](development/backlog.md) | What's planned & done |
| [Architecture Decisions](decisions/) | Why we made these choices |

## For New Developers

1. **Read the [Handover Package](handover/README.md) first** — it describes the current architecture, status, and how to build/run.
2. Then use [System Overview](system/overview.md) and [system/components/](system/components/) for component-level detail.
3. Check [Architecture Decisions](decisions/) for design rationale.

## Project Status

> **Moved.** The authoritative, per-feature status now lives in the handover package:
> **[`handover/02-status.md`](handover/02-status.md)**. The former table on this page was stale
> (e.g. it listed PIN Block §8.1 as "awaiting hardware test" when it is now **HW-VERIFIED**, and it
> predated the module-based architecture). A quick corrected snapshot:
>
> | Item | Status |
> |------|--------|
> | USB Connect / Disconnect · C0@2 init | HW-VERIFIED |
> | Master Key (Km) Injection · Device Authentication | HW-VERIFIED |
> | PIN Block Encryption (§8.1, AES/Format-4) | **HW-VERIFIED** (2026-06-23) |
> | Offline PIN Verify (EMV Level-2) | Implemented — **BLOCKED** on HW (Cp0 error 03) |
> | DUKPT IPEK injection (`Cna`) | **DISPROVEN** (not a GPN600 command — see status doc §4) |
> | EMV TAG (§8.2) · Mag/IC · Full EMV L2 · Fuzzing · DUKPT crypto | Stub / Pending |
>
> See [`handover/02-status.md`](handover/02-status.md) for the full dashboard, evidence, and blockers.

## Directory Structure

```
docs/
├── index.md                     # This file - Entry point
├── handover/                    # ★ START HERE - English handover package (current architecture)
│   ├── README.md                #   Entry point + reading map + glossary
│   ├── 01-architecture.md       #   Module framework, editions, code map
│   ├── 02-status.md             #   Per-feature status dashboard (authoritative)
│   ├── 03-build-and-run.md      #   Build editions, run, environment
│   └── 04-remaining-work.md     #   Roadmap / backlog / blockers
├── spec/ASL-NP-37625-01/        # Interface/command spec (converted to markdown) + INDEX.md
├── api/                         # Per-method API contracts (DeviceManager/PinService/NidecLibWrapper)
├── flowcharts/                  # Per-API Mermaid flowcharts (overview + use cases)
├── sequences/                   # Sequence diagrams for key flows
├── system/                      # [WHAT] Component reference (overview.md + components/)
├── decisions/                   # [WHY] Architecture Decision Records
├── internal-design/             # [HOW] Internal design docs
└── development/                 # Process: backlog.md + gpn600-unified-testtool-plan.md (JP design record)
```

## Contact

- Project: GPN600-001 Test Tool
- Purpose: Security command validation for GPN600-001 ICCR
- Spec: ASL-NP-37625-03 (Security CPU command spec)
