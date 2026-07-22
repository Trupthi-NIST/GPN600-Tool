# GPN600-001 Test Tool Internal Design Documents

Internal design documentation for the WPF tool that verifies the NIDEC GPN600-001 ICCR over USB. Explains how the code works, for maintainers. This is a separate document set from the external specification (`ASL-NP-37625-03` and others) — it covers the internal implementation.

## Document Inventory

| # | File | Content |
|---|---|---|
| 00 | [00_overview.md](00_overview.md) | Purpose, scope, dependencies, build settings |
| 01 | [01_glossary.md](01_glossary.md) | Domain terms (keys, commands, EMV terminology) |
| 02 | [02_architecture.md](02_architecture.md) | Component diagram, module responsibilities, layering |
| 06 | [06_known_issues.md](06_known_issues.md) | Open questions, technical debt, known inconsistencies |

Related: this tool also has a separate reference document tree ([../index.md](../index.md) → `system/`, `decisions/`, `development/`). This `internal-design/` set covers per-API detailed flows, while `system/` covers component overviews.

## API Documentation (by Subsystem)

### Connection (connection management)

| API | Spec | Flowchart | Sequence |
|---|---|---|---|
| connect-usb-device | [api](../api/connect-usb-device.md) | [flowcharts](../flowcharts/connect-usb-device/) | [seq](../sequences/connect-usb-device.md) |
| disconnect-device | [api](../api/disconnect-device.md) | [flowcharts](../flowcharts/disconnect-device/) | — |
| check-connection-status | [api](../api/check-connection-status.md) | [flowcharts](../flowcharts/check-connection-status/) | — |
| get-dll-version | [api](../api/get-dll-version.md) | [flowcharts](../flowcharts/get-dll-version/) | — |
| cancel-operation | [api](../api/cancel-operation.md) | [flowcharts](../flowcharts/cancel-operation/) | — |

### Key Management & Authentication (key management / authentication)

| API | Spec | Flowchart | Sequence |
|---|---|---|---|
| inject-master-key (CGʹ §6.2) | [api](../api/inject-master-key.md) | [flowcharts](../flowcharts/inject-master-key/) | — |
| execute-authentication-sequence (CGQ→CGR→CG7→CG8 §6.4-7.2) | [api](../api/execute-authentication-sequence.md) | [flowcharts](../flowcharts/execute-authentication-sequence/) | [seq](../sequences/execute-authentication-sequence.md) |

### PIN Block Encryption (§8.1)

| API | Spec | Flowchart | Sequence |
|---|---|---|---|
| load-pin-keys (CGS→CGT) | [api](../api/load-pin-keys.md) | [flowcharts](../flowcharts/load-pin-keys/) | — |
| capture-pin-entry (Cp0) | [api](../api/capture-pin-entry.md) | [flowcharts](../flowcharts/capture-pin-entry/) | — |
| read-pin-keystroke (Cp1) | [api](../api/read-pin-keystroke.md) | [flowcharts](../flowcharts/read-pin-keystroke/) | — |
| capture-pan (C90→C22) | [api](../api/capture-pan.md) | [flowcharts](../flowcharts/capture-pan/) | — |
| encrypt-pin-block (CpB) | [api](../api/encrypt-pin-block.md) | [flowcharts](../flowcharts/encrypt-pin-block/) | — |
| decrypt-pin-block (host ISO9564 fmt4) | [api](../api/decrypt-pin-block.md) | [flowcharts](../flowcharts/decrypt-pin-block/) | — |

### Offline PIN (EMV Level-2)

| API | Spec | Flowchart | Sequence |
|---|---|---|---|
| execute-offline-pin-test (Cn0→…→CnF) | [api](../api/execute-offline-pin-test.md) | [flowcharts](../flowcharts/execute-offline-pin-test/) | [seq](../sequences/execute-offline-pin-test.md) |
| execute-set-emv-config (CnC) | [api](../api/execute-set-emv-config.md) | [flowcharts](../flowcharts/execute-set-emv-config/) | — |

### Core (common foundation)

| API | Spec | Flowchart | Sequence |
|---|---|---|---|
| execute-command (P/Invoke primitive) | [api](../api/execute-command.md) | [flowcharts](../flowcharts/execute-command/) | — |

## Reading Guide

| Reader | Recommended Order |
|--------|-------------------|
| New team member | 00 overview → 01 glossary → 02 architecture → the API of interest |
| API bug fix | api/{target}.md → flowcharts/{api}/overview.md → the relevant uc_N/uc_eN |
| Debugging | flowcharts/{api}/overview.md → api/{api}.md → 06 known_issues |
| Architecture review | 02 architecture → 00 overview → ../system/components/ |

## Update Policy

When source code changes, update the affected design documents in the same session. For large-scale changes, use the `update` mode of the `source-analysis-doc` skill. `(file.cs:NN)` line-number citations go stale once the target file is edited, so review those citations after editing.
