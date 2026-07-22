# 8.9  IC Card control command

### 8.9.1  ICC power on

To close the shutter. Then to activate IC card (ICC), power (VCC) and clock (CLK) are supplied and reset (RST) is released.

Vcc=30H : ICRW supplies with +5V to VCC and activates in line with the EMV.

Vcc=33H : ICRW supplies with +5V to VCC and activates in line with the ISO/IEC7816-3.

Vcc=35H : ICRW supplies with +3V to VCC and activates in line with the ISO/IEC7816-3. After ATR reception, ICRW supplies voltage to VCC in accordance with the value of ATR on T=15.

Vcc=36H : ICRW supplies with +5V to VCC and activates in line with the ISO/IEC7816-3. After ATR reception, ICRW supplies voltage to VCC in accordance with the value of ATR on T=15.

Vcc=38H : ICRW activates ICC according to ISO/IEC7816-3. VCC is supplied in order of 5V, 3V, and 1.8V.

In case there is no Vcc word, it will have 30H as default value.

Vcc=30H is used on EMV comply card.

Vcc=33H is used on old ISO/IEC7816-3 card. (only 5v card)

Vcc=35H(VCC=3V then 5V), Vcc=36H(VCC=5V then 3V) and Vcc=38H(5V, 3V then 1.8V) are used on ISO/IEC7816-3 card

Also, Answer To Reset (ATR) from ICC is received and transmitted to HOST.

Receivable ATR length is Max. 33 bytes (Including the historical bytes and TS)

When a power failure is recognized while a power supply is supplied to the card, error code "60" is returned.

If ATR receive error is occurred, ICRW initiate the deactivation sequence, and sends back error code "61", "63" or "64".

When content of ATR is not based on such protocol which is supported by EMV, ICRW initiate the deactivation sequence, and sends back error code "69" (This error code is returned when Vcc=30H).

When content of ATR is not based on such protocol which is supported by ICRW, ICRW initiate the deactivation sequence, and sends back error code " 66" (This error code is returned when Vcc=33H, 35H or 36H).

Vcc parameter is not relation with ICC communication. ICC communication complies with EMV.

Time chart of activating IC card (ICC) is as under:

### 8.9.2  ICC power off

This deactivates IC card.

Time chart of deactivating IC card (ICC) is as under:

### 8.9.3  Inquire ICC Status command

ICRW tells the status of IC card with sti.

sti


| b7 | b6 | b5 | b4 | b3 | b2 | b1 | b0 | Meaning |
|---|---|---|---|---|---|---|---|---|
| 0 | 1 | 0 | X | - | - | - | - | V18 |
| 0 | 1 | 0 | 0 | - | - | - | - | - VCC is defined by V5V3 |
| 0 | 1 | 0 | 1 | - | - | - | - | - VCC=1.8V |
| 0 | 1 | 0 | - | X | X | - | - | CLK frequency |
| 0 | 1 | 0 | - | 0 | 0 | - | - | - No clock |
| 0 | 1 | 0 | - | 0 | 1 | - | - | - CLK=4.80 MHz |
| 0 | 1 | 0 | - | 1 | 0 | - | - | - Reserve |
| 0 | 1 | 0 | - | 1 | 1 | - | - | - Reserve |
| 0 | 1 | 0 | - | - | - | X | - | V5V3 |
| 0 | 1 | 0 | - | - | - | 0 | - | - VCC=5V if V18=0 |
| 0 | 1 | 0 | - | - | - | 1 | - | - VCC=3V if V18=0 |
| 0 | 1 | 0 | - | - | - | - | X | Active |
| 0 | 1 | 0 | - | - | - | - | 0 | - Inactive |
| 0 | 1 | 0 | - | - | - | - | 1 | - Active |

While a power supply is supplied to the card, the ICRW monitors VCC (the power supply line of the card). An error "60" is returned when a power failure is detected.

### 8.9.4  ICC communication 0 (T=0) (Legacy command)

The behavior of this command is the same as "C" 49H 39H (ICC automatic communication). This exchanges data with the IC card using the protocol T=0 or T=1. These protocols are selected automatically by the ICRW. In this command, the HOST has to set "C-APDU" data. About the format of C-APDU, see ANNEX 3.

Note: This command is the legacy command. Please use "C" 49H 39H instead of this command when you design it newly.

Set data to "C-APDU".

ICRW returns "R-APDU" data to HOST

### 8.9.5  ICC communication 1 (T=1) (Legacy command)

The behavior of this command is the same as "C" 49H 39H (ICC automatic communication). This exchanges data with the IC card using the protocol T=0 or T=1. These protocols are selected automatically by the ICRW. In this command, the HOST has to set "C-APDU" data. About the format of C-APDU, see ANNEX 3.

Note: This command is the legacy command. Please use "C" 49H 39H instead of this command when you design it newly.

ICRW returns "R-APDU" data to HOST.

### 8.9.6  ICC communication 1-1 (T=1)

In case the transmitted data to IC card is 1001 bytes or more, this command is used repeatedly.

Host needs to divide the data by 1000 bytes or less.

px=37H : ICRW requires to receive next IC card's data. There is no data portion.

HOST needs to transmit the remaining data by using command "CI5" or "CI6".

px=3FH : ICRW received the S(ABTreq) block from the IC card, so suspended transmission, and deactivated the IC card. HOST should stop following data send.

While a power supply is supplied to the card, the ICRW monitors VCC (the power supply line of the card). An error "60" is returned when a power failure is detected.

If ICC does not respond within BWT(Block Waiting Time) or CWT(Character Waiting Time), ICRW deactivates an IC card and error code "63" is sent.

If any other protocol error occurs, ICRW deactivates an IC card and error code "64" is sent.

If HOST tries to communicate before an IC card activation, error code "65" is sent.

Note: This command is not implemented in production firmware. It is only implemented in firmware for evaluation.

### 8.9.7  ICC communication 1-2 (T=1)

This command is used when the last data are transmitted. The size of data Host can transmit (C-APDU) is 1000 bytes or less by ICC's data.

px=34H : The IC card's data is 1000 bytes or less.

px=35H : The IC card's data is 1001 bytes or more. ICRW requires transmitting next IC card's data. OST needs to receive the remaining data by using "CI7" command.

px=3FH : ICRW received the S(ABTreq) block from the IC card, so suspended transmission, and deactivated the C card. HOST should stop following data send.

While a power supply is supplied to the card, the ICRW monitors VCC (the power supply line of the card). An error "60" is returned when a power failure is detected.

If ICC does not respond within BWT(Block Waiting Time) or CWT(Character Waiting Time), ICRW deactivates an IC card and error code "63" is sent.

If any other protocol error occurs, ICRW deactivates an IC card and error code "64" is sent.

If HOST tries to communicate before an IC card activation, error code "65" is sent.

Note: This command is not implemented in production firmware. It is only implemented in firmware for evaluation.

### 8.9.8  ICC communication 1-3 / 0-1 (T=1/T=0)

This command is used when receiving the followed data from ICRW.

HOST should send this command repeatedly till the response "px=36H".

px=35H : The IC card's data is 1001 bytes or more. ICRW requires transmitting next IC card's data. HOST needs to receive the remaining data by using "CI7" command.

px=36H : ICRW does not have more transmit IC card's data.

px=3FH : ICRW received the S(ABTreq) block from the IC card, so suspended transmission, and deactivated the IC card. HOST should stop following data send.

While a power supply is supplied to the card, the ICRW monitors VCC (the power supply line of the card). An error "60" is returned when a power failure is detected.

If ICC does not respond within WWT(T=0), BWT(T=1) or CWT(T=1), ICRW deactivates an IC card and error code "63" is sent.

If any other protocol error occurs, ICRW deactivates an IC card and error code "64" is sent.

If HOST tries to communicate before an IC card activation, error code "65" is sent.

Note: This command is not implemented in production firmware. It is only implemented in firmware for evaluation.

### 8.9.9  ICC Warm Reset

ICRW sends a reset pulse, keeping the status of the IC contact activated, then returns response upon receiving  ATR again (Warm Reset). Receivable ATR length is Max. 33 bytes (Including the historical bytes and TS)

This command will take as error when ATR content is not based on such protocol which is supported by this device, ATR from ICC and error code "66" or "69" is sent.

While a power supply is supplied to the card, the ICRW monitors VCC (the power supply line of the card). An error "60" is returned when a power failure is detected.

If ATR receive error is occurred, ICRW initiate the deactivation sequence, error message "61", "63" or "64" is sent. ICRW returns error code "65" if the IC card does not activated.

Time chart of warm reset sequence is as under:

### 8.9.10  ICC automatic communication

This command exchanges data between IC card by protocol T=0 or T=1. Protocol recognized automatically. Set Data to "C-APDU".

Set chipdata ICRW received from ICC to "R-APDU" and transmit HOST. Maximum size of data (C-APDU) ICRW can handle is 1000bytes for T=1 protocol, and 261 bytes for T=0 protocol.

px=34H : The IC card's data is 1000 bytes or less.

px=35H : The IC card's data is 1001 bytes or more. ICRW requires transmitting next IC card's data. HOST needs to receive the remaining data by using "CI7" command.

px=3FH : ICRW received the S(ABTreq) block from the IC card, so suspended transmission, and deactivated the IC card. HOST should stop following data send. (Only T=1 protocol).

While a power supply is supplied to the card, the ICRW monitors VCC (the power supply line of the card). An error "60" is returned when a power failure is detected.

If ICC does not respond within WWT(T=0), BWT(T=1) or CWT(T=1), ICRW deactivates an IC card and error code "63" is sent.

If any other protocol error occurs, ICRW deactivates an IC card and error code "64" is sent.

If HOST tries to communicate before an IC card activation, error code "65" is sent.

When protocol is T=1, If the data for transmitting is 1001 bytes or more, use command "CI5" and "CI6".

Note: This command is not implemented in production firmware. It is only implemented in firmware for evaluation.
