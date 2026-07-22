# 04 — Remaining Work & Roadmap

> **Audience:** the engineer taking over GPN600-001 Test Tool development.
> **Purpose:** the actionable to-do list. What is left, what each item is blocked on, and the order to attack it in.
> **Survey date:** 2026-07-22.

Read [`README.md`](README.md) / [`01-architecture.md`](01-architecture.md) first for context. Two facts from those documents govern everything below and are repeated here because they change how you read this roadmap:

1. **The whole `Modules/` framework and the current 3-layer architecture live only in the local working tree — they are 100% uncommitted.** Your first task is almost certainly to review and commit that work, not to write new code.
2. **There are two separate specs.** Do not conflate them:
   - **ASL-NP-37625-03** ("PreD", security spec) — key exchange, device auth, AES PIN block, DUKPT key derivation, TR-31/TR-34, encrypted track. **Word doc only** (`ASL-NP-37625-03_PreD.docx` at project root); **not converted to markdown**; managed in a separate repo.
   - **ASL-NP-37625-01** ("Rev B draft", interface/command spec) — framing (§3), mag (§8.4/§8.7), IC control (§8.9), EMV L2 (§8.17), PIN ops (§8.18), error codes (§9). **Converted to markdown** under `docs/spec/ASL-NP-37625-01/`. This is your byte-format source of truth.

### Status legend

| Status | Meaning |
|---|---|
| **HW-VERIFIED** | Proven on the physical device. |
| **AWAITING-HW** | Implemented; not yet run (or not yet passed) on the device. |
| **STUB** | Generic `StubModule` placeholder — a visible tab with disabled "Awaiting binding" buttons and *no wire logic*. |
| **PENDING** | Blocked on a missing spec section or missing external material. |
| **FUTURE** | Planned, not started. |
| **DISPROVEN** | Implemented, then HW-tested and shown to be wrong. |

---

## 1. Task Backlog (from `Tasks.txt`)

This is the original salvaged backlog from the project root `Tasks.txt`, translated to an English table with the spec item numbers preserved. The **"State (Tasks.txt)"** column is the author's original marking; the **"Current reality (2026-07-22)"** column reconciles it with what is actually true today — several items have moved since `Tasks.txt` was written.

| # | Spec | Section | Item | State (Tasks.txt) | Current reality (2026-07-22) |
|---|---|---|---|---|---|
| 1 | -03 | §6 | Key Exchange with TR-31 Key Block Format | **DONE** | **HW-VERIFIED** (`KmInjectionModule`, CGʹ) |
| 2 | -03 | §7 | Device Authentication | **DONE** | **HW-VERIFIED** (`DeviceAuthModule`, CGQ→CGR→CG7→CG8) |
| 3 | -03 | §8 | AES Master / Session Encryption | open | **§8.1 PIN Block = HW-VERIFIED** (`PinBlockAesModule`, CpB). §8.2 EMV TAG (item mapped to EmvTag stub) still **STUB**. |
| 4 | -03 | §10.1 | DUKPT Key Injection with TR-31 Format | open | **PENDING** — real command is -03 §10 (unavailable). The wired `Cna` is **DISPROVEN** (see §4). |
| 5 | -03 | §11.1 | Encrypted Magnetic Track Data (DUKPT) | open | **STUB / FUTURE** (`EncryptedTrack`) — needs `DukptCrypto` port + -03 §11 decrypt. |
| 6 | -03 | §11.2 | Encrypted IC Track Equivalent Data (DUKPT) | open | **STUB / FUTURE** — same blocker as #5. |
| 7 | -01 | §8.17.12 | OfflinePINVerify | **IMPL — awaiting HW test** | **AWAITING-HW / BLOCKED** — `OfflinePinModule` verified against spec through CnQ, but **stops at EnterPIN (Cp0) → error 03**; FW/HW limitation on the eval unit, not a code defect (Blocker #1, §4). |
| 8 | -01 | §8.18 | PIN Operation command — "Get PIN Block" = **DUKPT + ISO 9564 Format 0** | open | **AWAITING-HW** — `PinOpsModule` sends Cp0/Cp1/Cp2/Cp3 bytes; **Cp2 (Get PIN Block DUKPT) effectively blocked** on the same missing DUKPT/EMV-L2 chain. |
| 9 | -03 | §3.1 | Load Temporary Key Commands (Kt) | open | **STUB** (`KtLoad`) — frame only; blocked on -03 §3.1 byte detail + `RsaCryptoManager` port. |
| 10 | -01 | §3 | Logical level (Fuzzing target) | open | **STUB / FUTURE** (`Fuzzing`) — engine to be ported from `MPT200FuzzingTool`. |
| 11 | -03 | §10.4 | DUKPT Key Injection with TR-34 | open | **PENDING** — blocked on -03 §10.4 + RSA/TR-34 ceremony detail (see §4). |

> **Trap to avoid (items #3 §8.1 vs #8 §8.18):** there are **two different PIN-block mechanisms**. The one that is *done* is AES / TR-31-Kwp / **ISO 9564 Format 4** (-03 §8.1, command `CpB`). The one in the backlog (#8) is DUKPT / **ISO 9564 Format 0** "Get PIN Block" (-01 §8.18, command `Cp2`). They are not the same feature — never treat #8 as "already done because §8.1 works".

---

## 2. Stub Modules Needing Real Byte Wiring

Seven tabs in the tool are `StubModule` instances: a visible header + spec reference + one **disabled** button per planned step ("— Awaiting binding / hardware"). They exist so the full test surface is navigable before each feature is built, but they contain **zero** device logic. Turning a stub into a real module means: give it a dedicated `*Module.cs`, build the command bytes, bind them (`BuildBytes != null`), parse the response, and HW-verify.

All seven are registered in `Modules/ModuleRegistry.cs:40-77`. The generic placeholder class is `Modules/StubModule.cs`.

### 2.1 Stub summary

| Tab (`ModuleId`) | Gate symbol | Spec ref | Planned steps (as coded in the registry) | Blocked on |
|---|---|---|---|---|
| Kt Load (`KtLoad`) | `MODULE_KTLOAD` | -03 §3.1 | BindStart → ExchangeAuth → BindExecute → KeyTransport | -03 §3.1 byte detail + `RsaCryptoManager` port |
| EMV L2 (`EmvL2`) | `MODULE_EMVL2` | -01 §8.17 | StoreTerminalCFG (CnZ) · StartPayment (CnA) · ReadRecord (CnB) · SetEMVConfig (CnC) · **FirstActionAnalysis (CnD)** · **SecondActionAnalysis (CnE)** · GetTransactionInfo (CnQ) | new bytes CnD/CnE/CnP — **bytes are known** (see §3, D8/D9) |
| Mag / IC (`MagIc`) | `MODULE_MAGIC` | -01 §8.4 / §8.7 / §8.9 | Mag-Track Read (§8.4) · Enable/Disable Swipe (§8.7) · ICC power on/off (§8.9) · ICC T=0/T=1 comm (§8.9) | new bytes — mostly **known** (§8.4/§8.7/§8.9); production mag path is §8.17.9 |
| EMV TAG Encrypt (`EmvTag`) | `MODULE_EMVTAG` | -03 §8.2 | Load Kwi → Encrypt EMV TAG → Verify host-side | -03 §8.2 detail (Kwi loading + tag selection) |
| Online PIN (`OnlinePin`) | `MODULE_ONLINEPIN` | -01 §8.18 (online) | Enter PIN (Cp0) → Get PIN Block DUKPT (Cp2) → Host DUKPT verify | DUKPT crypto (§4); deferred by project scope |
| Encrypted Track (`EncryptedTrack`) | `MODULE_ENCTRACK` | -03 §11.1 / §11.2 | Magnetic Data Notification (Cn5, §8.17.9) · DUKPT decrypt track · Verify ISO9564 fmt-0 PIN block | `DukptCrypto` port + -03 §11 decrypt (§4) |
| Fuzzing (`Fuzzing`) | `MODULE_FUZZING` | -01 §3 | LEN field mutation · R-ID toggle · DLE/EOT injection · Undefined cm/pm sweep | `MPT200FuzzingTool` engine port |

### 2.2 Per-stub detail

**EMV L2 (`EmvL2`, -01 §8.17)** — the *offline-PIN slice* of §8.17 (Cn0/Cn6/CnZ/CnA/CnB/CnC/CnQ/CnF) is already implemented in `OfflinePinModule`. What is **missing** and belongs in this module:
- **CnD** `43 6E 44` — First Action Analysis (ARQC/TC/AAC), -01 §8.17.5. *Bytes known.*
- **CnE** `43 6E 45` — Second Action Analysis (online auth), -01 §8.17.6. *Bytes known.*
- **CnP** `43 6E 50` — Get EMV Tag Info, -01 §8.17.10. *Bytes known.* Useful post-ReadRecord tag debugging; restricted tags (56/57/5A/DF4F/5F24/42) return error 02.
- Spec file: `docs/spec/ASL-NP-37625-01/08-17-contact-emv-level-2-command.md`. This is the **lowest-risk** stub to promote to real — the bytes are already confirmed (tracked as discrepancies D8/D9).

**Mag / IC (`MagIc`, -01 §8.4/§8.7/§8.9)** — a combined placeholder over three command groups:
- Mag-Track Read: `43 32 31/32/33` (Track 1/2/3), buffer clear `43 32 36`. Spec `08-04-mag-track-read-command.md`.
- Swipe Enable/Disable: Enable `43 39 30` (C90), **Disable `43 39 41` (C9A)**. Spec `08-07-swipe-read.md`.
- IC control: Power On `43 49 30` (+Vcc), Power Off `43 49 31`, Status `43 49 32`, Warm Reset `43 49 38`. `43 49 36/37/39` are eval-FW-only. Spec `08-09-ic-card-control-command.md`.
- **Caveat:** C90/C22/C9A + the `CW0 99` hold timer (§8.11) are already implemented and HW-proven, but **only inside `DeviceManager.CapturePanAsync()`** as used by the §8.1 flow. There is no general-purpose Mag/IC tab yet. Plaintext C22 read is **eval-FW-only** (discrepancy D11); the production path is §8.17.9 Magnetic Data Notification `43 6E 35` (DUKPT), which is unimplemented.

**EMV TAG Encrypt (`EmvTag`, -03 §8.2)** — needs Kwi key loading + tag selection bytes from **-03 §8.2**, which is not converted from the Word doc. Corresponds to backlog US-006 (prerequisite: identify the Kwi loading command). PENDING on spec.

**Online PIN (`OnlinePin`, -01 §8.18 online)** — Enter PIN (Cp0) → Get PIN Block DUKPT (Cp2) → host DUKPT verify. Deferred by project scope; blocked on the same DUKPT crypto gap as §4. Backlog US-009 (depends on US-008).

**Encrypted Track (`EncryptedTrack`, -03 §11.1/§11.2)** — planned Phase 5 of the unified-tool plan. Needs `DukptCrypto` ported from the sister MPT200 tool (its design doc was **deleted** from this repo's `docs/` in the current working-tree change) plus the DUKPT decrypt definition from -03 §11 (unavailable). Backlog US-007 / US-008.

**Fuzzing (`Fuzzing`, -01 §3)** — logical-level fuzzing built on the §3 frame contract + §7/§9 error catalog. Planned mutations: LEN field, R-ID toggle, mid-message DLE/EOT injection, undefined cm/pm sweep (expect error 01). The engine is to be ported from `MPT200FuzzingTool` (not yet in this repo). Spec `03-logical-level.md` (explicitly named the fuzzing target).

**Kt Load (`KtLoad`, -03 §3.1)** — Load Temporary Key (Kt), an RSA-shaped 4-step exchange (BindStart → ExchangeAuth → BindExecute → KeyTransport). Blocked on -03 §3.1 byte detail and the `RsaCryptoManager` port (design doc also deleted from this repo). See §4.

---

## 3. Spec-vs-Code Discrepancies D8–D12 (open, need HW verification)

A code-vs--01-spec review (2026-06-03) found 12 discrepancies. **D1–D7 are FIXED** (Cp2/Cp3 added to PinOps; Enter-key restricted to `0x18` only; the non-spec CnQ `0x03` interpretation removed; non-spec CnZ tags DF27/9F1E removed; the CnF0 PIN-bypass variant added). **D8–D12 remain OPEN** — all of them map to still-stub features, so they close naturally when those modules are built and run on hardware. They are classified MINOR ("diagnostic / note-for-when-implemented") in the plan, not blockers.

| # | Discrepancy | Code location | Spec ref (`docs/spec/ASL-NP-37625-01/…`) | Fix + what HW verifies |
|---|---|---|---|---|
| **D8** | **CnD/CnE not implemented.** Current flow is offline-PIN only (Fig.8-1). A full EMV transaction needs CnD (`43 6E 44`, get ARQC/TC/AAC) and CnE (`43 6E 45`, online auth). | unimplemented (EMV L2 stub) | §8.17.5 / §8.17.6 — `08-17-contact-emv-level-2-command.md` | Implement in the real EMV L2 module (bytes confirmed). HW: send/receive with an ICC and confirm the cryptogram response layout matches the spec table. |
| **D9** | **CnP (Get EMV Tag Info `43 6E 50`) not implemented.** Handy for tag-value debug after ReadRecord; restricted tags (56/57/5A/DF4F/5F24/42) return error 02. | unimplemented (EMV L2 stub) | §8.17.10 — `08-17-contact-emv-level-2-command.md` | Add as EMV-module diagnostic. HW: query a known tag, confirm value; confirm a restricted tag returns error 02. |
| **D10** | **Swipe Read Disable (`43 39 41` = C9A) not exposed as a general capability.** C9A **is** already issued on the operator-cancel path (`DeviceManager.CancelSwipeWait`, `DeviceManager.cs:1012`); §8.7.2 defines swipe-wait release + buffer clear. What is missing is a *general-purpose* Swipe-Disable in a Mag/IC tab, not the command itself. | `DeviceManager.CancelSwipeWait` (`:1012`) / `CapturePanAsync` | §8.7.2 — `08-07-swipe-read.md` | Surface C9A in the future Mag/IC module (beyond the cancel path). HW: cancel a pending swipe, confirm the wait is released and the buffer cleared. |
| **D11** | **C22 plaintext mag read is eval-FW-only.** `CapturePanAsync` uses C22 (`43 32 32`) to read plaintext Track 2. §8.4 states plaintext read exists **only on eval FW**; production FW encrypts. Production path is §8.17.9 Magnetic Data Notification `43 6E 35` (DUKPT). | `DeviceManager.CapturePanAsync` (C22 plaintext) | §8.4 — `08-04-mag-track-read-command.md`; §8.17.9 — `08-17-…` | Implement the §8.17.9 DUKPT path for production FW; keep C22 plaintext as the eval fallback. HW: confirm which FW the unit runs and which path returns data. |
| **D12** | **No C90 re-enable between retries.** §8.7.1 says SwipeRead auto-disables after a successful read, so a second swipe can fail unless C90 is re-sent. | `DeviceManager.CapturePanAsync` | §8.7.1 — `08-07-swipe-read.md` | Re-send C90 before each retry. HW: perform two consecutive swipes in one session, confirm the second succeeds. |

> **Note (related, not one of D8–D12):** the current implemented offline-PIN flow **does send** `Cn6` (Set Date & Time, §8.17.7) between `Cn0` and `CnZ` (`Services/PinService.cs:146-161`, and it aborts the flow if `Cn6` fails). `Cn6` is **not** omitted — an earlier draft of this note wrongly said it was. No action needed.

---

## 4. DUKPT Crypto + TR-34 / RSA Ceremony Gaps

This is the largest cluster of *blocked* work. All of it is gated on material the project does not currently have, so **do not schedule it until the blockers below are cleared** — no amount of coding closes them.

### 4.1 The `Cna` IPEK injection is DISPROVEN — correct the stale docs

`DukptIpekModule` (`Modules/DukptIpek/DukptIpekModule.cs`, real, 93 lines) sends `Cna` (`43 6E 61`) with KSN + IPEK. It was **HW-tested 2026-06-24 in both byte formats** (ASCII-hex, then raw bytes) — **both returned `Nna04` (error 04)**. A cross-check of -01 §8.17/§6 concluded **`Cna` is not a defined GPN600 command** — it is a legacy command from a different tool family (`IPEK_InjectionTool_JCN`-style scripts). The real GPN600 IPEK path is **-03 §10 (TR-31/TR-34)**, whose bytes are not yet available.

- **Action:** treat `Cna` as disproven, not "awaiting HW test". `.claude/CLAUDE.md`'s Implementation Status table still says "Cna wire format needs HW confirmation" — that wording is **stale and should be corrected** to "tested and disproven — real command is -03 §10, not yet available".

### 4.2 What is blocked and on what

| Blocked item | Backlog | Blocked on |
|---|---|---|
| DUKPT IPEK injection, TR-31 (#4) | US-008 | -03 §10.1 byte detail (Word doc, unconverted). `Cna` disproven. |
| DUKPT IPEK injection, TR-34 (#11) | US-008 | -03 §10.4 + full **RSA / TR-34 key-transport ceremony** detail. |
| Kt Load / temporary key (#9) | — | -03 §3.1 byte detail + **`RsaCryptoManager`** port (design doc deleted from this repo). |
| EMV TAG Encrypt (§8.2) | US-006 | -03 §8.2 (Kwi loading command not identified). |
| Encrypted Track §11.1/§11.2 (#5/#6) | US-007/008 | **`DukptCrypto`** port (design doc deleted) + -03 §11 decrypt definition. |
| Cp2 Get PIN Block DUKPT (#8) | — | Same DUKPT crypto gap, **plus** a full prior EMV-L2 ICC transaction chain (`Cna` IPEK load → Cn6→Cn0→CnZ→CnA→CnB→CnC→CnQ→Cp0→Cp1×N) with the PAN sourced from the ICC — and `Cna` itself is non-functional. |

### 4.3 Two external dependencies you must chase down first

1. **The -03 security spec (`ASL-NP-37625-03_PreD.docx`).** It defines §3.1 (Kt), §8.2 (EMV TAG/Kwi), §10 (TR-31/TR-34 key injection), §11 (encrypted track). It is a **Word doc at the project root, not converted to markdown**, and is managed in a separate repo. Everything in §4.2 needs the byte-level detail from it. Converting the relevant sections to markdown (see the sister `document-to-markdown` workflow used for -01) is a prerequisite, not busywork.
2. **The reference DUKPT / ICM330 scripts on the `G:` network drive** (plan risk **R2**) were reported **inaccessible**. These are the working reference for the DUKPT/TR-34 flows. Regaining access (or an equivalent from the sister MPT200 tool) is required before the DUKPT crypto can be validated.

Also note (plan risk **R3**): the GPN600 codebase has **no** `DukptCrypto` and **no** `RsaCryptoManager` today — their design docs were deleted from `docs/` in the current working-tree change. They exist in the sister MPT200 tool and must be **re-implemented from design (not copy-pasted)**, isolated behind an internal-edition `#if` and an abstraction (e.g. `IDukptDecryptor`). Whether the DUKPT variant is 3DES or AES is **unconfirmed** until the -03 spec is read.

---

## 5. Suggested Next Steps & Priorities

Ordered so that each step unblocks or de-risks the next. Follow the project rules: **clean rebuild every time** (rule 14), **independent Sonnet review after any non-trivial change** (rule 04), and **update `docs/` after code changes** (rules 15 / project rule 50).

### Priority 0 — Stabilize what already exists (do this first)

1. **Commit the uncommitted `Modules/` refactor.** The entire framework + all module classes + the slimmed `MainWindow` are untracked / staged-but-uncommitted. Review it (independent Sonnet pass), verify a clean rebuild of the default `InternalFull` edition, then commit. Until this is done, the "current architecture" can be lost by any `git checkout`.
2. **Fix the stale docs** so the next person is not misled: `docs/index.md` (Project Status + directory diagram predate the refactor), `docs/internal-design/02_architecture.md` and all three `docs/sequences/*.md` (they draw `MainWindow → PinService/DeviceManager` directly and cite moved click-handler line numbers — architecturally wrong now), and `.claude/CLAUDE.md`'s `Cna`/DUKPT status (see §4.1).

### Priority 1 — Close the open HW questions on implemented features

3. **Resolve Blocker #1 (Offline PIN, Cp0 → error 03).** Bytes are verified on three axes and the flow matches Fig.8-1; the suspected cause is the PIN-entry screen/keypad subsystem being inactive on the eval unit. Chase the FW engineer (no status logged since "already analyzing"); test whether a **§8.19 Screen Control** command is a required precondition before Cp0 (`docs/spec/ASL-NP-37625-01/08-19-screen-control-command.md`). This unblocks backlog #7.
4. **Resolve Blocker #2 (bare mag swipe).** Swipes outside the full §8.1 flow returned only empty/negative responses (suspected bad mag head on the test unit); logs are with FW. Confirm hardware health, then this feeds the Mag/IC module.
5. **HW-exercise `PinOpsModule` and `RawCommandModule` on their own tabs.** Both are implemented (`AWAITING-HW`) but have only been proven indirectly. `RawCommandModule` (InternalFull-only) is the fastest way to probe unknown commands by hand.

### Priority 2 — Promote the low-risk stubs (bytes already known)

6. **Build the real EMV L2 module** (CnD/CnE/CnP). This is the **lowest-risk stub to promote** because the bytes are confirmed (discrepancies D8/D9). Closes D8 and D9 and gives you full contact-EMV transaction coverage.
7. **Build the real Mag/IC module** (§8.4/§8.7/§8.9). Extract the C90/C22/C9A primitives out of `CapturePanAsync` into a general-purpose tab, add C9A Disable (**closes D10**), add C90 re-enable between retries (**closes D12**), and add IC power/status/warm-reset. Track D11 (eval-vs-production mag path) as you go.

### Priority 3 — Unblock the DUKPT / RSA cluster (spec-gated; parallel-track the paperwork)

8. **Get the -03 spec converted** (§3.1, §8.2, §10, §11) and **regain access to the `G:` reference scripts.** These are the gates for Kt Load, EMV TAG, DUKPT IPEK (TR-31/TR-34), Encrypted Track, and Cp2 Get PIN Block. Nothing in §4 can be validated without them — start this administrative track early, in parallel with Priorities 1–2.
9. **Port `RsaCryptoManager` and `DukptCrypto`** from the sister MPT200 tool (re-implement from design), isolated behind internal-edition `#if` + an abstraction. Then wire Kt Load, then DUKPT.

### Priority 4 — Deferred / lower value

10. **Fuzzing module** (§3) — port the `MPT200FuzzingTool` engine. Useful for robustness testing but not on the certification critical path.
11. **EMV TAG Encrypt** (§8.2) and **Online PIN** (§8.18 online) — both gated on Priority 3 material; schedule after the DUKPT cluster is unblocked.

### Dependency map

```mermaid
flowchart TD
    P0["P0: commit Modules refactor + fix stale docs"] --> P1["P1: close HW questions (Offline PIN Cp0, mag swipe, PinOps/Raw)"]
    P0 --> P2["P2: promote low-risk stubs (EMV L2 CnD/CnE/CnP, Mag/IC)"]
    P1 --> P2
    Spec["-03 spec conversion + G: reference scripts"] --> P3["P3: RsaCryptoManager + DukptCrypto port"]
    P3 --> KtLoad["Kt Load (§3.1)"]
    P3 --> Dukpt["DUKPT IPEK TR-31/TR-34 (§10.1/§10.4)"]
    P3 --> EncTrack["Encrypted Track (§11.1/§11.2)"]
    P3 --> Cp2["Cp2 Get PIN Block DUKPT (§8.18)"]
    P3 --> EmvTag["EMV TAG Encrypt (§8.2)"]
    P2 --> P4["P4: Fuzzing, Online PIN"]
    Dukpt --> P4
```

---

## 6. Cross-references

| Topic | Where |
|---|---|
| Architecture, module framework, call paths | `01-architecture.md` (and `docs/development/gpn600-unified-testtool-plan.md` — the one doc that correctly describes the current architecture) |
| Per-feature implementation status + blockers | [`02-status.md`](02-status.md) (this doc's §1 summarizes; that doc has the detail) |
| Build, editions, run, dev-environment gotchas | `03-build-and-run.md` |
| -01 command byte formats | `docs/spec/ASL-NP-37625-01/` (INDEX.md → per-section files) |
| -03 security spec (key exchange, auth, AES, DUKPT, TR-31/TR-34, encrypted track) | `ASL-NP-37625-03_PreD.docx` (project root; **not yet converted** — convert before starting §4 work) |
| Backlog stories (US-001…US-012) | `docs/development/backlog.md` |
| Full discrepancy analysis D1–D12 | `docs/development/gpn600-unified-testtool-plan.md` §0.2 |
