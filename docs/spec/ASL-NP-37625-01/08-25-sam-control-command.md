# 8.25  SAM control command

The device has two SAM sockets (Slot 0, Slot 1), and each socket must be specified for execution.

### 8.25.1  SAM power on

To activate SAM, power (VCC) and clock (CLK) are supplied and reset (RST) is released.

Slot = 30H : SAM socket slot 0

Slot = 31H : SAM socket slot 1

ICRW supplies with +5V to VCC.

Also, Answer To Reset (ATR) from SAM is received and transmitted to HOST.

Receivable ATR length is Max. 65bytes (Including the historical bytes and TS)

When content of ATR is not based on such protocol which is supported by ICRW, Negative response with ATR data from SAM and error code "66" or "69" will be sent back and ICRW will deactivate the SAM.

An error code "60" is returned when a power failure is recognized while a power supply is supplied to the card.

If ATR should not be received within 370~42100clk after supply of RST, ICRW initiate the deactivation sequence, error message "61" is sent.

### 8.25.2  SAM power off

This deactivates SAM.

Slot = 30H : SAM socket slot 0

Slot = 31H : SAM socket slot 1

Time chart of deactivating SAM is as under:

### 8.25.3  SAM communication

Slot = 30H : SAM socket slot 0

Slot = 31H : SAM socket slot 1

This exchanges data between SAM by protocol T=0 or T=1. Protocol recognized automatically. Set Data to "C-APDU". About C-APDU format, see ANNEX 4. Set chip data ICRW received from SAM to "R-APDU" and transmit HOST.

Maximum size of data (C-APDU) ICRW can handle is 1000 bytes for T=1 protocol, and 261 bytes for T=0 protocol.

While a power supply is supplied to the SAM, the ICRW monitors VCC (the power supply line of the SAM). An error "60" is returned when a power failure is detected.

If SAM is not supporting protocol T=0 nor T=1, error code "62" is sent.

If any other protocol error occurs, error code "64" is sent.
