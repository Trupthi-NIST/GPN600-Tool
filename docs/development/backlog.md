# Product Backlog

## Status Legend

| Symbol | Status |
|--------|--------|
| Done | Completed and verified on hardware |
| Implemented | Code complete, awaiting hardware test |
| Pending | Design known, not yet implemented |
| Future | Out of current scope |

## Stories

| ID | Story | Priority | Status | Notes |
|----|-------|----------|--------|-------|
| US-001 | USB Connect / Disconnect | Must | Done | PID 1105, vendor init C0@2 |
| US-002 | Master Key (Km) Injection | Must | Done | CGʹ, TR-31 AES-128, spec §6.2 |
| US-003 | Device Authentication | Must | Done | CGQ→CGR→CG7→CG8, spec §6.4–§7.2 |
| US-004 | PIN Block Encryption (§8.1) | Must | Implemented | CGS→CGT→Cp0/C90/C22→CpB; host decrypt ISO 9564 fmt 4 |
| US-005 | Offline PIN Verify | Must | Implemented | Cn0→Cn6→CnZ→CnA→CnB→CnC→CnQ→Cp0→Cp1→CnF |
| US-006 | EMV TAG Encryption (§8.2) | Should | Pending | Requires Kwi loading (spec §6) |
| US-007 | Mag-stripe Encrypted Read (§8.3) | Should | Pending | Requires Kwm loading (spec §6) |
| US-008 | DUKPT | Could | Future | Online PIN deferred; DUKPT crypto not in scope |
| US-009 | Online PIN | Could | Future | Depends on US-008 |
| US-010 | Hardware test — PIN Block (US-004) | Must | Not Started | Needs physical GPN600-001 with Km |
| US-011 | Hardware test — Offline PIN (US-005) | Must | Not Started | Needs ICC card with offline PIN support |
| US-012 | Error case testing | Should | Not Started | Timeout, bad key, card removal, PIN fail |

---

## Completed Stories

### US-001: USB Connect / Disconnect

**Verified on hardware**: Yes

**Scope**:
- `ConnectUsbDeviceAsync` — NidecLib `ConnectDevice("USB", "1105", 0, portNameOut)`
- `DisconnectDeviceAsync` — `DisconnectDevice` + `TraceClose` + key wipe
- `CheckConnectionStatus` — `CheckConnection`
- `GetDllVersion` — `GetDllRevision`
- Vendor init C0@2 (`43 30 40 32`) sent automatically after successful connect

**Key Components**:
- `DeviceManager` (connection orchestration)
- `NidecLibWrapper` (P/Invoke surface)

### US-002: Master Key (Km) Injection

**Verified on hardware**: Yes

**Scope**:
- `InjectMasterKeyAsync(ktHex, kmHex)` — wraps Km under Kt in TR-31 AES-128 format,
  sends CGʹ (`C G 0x60` + 144-byte ASCII block)
- One-shot per device lifecycle per spec §6.2; idempotent on subsequent calls

**Key Components**:
- `Tr31Aes128Crypto.EncryptKeKeyAes128` (header `D0144K1AD00N0000`)
- `Aes128Crypto.HexStringToBytes`, `SecureClear`

### US-003: Device Authentication

**Verified on hardware**: Yes (full mutual-auth round-trip, RndDt_B match confirmed)

**Scope**:
- `ExecuteAuthenticationSequenceAsync(masterKeyHex, keHex, kwaHex)`
- Step 1: CGQ — Ke wrapped under Km (K1/D header)
- Step 2: CGR — Kwa wrapped under Ke (D0/B header)
- Step 3: CG7 — AES-ECB decrypt of device challenge to recover RndDt_A
- Step 4: CG8 — interleave(RndDt_B, RndDt_A), AES-ECB encrypt under Kwa, send; verify response

**Key Components**:
- `Tr31Aes128Crypto.EncryptKeKeyAes128`, `EncryptKwaKeyAes128`
- `Aes128Crypto.EncryptAes128`, `DecryptAes128`, `GenerateRandomKey`

---

## Implemented Stories (Awaiting Hardware Test)

### US-004: PIN Block Encryption (spec §8.1)

**Scope**:
- `LoadPinKeysAsync` — CGS (Ke for PIN, header K1/D), CGT (Kwp, header D0/B)
- `CapturePinEntryAsync` — Cp0 (`C 0x70 0x30 0x00 0x04`) opens PINPAD
- `ReadPinKeystrokeAsync` — Cp1 diagnostic read of PIN keystroke buffer
- `CapturePanAsync` — C90 enables mag reader; C22 polled 20 × 500ms for swipe
- `EncryptPinBlockAsync` — CpB (`C 0x70 0x42`) returns AES-ECB(Kwp, ISO 9564 fmt 4 block)
- `DecryptPinBlock(panString)` — host-side ISO 9564 format 4 decode (no device round-trip)

**Key Components**:
- `Tr31Aes128Crypto.EncryptKeKeyAes128`, `EncryptKwpKeyAes128`
- `Aes128Crypto.DecryptAes128`, `SecureClear`

### US-005: Offline PIN Verify

**Scope**:
- `PinService.ExecuteOfflinePinTestAsync()`
- Phase 1 (EMV Level-2): Cn0, Cn6 (date/time), CnZ (terminal config), CnA (5 AIDs),
  CnB (read record), CnC (CAPK TLV), CnQ (PIN requirement flag)
- Phase 2 (PIN entry): Cp0 (offline mode), Cp1 polling (max 600 × 100ms)
- Phase 3 (verify): CnF → P (success) or N + remaining tries
- `ExecuteSetEmvConfigAsync` — CnC standalone

**Key Components**:
- `PinService` (orchestration)
- `CapkConfig.GetDefaultConfig()` (Mastercard test CAPK, RID A000000004, index 0x99)

---

## Planned Stories

### US-006: EMV TAG Encryption (spec §8.2)

**Priority**: Should

**Prerequisites**: Kwi loading command from spec §6 (not yet confirmed from -01 spec)

**Acceptance Criteria**:
- [ ] Identify Kwi loading command from ASL-NP-37625-01
- [ ] Implement Kwi injection
- [ ] Implement EMV TAG encryption command sequence
- [ ] Verify on hardware

### US-007: Mag-stripe Encrypted Read (spec §8.3)

**Priority**: Should

**Prerequisites**: Kwm loading command from spec §6; -01 spec for command bytes

**Acceptance Criteria**:
- [ ] Identify Kwm loading command from ASL-NP-37625-01
- [ ] Implement Kwm injection
- [ ] Implement mag-stripe encrypted read sequence
- [ ] Verify on hardware

### US-010: Hardware test — PIN Block Encryption

**Priority**: Must

**Acceptance Criteria**:
- [ ] Load Km on physical device
- [ ] Authenticate (CGQ→CGR→CG7→CG8)
- [ ] Load PIN keys (CGS, CGT)
- [ ] Capture PIN entry (Cp0)
- [ ] Capture PAN via mag swipe (C90, C22)
- [ ] Encrypt PIN block (CpB), confirm 16-byte ciphertext returned
- [ ] Host-decrypt, confirm PIN digits match

### US-011: Hardware test — Offline PIN Verify

**Priority**: Must

**Acceptance Criteria**:
- [ ] Insert ICC card with offline PIN
- [ ] Run `ExecuteOfflinePinTestAsync` end-to-end
- [ ] Confirm CnF returns P on correct PIN
- [ ] Confirm CnF returns N with correct remaining count on wrong PIN

### US-012: Error Case Testing

**Priority**: Should

**Acceptance Criteria**:
- [ ] Test invalid Km / Kt hex values
- [ ] Test CG8 negative response (1 time only — do NOT trigger 3-strike Km erase)
- [ ] Test REPLY_TIMEOUT during C22 polling
- [ ] Test card removal during CnA
- [ ] Test PIN verification failure (wrong PIN)

---

## Development Timeline

| Date | Milestone |
|------|-----------|
| 2026-04 | Project started; sister project (MPT200) used as reference |
| 2026-04 | USB connect/disconnect verified on hardware (PID 1105) |
| 2026-04 | Vendor init C0@2 confirmed; positive response observed |
| 2026-04 | Km injection (CGʹ) verified on hardware |
| 2026-04 | Device auth (CGQ→CG8) verified on hardware; RndDt_B match confirmed |
| 2026-05 | PIN Block §8.1 implemented (CGS→CGT→Cp0/C90/C22→CpB); awaiting hardware |
| 2026-05 | Offline PIN verify implemented (ported from sister project); awaiting hardware |
| TBD | US-010, US-011 hardware tests |
| TBD | §8.2 EMV TAG encryption (US-006) |
| TBD | §8.3 Mag-stripe encrypted read (US-007) |
