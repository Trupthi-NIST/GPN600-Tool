# 9.  Explanation of error code

Every error status can be cleared by procedure of (Re-Start by initialize to complete normal). Also, eliminating the cause (i.e.: taking card out of ICRW) clear the error status. In this case, uses Status request command and confirm before next step that no error code remain.

## 9.1  Error in communication soft

"01"	Meaning : 	To show command parameter error.

Clear  :	Cleared by receiving command with correct parameter.

"02"	Meaning : 	To show that un-executable command was received.

Cf. Receiving read command while card is not staying inside the ICRW.

Clear  :	Cleared by receiving executable command.

"02"	Meaning : 	To show that ICRW executes Supervisor program code area.

(Initialize command only on supervisor mode)

"03"	Meaning: 	To shows that the command to the hardware that does not exist was received.

Clear:  	Cleared by receiving correct commands to the hardware that exists.

"04"	Meaning : 	To show that error data was included in command.

Clear  :	Cleared by receiving command including correct data.

"07"	Meaning :	To show that time-out at intake and ICRW has not completed taking in a card.

Or to show that time-out at withdraw and rear sensor is turned off.

"08"	Meaning :	To show that time-out at intake and ICRW has completed reading at least one

magnetic data.

"09"	Meaning :	To show that time-out at intake after a front sensor is turned off.

Or to show that time-out at withdraw after rear sensor is turned on.

## 9.2  Error in reading

"20"	Meaning : 	To show that the magnetic data has not been read. (or reading data buffer is clear)

"21"	Meaning : 	To show that there was no start sentinel to synchronize with.

"22"	Meaning : 	To show that there was parity error on reading data.

"23"	Meaning : 	To show that there was no end sentinel to terminate the data block.

The data block has more data than that specified in ISO.

"24"	Meaning : 	To show that error was found at LRC code.

"25"	Meaning : 	To show that the requested track has no magnetic data.

(In other words, there was magnetic data on other track.)

"27"	Meaning : 	To show that there was no data block about magnetic data.

(Only Start-sentinel, End-sentinel ,and LRC)

## 9.3  Error in Power failure

"30"	Meaning :	To show that ICRW has detected power failure

Clear :	No way. After finishing using a capacitance power, ICRW will stop a function.

Before ICRW stops a function, when a main power supply returns normally,

ICRW continues maintaining this state. An initial command can cancel this error state.

## 9.4  Error on ICC handling

"60"	Meaning :   	To show that there found abnormal condition on the power-line (Vcc) of ICC.

ICRW disconnects ICC automatically.

Clear :	- Metal card (Ask customer to remove the card.)

- Defect chip card ((Ask customer to remove the card.)

- Vcc short to GND (Ask customer to remove the card and repair.)

- RES turn on and Host should use IC power on command, "CI0".

"61"	Meaning : 	The receiving error of ATR. ICRW has disconnected already.

- No ATR (TS is not received from 370 clock cycle and 42100 clock cycle after time set RST to High).

- Parity error on ATR.

- ATR interval time between two consecutive characters is over 9600etus.

- ATR duration over 19200etus.

- TCK error on ATR.

- ATR length is longer than 64 byte (not include TS).

- TS is neither 3FH nor 3BH

Clear :	- No chip card. (Ask customer to remove the card)

- Defect chip card. (Ask customer to remove the card.)

- Contact broken. (Ask customer to remove the card and repair.)

"63"	Meaning : 	In case T=1 cards, after ATR receiving, IFS exchange is failed. ICRW detects time out.

During communication with IC card, ICRW detects time out (WT, CWT or BWT).

ICRW disconnected the IC card.

Clear :	Defect chip card. (Ask customer to remove the card.)

Non ISO-standard card. IFSresp receiving error (Ask customer to remove the card.)

"64"	Meaning : 	In case T=1 cards, after ATR receiving, IFS exchange is failed. ICRW detects

protocol error. To show that there is protocol error. (other than "63")

T=0 IC card:

- 5 parity errors in received from IC card.

- 5parity errors in transmitting mode to IC card.

- Status byte error (SW1 is different from 6xH or 9xH).

- Procedure byte error (Procedure bytes is different from INS, Not INS, 60H, 61H or 6CH).

T=1 IC card:

- Bad NAD (NAD is different from 00H)

- Bad PCB

- Bad EDC

- Parity error

Clear :	Defect chip card. (Ask customer to remove the card.)

"65"	Meaning : 	Host tried to communicate with IC card without card activation.

ICRW has disconnected already.

Clear :	Host should activate ICC command before communication.

"66"	Meaning : 	ICRW tried to activate with IC card, but the card returned ATR, which is not supported.

ICRW has disconnected already.

This error is returned with "CI03", "CI05", "CI06" or "CI08".

Clear :	Ask customer to remove the card.

"69"	Meaning : 	ICRW tried to activate with IC card, but the card returned ATR, which does not match EMV

ICRW has disconnected already. This error is returned with "CI0", "CI00"

Clear : 	Host try other activates command "CI03", "CI05", "CI06" or "CI08".

Or Ask customer to remove the card.

## 9.5  Error on F-ROM written mode

"70"	Meaning : 	Failure on Flash ROM write / erase operation.

Clear  :	Replaceing PCB.

"71"	Meaning : 	User program area is wrong. (CRC error)

Clear  :	Execute the download again by the correct file.

## 9.6  Error on EEPROM operation

"72"	Meaning :	Failure on EEPROM operation.

Clear :	replacing PCB.

## 9.7  Error on EMV Level 2 operation


| C5 | Meaning | Attached data in EMV L2 command is invalid |
|---|---|---|
| C5 | Reset by | Send legitimate command with proper data |


| C6 | Meaning | Not enough memory in Card Reader |
|---|---|---|
| C6 | Reset by | Reset memory for EMV transaction |


| C7 | Meaning | EMV L2 commands is not executed in order / An error occurred when reading IC card data |
|---|---|---|
| C7 | Reset by | Eject & re-insert IC card and re-start process from StartPayment command |


| C8 | Meaning | EMV L2 transaction error by other reason than C5,C6,C7 |
|---|---|---|
| C8 | Reset by | Check IC card if it is suitable for use / Contact vendor for investigation & repair |


| C9 | Meaning | Transaction Counter in Key Serial Number overflowed during DUKPT Encryption |
|---|---|---|
| C9 | Reset by | Inject new key for DUKPT encryption |


| CA | Meaning | An error occurred during DUKPT encryption / DUKPT Key (IPEK) is not injected |
|---|---|---|
| CA | Reset by | Inject new key for DUKPT encryption |


| CD | Meaning | Can not find AID to start application |
|---|---|---|
| CD | Reset by | Re-enter AID by following procedure on Chapter 4.2 |


| E5 | Meaning | Can not start application / No valid AID and other AID is blocked by Card |
|---|---|---|
| E5 | Reset by | The card In use is Invalid. Fall back to Magnetic Stripe Transaction or eject Card to terminate transaction. |
