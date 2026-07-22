# 8.18  PIN Operation command

### 8.18.1  Enter PIN

Start to enter PIN. PIN can be set the number of digits from 4 to 12.

It is not able to start PIN entrance when this function or another function (QR/Bar code scan , Amount enter or NFC read) is running.

This command displays the PIN entering screen. The screen display ends if following cases.

"Enter" pressed

"Cancel " pressed

the Cancel PIN Operation command executed

No input for 60 seconds after the previous PIN entry

In addition, if pressing "Clear" code on the PIN entry screen, the input numbers are cleared and then the PIN entry can be continued.

mode: Random display of key code

enable：0x01

disable：0x00

If the random key code display is enable, the number key placement will be random. However, the "CANCEL" key is fixedly arranged. In addition, the random placement of the number keys is performed each time this command is executed, and the placement of the number keys is not changed during the PIN enter operation.

PIN digits: Specify the number of digits of the PIN to be entered. (from 0x04 to 0x0C)

### 8.18.2  Get Key Code for PIN

By executing this command, the following key code (1 byte) will be notified when a key code is entered.

If 1 sec passes without pressing the key code after executing this command, "0x0A" is returned in the Positive response.

In addition, the Timeout error (C4) will be notified in the response of this command in the following case.

- 1 minute has passed without pressing a key code since the Enter PIN command was executed

- 1 minute has passed without pressing next key code (include "Cancel") since the previous key code was pressed

[data]


| Key code | Meaning |
|---|---|
| 0x20 | Entered the key number from ‘0’ to ‘9’ |
| 0x16 | Backspace |
| 0x18 | Entered the key code “Enter” |
| 0x19 | Entered the key code “Cancel” |
| 0x23 | Entered the key code  “ # ” |
| 0x2A | Entered the key code  “ * ” |
|  |  |
| 0x0A | Nothing the entered key code |

Note:

If accepting the key re-entry after receiving the Cancel key code or Timeout error(C4), re-execute the Enter PIN command and then execute this command.

### 8.18.3  Get PIN Block

This command notifies the PIN block which is encrypted under DUKPT

This command should be executed within 1minute after the "ENTER" key code pressed.

Regarding this command, refer to the security specifications.

Note: If no PIN and PAN data exists in the ICCR, an error 02 or 04 is returned.

Response data

Figures in ( ) represents length in bytes


| Key serial number (10) | DUKPT Encrypted  PIN Block Data (8) | MAC value (8) |
|---|---|---|

[PIN Block Format ( ISO9564 Format 0] ]

Bit


| 1 | 5 | 9 | 13 | 17 | 21 | 25 | 29 | 33 | 37 | 41 | 45 | 49 | 53 | 57 | 61 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C | N | P | P | P | P | P/F | P/F | P/F | P/F | P/F | P/F | P/F | P/F | F | F |


|  | Value(4bits binary) |
|---|---|
| C | 0000（Hex ‘0’） |
| N | PIN digits number 0100～1100（Hex ‘4’～’C’） |
| P | Entered PIN value 0000～1001（Hex ‘0’～’9’） |
| P/F | PIN Value or Fill digits(1111) |
| F | Fill digits(1111) |

Note:

If it is necessary to restart the PIN entry operation after executing this command, start again from Enter PIN command.

### 8.18.4  Cancel PIN Operation

This command forcibly terminates the acceptance of PIN entering. Besides, the PIN number which has been entered is deleted.
