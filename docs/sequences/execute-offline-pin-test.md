# ExecuteOfflinePinTestAsync Sequence

## Overview

The full sequence for the offline PIN verification test. It consists of two phases: EMV Level-2 setup (Phase A: Cn0→Cn6→CnZ→CnA→CnB→CnC→CnQ) and the offline PIN flow (Phase B: Cp0→Cp1 polling→CnF). It assumes the IC card is already inserted. Up to 5 retries are attempted if the card is not detected.

## Trigger

The `OfflinePinTest_Click` handler at `MainWindow.xaml.cs:252`. Fires when the user presses the "Offline PIN Test" button and approves the confirmation dialog.

## Sequence Diagram

```mermaid
sequenceDiagram
    actor User
    participant UI as MainWindow
    participant PS as PinService
    participant DM as DeviceManager
    participant NW as NidecLibWrapper
    participant DLL as NidecLib.dll
    participant DEV as GPN600 (Security CPU / ICC)

    User->>UI: Press Offline PIN Test button + confirm OK
    activate UI
    UI->>PS: ExecuteOfflinePinTestAsync() (MainWindow.xaml.cs:276)
    activate PS

    note over PS: retryCount=0, maxRetries=5 (PinService.cs:44)

    loop Card detection retry (up to 5 times) (PinService.cs:47)

        note over PS,DEV: ===== Phase A: EMV Level-2 setup =====

        PS->>DM: ExecuteCommand([Cn0: 43 6E 30], 5000ms) (PinService.cs:135)
        activate DM
        DM->>NW: ExecuteCommand(portName, cmd, ...) (DeviceManager.cs:1186)
        NW->>DLL: ExecuteCommand [P/Invoke]
        DLL->>DEV: Cn0 — memory initialization
        DEV-->>DLL: P/N
        DLL-->>NW: result
        NW-->>DM: DeviceCommandResult
        DM-->>PS: DeviceCommandResult
        deactivate DM

        PS->>DM: ExecuteCommand([Cn6: 43 6E 36 + 6-byte date/time], 5000ms) (PinService.cs:158)
        activate DM
        DM->>NW: ExecuteCommand
        NW->>DLL: ExecuteCommand [P/Invoke]
        DLL->>DEV: Cn6 — set device date/time
        DEV-->>DLL: P/N
        DLL-->>NW: result
        NW-->>DM: result
        DM-->>PS: DeviceCommandResult
        deactivate DM

        PS->>DM: ExecuteCommand([CnZ: 43 6E 5A + TLV parameters], 5000ms) (PinService.cs:184)
        activate DM
        note over PS: TerminalCapabilities[1]=0x98 (specifies offline PIN) (PinService.cs:49)
        DM->>NW: ExecuteCommand
        NW->>DLL: ExecuteCommand [P/Invoke]
        DLL->>DEV: CnZ — terminal configuration + EMV parameters (TLV)
        DEV-->>DLL: P/N
        DLL-->>NW: result
        NW-->>DM: result
        DM-->>PS: DeviceCommandResult
        deactivate DM

        PS->>DM: ExecuteCommand([CnA: 43 6E 41 + 5 AIDs], 5000ms) (PinService.cs:209)
        activate DM
        note over PS: AIDs: 5 total — Mastercard/Visa/JCB/UnionPay/Discover (PinService.cs:199-205)
        DM->>NW: ExecuteCommand
        NW->>DLL: ExecuteCommand [P/Invoke]
        DLL->>DEV: CnA — application search (SELECT)
        DEV-->>DLL: P response + TLV application list / N response (no card)
        DLL-->>NW: result
        NW-->>DM: result
        DM-->>PS: DeviceCommandResult { ResponseData=TLV }
        deactivate DM

        PS->>PS: ParseApplicationInfo(responseData, result) (PinService.cs:217)
        note over PS: Extract AID/Label/Priority from the TLV (PinService.cs:439)

        alt No application found (result.Applications.Count == 0) (PinService.cs:218)
            PS->>PS: retryCount++ (PinService.cs:53)
            alt retryCount < maxRetries (PinService.cs:57)
                PS->>PS: Thread.Sleep(500ms) (PinService.cs:63)
                note over PS: Return to the top of the retry loop
            else retryCount >= maxRetries (PinService.cs:57)
                PS-->>UI: PinTestResult { Success=false, "Card detection failed" }
                UI->>User: MessageBox error
            end
        else Application found (PinService.cs:226)

            PS->>PS: result.SelectedApplication = Applications[0] (PinService.cs:226)

            PS->>DM: ExecuteCommand([CnB: 43 6E 42 + AID info], 5000ms) (PinService.cs:231)
            activate DM
            DM->>NW: ExecuteCommand
            NW->>DLL: ExecuteCommand [P/Invoke]
            DLL->>DEV: CnB — read record (READ RECORD)
            DEV-->>DLL: P/N
            DLL-->>NW: result
            NW-->>DM: result
            DM-->>PS: DeviceCommandResult
            deactivate DM

            PS->>DM: ExecuteCommand([CnC: 43 6E 43 + CAPK TLV], 5000ms) (PinService.cs:241)
            activate DM
            note over PS: CAPK = FFA1(RID) FFA2(Index) FFA3(Modulus) FFA4(Exponent) FFA5(Hash) (PinService.cs:641-662)
            DM->>NW: ExecuteCommand
            NW->>DLL: ExecuteCommand [P/Invoke]
            DLL->>DEV: CnC — EMV configuration + write CAPK
            DEV-->>DLL: P/N
            DLL-->>NW: result
            NW-->>DM: result
            DM-->>PS: DeviceCommandResult
            deactivate DM

            PS->>DM: ExecuteCommand([CnQ: 43 6E 51], 5000ms) (PinService.cs:251)
            activate DM
            DM->>NW: ExecuteCommand
            NW->>DLL: ExecuteCommand [P/Invoke]
            DLL->>DEV: CnQ — get transaction info
            DEV-->>DLL: P response + TVR(5)+TSI(2)+PinTries(1)+PinRequired(1)
            DLL-->>NW: result
            NW-->>DM: result
            DM-->>PS: DeviceCommandResult { ResponseData }
            deactivate DM

            PS->>PS: ParseTransactionInfo(responseData, result) (PinService.cs:259)
            note over PS: PinRequired: 0x01=offline, 0x03=online (PinService.cs:268-273)

            break Phase A succeeded (PinService.cs:50)
            end
        end
    end

    note over PS,DEV: ===== Phase B: Offline PIN flow =====

    PS->>DM: ExecuteCommand([Cp0: 43 70 30 00 04], 5000ms) (PinService.cs:297)
    activate DM
    DM->>NW: ExecuteCommand
    NW->>DLL: ExecuteCommand [P/Invoke]
    DLL->>DEV: Cp0 — open PINPAD (mode=0x00, 4-digit PIN)
    DEV-->>DLL: P response (PINPAD open complete)
    DLL-->>NW: result
    NW-->>DM: result
    DM-->>PS: DeviceCommandResult { Success=true }
    deactivate DM

    note over User,DEV: The cardholder enters the PIN on the device keypad and presses Enter

    loop Cp1 polling (up to 600 times, 100ms interval) (PinService.cs:375)
        PS->>DM: ExecuteCommand([Cp1: 43 70 31], 2000ms) (PinService.cs:378)
        activate DM
        DM->>NW: ExecuteCommand
        NW->>DLL: ExecuteCommand [P/Invoke]
        DLL->>DEV: Cp1 — read keystroke
        DEV-->>DLL: P response + response[5]=keyCode
        DLL-->>NW: result
        NW-->>DM: result
        DM-->>PS: DeviceCommandResult { ResponseData }
        deactivate DM

        alt response[5] == 0x20 (digit) (PinService.cs:407)
            note over PS: Digit key pressed — keep polling
        else response[5] == 0x18 (Enter) (PinService.cs:396)
            note over PS: Enter detected → pinInputCompleted=true → exit loop
        else response[5] == 0x19 (Cancel) (PinService.cs:403)
            PS-->>UI: PinTestResult { Success=false, "PIN input cancelled" }
        else Cp1 failed ("C4" timeout) (PinService.cs:381)
            PS-->>UI: PinTestResult { Success=false, "PIN input timeout" }
        end
    end

    PS->>DM: ExecuteCommand([CnF: 43 6E 46], 5000ms) (PinService.cs:312)
    activate DM
    DM->>NW: ExecuteCommand
    NW->>DLL: ExecuteCommand [P/Invoke]
    DLL->>DEV: CnF — offline PIN verification (ICC verify)
    DEV-->>DLL: P(0x50) response or N(0x4E) response + remaining tries
    DLL-->>NW: result
    NW-->>DM: result
    DM-->>PS: DeviceCommandResult { ResponseData }
    deactivate DM

    alt responseData[0] == 0x50 ('P') (PinService.cs:329)
        PS-->>UI: PinTestResult { Success=true, "PIN verification: SUCCESS" }
        UI->>UI: SetStatus("Offline PIN verified", Ok) (MainWindow.xaml.cs:277)
    else responseData[0] == 0x4E ('N') and remaining > 0 (PinService.cs:335)
        PS-->>UI: PinTestResult { Success=false, "FAILED — incorrect PIN (remaining: N)" }
        UI->>User: MessageBox warning
    else responseData[0] == 0x4E ('N') and remaining == 0 (PinService.cs:339)
        PS-->>UI: PinTestResult { Success=false, "FAILED — card blocked" }
        UI->>User: MessageBox warning (card blocked)
    end

    deactivate PS
    deactivate UI
```

## Step Details

1. **OfflinePinTest_Click fires** (`MainWindow.xaml.cs:252`)
   - What: Validates the CAPK input values (RID/Index/Modulus/Exponent/Hash) entered in the UI via `TryReadCapkFromUi`, then shows a confirmation dialog.
   - Why: If the CAPK is invalid, CnC will fail, so it is validated up front.

2. **Cn0 — memory initialization** (`PinService.cs:135`)
   - What: Sends the 3-byte command `43 6E 30`. Clears the device's EMV processing working memory.
   - Why: Ensures leftover data from the previous transaction does not affect the CnA result.

3. **Cn6 — set date/time** (`PinService.cs:146`)
   - What: Sends the host's `DateTime.Now` in the format `Year-1900(1) Month(1) Day(1) Hour(1) Min(1) Sec(1)`.
   - Why: EMV transaction records require a date/time. The year uses an offset from 1900 (requires year 2000 or later).

4. **CnZ — terminal configuration** (`PinService.cs:167`)
   - What: Sends TLV-encoded terminal parameters. The second byte of `9F33`, `0x98`, is the terminal capability bitmap indicating offline PIN support.
   - Why: The device reports whether a PIN is required (PinRequired) via CnQ, based on this terminal profile.

5. **CnA — application search** (`PinService.cs:197`)
   - What: Sends 5 AIDs (Mastercard/Visa/JCB/UnionPay/Discover) as search candidates. The device performs an ICC SELECT and returns the list of matched applications as TLV.
   - Why: If no card is inserted, an N response (no application) is returned. This is the decision point used to detect a missing card.

6. **ParseApplicationInfo** (`PinService.cs:439`)
   - What: Parses the TLV in the CnA response, extracting the AID tag (`0x0084` or `0x004F`), label (`0x0050`), and priority (`0x0087`).
   - Why: The first application found (`Applications[0]`) is used in the subsequent CnB.

7. **Card detection retry loop** (`PinService.cs:47`)
   - What: If CnA finds no application (`Applications.Count == 0`), waits 500ms then re-runs from Cn0. Up to 5 times.
   - Why: Automatically recovers when the card is not fully inserted. Other errors (e.g. command failure) are not retried and return immediately (`PinService.cs:67`).

8. **CnB — read record** (`PinService.cs:231`)
   - What: Sends a command containing the selected application's AppVersion(2) + AIDTag(2) + AIDLen(1) + AID(N) + additional condition(1) + tag count(1).
   - Why: Reads card data (records for DDA/SDA) from the ICC. Including the "tag count" byte is GPN600-specific (not needed on MPT200 — see the comment at `PinService.cs:524`).

9. **CnC — EMV configuration (CAPK)** (`PinService.cs:241`)
   - What: Sends a TLV-encoded command containing Amount/Floor Limit/TAC/CAPK (RID+Index+Modulus+Exponent+Hash).
   - Why: Configures the CAPK the device uses for static/dynamic data authentication (SDA/DDA). The default test CAPK is the Mastercard RID + index 0x99.

10. **CnQ — transaction info** (`PinService.cs:251`)
    - What: Sends a 3-byte command. The device returns TVR(5)+TSI(2)+PinTriesRemaining(1)+PinRequired(1).
    - Why: If `PinRequired == 0x01`, offline PIN is required. This value determines whether the flow proceeds to Phase B.

11. **Cp0 — open PINPAD** (`PinService.cs:297`)
    - What: Sends `43 70 30 00 04` (mode=0x00 fixed key layout, pin_digits=0x04 for a 4-digit PIN).
    - Why: Puts the device keypad into PIN entry mode. The 5-byte format is GPN600-specific (the MPT200's 4-byte format returns a C5 error — see the comment at `PinService.cs:294`).

12. **Cp1 polling loop** (`PinService.cs:375`)
    - What: Sends `43 70 31` repeatedly, up to 600 times at 100ms intervals (up to 60 seconds), until `response[5]` becomes `0x18` (Enter; `0x17` is not defined by spec, D4). `0x20` is a digit key (continue), `0x19` is Cancel (abort). `0x0A` is a 1-second timeout (continue).
    - Why: The time the cardholder takes to finish entering the PIN is not fixed. Polling detects when Enter is pressed.

13. **CnF — offline PIN verification** (`PinService.cs:312`)
    - What: Sends the 3-byte command `43 6E 46`. The device issues a VERIFY command to the ICC.
    - Why: The device/ICC verifies the PIN internally within the ICC without ever exposing the PIN value to the host — this is the essence of offline PIN.

14. **CnF response interpretation** (`PinService.cs:329`)
    - What: If `responseData[0]` is `0x50` ('P'), success; if `0x4E` ('N'), failure. On failure, `responseData[5]` holds the number of remaining attempts.
    - Why: If the remaining attempt count is 0, the card is blocked and no further PIN attempts are possible.

## Error Branches

| Branch Point | Condition | Result |
|--------|------|------|
| Cn0 failed (`PinService.cs:136`) | Device returns N response | Returns `PinTestResult { Message="Card reader initialization failed" }` |
| Cn6 failed (`PinService.cs:159`) | Device returns N response (e.g. year before 1900) | Returns `PinTestResult { Message="Set Date & Time failed" }` |
| CnZ failed (`PinService.cs:185`) | Device returns N response | Returns `PinTestResult { Message="Terminal configuration failed" }` |
| CnA: no application (`PinService.cs:218`) | ICC not inserted or AID mismatch | Increments the retry counter. After 5 tries, `PinTestResult { Message="Card detection failed after 5 attempts" }` |
| CnA: command failed (`PinService.cs:211`) | N response (for reasons other than missing card) | Returns immediately without retry: `PinTestResult { Message="Payment application search failed" }` |
| CnB failed (`PinService.cs:234`) | Device returns N response | `PinTestResult { Message="Card data reading failed" }` |
| CnC failed (`PinService.cs:242`) | e.g. invalid CAPK | `PinTestResult { Message="Payment parameter configuration failed" }` |
| CnQ failed / response parse failed (`PinService.cs:252`, `PinService.cs:261`) | N response or response shorter than 14 bytes | `PinTestResult { Message="Transaction check failed" }` |
| Cp0 failed (`PinService.cs:299`) | Device returns N response | `PinTestResult { Message="PIN entry mode failed" }` |
| Cp1: "C4" error (`PinService.cs:381`) | Internal device timeout | `PinTestResult { Message="PIN input timeout" }` |
| Cp1: Cancel 0x19 (`PinService.cs:403`) | User pressed the cancel key | `PinTestResult { Success=false, Message="PIN input was cancelled" }` |
| Cp1 max attempts exceeded (`PinService.cs:421`) | Enter not detected after 600 polls | `PinTestResult { Message="PIN input timeout — maximum polling attempts reached" }` |
| CnF: N response + remaining == 0 (`PinService.cs:339`) | Card blocked after too many incorrect PIN attempts | `PinTestResult { Success=false, Message="FAILED — card blocked (no attempts remaining)" }` |
| CnF: N response + remaining > 0 (`PinService.cs:340`) | PIN mismatch | `PinTestResult { Success=false, Message="FAILED — incorrect PIN (remaining: N)" }` |

## Related

- API spec: [../api/execute-offline-pin-test.md](../api/execute-offline-pin-test.md)
- Flowchart: [../flowcharts/execute-offline-pin-test/overview.md](../flowcharts/execute-offline-pin-test/overview.md)
