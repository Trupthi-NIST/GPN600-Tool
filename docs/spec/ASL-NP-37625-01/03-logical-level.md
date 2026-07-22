# 3.  Logical level

Hereafter, the card reader unit is referred as "ICRW", and also host unit is referred as "HOST"

After the power is turned on, ICRW judges baud rate automatically at the reception of the first command.

Baud rate can't change until restarting the ICRW (power cycle or reset).

## 3.1  Transmission / Control Specification

USB standard		USB Revision 2.0　(full speed 12Mbps)

Endpoint            	EP0: control transfer  64 bytes

EP1: Interrupt in	  64 bytes

EP2: Interrupt out	  64 bytes

Self-Powered Device

Vendor Identifier	077A(hex)

Product Identifier	1105 (hex)

Manufacturer strings	‘NIDEC SANKYO CORPORATION’

Product strings	‘TPM100-94A0’         : in User program code area

‘Supervisor’	: in Supervisor program code area

Device Class		HID (Human interface Device) 1.11

HID Report format	Vendor Defined

Report size	64bytes

Report ID (R-ID)	FFH : Full length report with following report

04H : Single report or end report

R-ID	  Data 63 bytes

Report ID 1byte + Data 63bytes = 1packet

## 3.2  Transmission control method

Command / Response method

ICRW executes particular operation according to text (command) received from HOST then reports result of execution to HOST.

## 3.3  Transmission format and characters

Command / Response layer


| LEN(2bytes) | Length of command, response or 'DLE,EOT' |
|---|---|
| Command/ Response | Data body. In case the length of transmission data exceeds 63 bytes, it divides into two or more packets. |
| DLE,EOT(10H,04H) | Cancel command |

## 3.4  Format and meaning of TEXT

### 3.4.1 ICRW

HOST sends command to ICRW and instruct operation. Command is followed by data necessary for operation.

ICRW sends result of execution as response.

1) Command (from HOST to ICRW)

This is a transmission format that HOST commands ICRW.

The first character should be "C"(=43H).

There are commands with data part and without data part.

2) Positive response (form ICRW to HOST)

This is a transmission format that ICRW informs HOST of the proper completion of command execution.

The first character should be "P"(=50H).

There are positive responses with data part and without data part.

In this format cm and pm returns the same values which were received with command transmission.

In case of the IC card command, parameter code, pm, given with the response message is not always

the same as the one sent with the command message.

3) Negative response (from ICRW to HOST)

This is a transmission format that ICRW informs HOST of the abnormal completion of command execution.

The first character should be "N"(=4EH).

There are negative responses with data part and without data part.

In this format cm and pm returns the same values which were received with command transmission.

### 3.4.2 NFC device

HOST sends command to NFC device through ICRW. Command is followed by data necessary for operation.

NFC sends result of execution as response.

1) Command (from HOST to NFC)

This is a transmission format that HOST commands NFC.

The first character should be "c"(=63H).

There are commands with data part and without data part.

2) Positive response (form NFC to HOST)

This is a transmission format that NFC informs HOST of the proper completion of command execution.

The first character should be "p"(=70H).

There are positive responses with data part and without data part.

In this format cm and pm returns the same values which were received with command transmission.

In case of the IC card command, parameter code, pm, given with the response message is not always

the same as the one sent with the command message.

3) Negative response (from NFC to HOST)

This is a transmission format that NFC informs HOST of the abnormal completion of command execution.

The first character should be "n"(=6EH).

There are negative responses with data part and without data part.

In this format cm and pm returns the same values which were received with command transmission.

## 3.5  Transmission protocol

1)  Ordinary operation

2)  Irregular operation and back-up

3) Cancel command (User program code area only)

Whenever receiving "DLE,EOT" characters, ICRW stops current execution command right away, and sends "DLE,EOT". Then ICRW wait for next command.

If "DLE,EOT" command is received during response transmission, the ICRW returns to command receive mode after completion of current response.

## 3.6  Transmission control method

1) Power-on-reset

After power-on-reset , ICRW starts the communication from the action of Plug-and-Play waiting.

2) LED blinking after reset (User program code area only)

When the reset-operation was finished in normal, The LED of ICRW blinks in green.

If ICRW received a command for initializing, It stops blinking.

3) Data gap

During the receiving mode, if Time-out(250ms) occurred, ICRW considers that the reception of the text character is completed.
