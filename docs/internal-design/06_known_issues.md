# Known Issues, TODO, and Technical Debt

A record of notable items discovered during source analysis. Includes unverified items flagged by code comments, design-level asymmetries, and points left undetermined due to unavailable external specifications.

## TODO / FIXME / HACK

No `TODO`/`FIXME`/`HACK`/`XXX` markers exist in the code (confirmed via grep). Undetermined items are recorded as source comments, and are consolidated below.

## Design Debt

### CheckConnectionStatus does not clear keys on physical disconnection

- **Location**: `Models/Device/DeviceManager.cs:215-240`
- **Problem**: `DisconnectDeviceAsync` calls `ClearStoredKeys()` (`:178`), but the path where `CheckConnectionStatus` detects a physical disconnection (`:226-231`) only clears `_connectedPortName` and `CurrentDeviceInfo` — it does not clear the retained keys (`_currentKe`/`_currentKwa`/`_currentKwp`/`_lastEncryptedPinBlock`). It is unclear whether this asymmetry is intentional or an oversight.
- **Recommended fix**: Either call `ClearStoredKeys()` on disconnection detection as well, or add a comment explicitly stating that the asymmetry is intentional.

### Unused AccountNumberTextBox remains in the UI

- **Location**: `Views/MainWindow.xaml` (`x:Name="AccountNumberTextBox"`)
- **Problem**: A control originating from MPT200's online PIN feature (account number used for PIN block calculation) remains in the XAML, but is not referenced from the GPN600 code-behind.
- **Recommended fix**: Remove it if online PIN is not planned for implementation.

### OnMagSwipePollingEnded comment is outdated

- **Location**: `Models/Device/DeviceManager.cs:62`
- **Problem**: The event definition's comment says `// (level, message)`, but the actual argument is a single `bool` (whether the swipe was captured). This is a leftover comment from MPT200.
- **Recommended fix**: Correct the comment to `(swipeCaptured)`.

### Other doc trees under docs/ originated from MPT200 (now cleaned up)

- **Location**: `docs/system/`, `docs/decisions/`, `docs/development/`, `docs/index.md`
- **Problem**: These were copied from the sister project MPT200 and described DUKPT, RSA-OAEP, and 3-key TDES, none of which exist in this tool.
- **Resolution**: Cleaned up during this analysis to match the GPN600-001 implementation (deleted the DUKPT/RSA component docs and the corresponding ADRs, added new `tr31-aes128-crypto.md`/`aes128-crypto.md`, and fully updated the overview/component docs/backlog/index). Future code changes must update these docs within the same session.

## Unresolved Questions

Items that could not be determined from source alone, due to unavailable external specifications or unverified hardware behavior.

- **Interface specification `ASL-NP-37625-01` not yet obtained**: The GPN600-specific command differences in `PinService.cs` (§8.17.2 CnA does not require a selection-method byte, §8.17.3 CnB requires a tag-count byte, §8.18.1 Cp0's 5-byte format) are based solely on code comments; they could not be confirmed against the specification text.
- **CnF response layout**: `PinService.cs:329-342` reads `response[0]` as the result byte and `response[5]` as the remaining retry count, but this is inferred from the code rather than confirmed against the spec.
- **CnC Amount field `0x000000000208`**: The meaning of this fixed 6-byte BCD value in `PinService.cs:604-606` (whether a fixed test amount or a placeholder) is undocumented.
- **Specification meaning of the Cp0 `0x00 0x04` bytes**: Implemented per team instructions; whether this is defined in the spec as a PIN digit-count range is unconfirmed because `-01` has not been obtained (`DeviceManager.cs:437`).
- **Destructiveness of Cp1**: Whether `ReadPinKeystrokeAsync` (Cp1) corrupts the PIN buffer used by CpB has not been verified on hardware (`DeviceManager.cs:454-462`). Must be confirmed before using Cp1 in a production flow.
- **Where the CG8 consecutive-failure counter is managed**: Spec §7.2 states that "3 consecutive CG8 negative responses erase Km", but there is no counter in the source (`DeviceManager.cs:1024-1061`). Presumed to be managed by the UI operation procedure or the test procedure instead. Automatic retry is strictly prohibited.
- **Negative response code for a Kt mismatch in CGʹ**: §6.2 states that on an already-injected device the operation is idempotent (returns a success response), but the specific NpXX code for a Kt mismatch has not been confirmed against the spec.
- **Whether a CpB payload length < 21 bytes can occur in normal operation**: `DeviceManager.cs:559-573` returns `Success=true, Data=null` for a short payload, but this has not been observed on real hardware and the design intent is undocumented.
- **Return value format of `GetDllRevision`**: Depends on the `NidecLib.dll` binary; the string format has not been confirmed.
- **Meaning of the first argument `"0"` in `TraceOpen("0", ...)`**: Used as a placeholder before connection, but how `NidecLib` handles it internally is undocumented (`DeviceManager.cs:90`).
- **`CancelCommand`'s no-op return value when idle**: A comment states "returns success even when nothing is running" (`DeviceManager.cs:1136-1137`), but the hardware verification status is not recorded.
