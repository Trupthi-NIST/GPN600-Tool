# 6.  Command explanation of Supervisor program code area

## 6.1  Initialize command

Execute this command whenever power is turned on or after switch from User program code area. ICRW determines text configuration.

Positive response doesn't exit in Initialize command in this area. Surely return error code "02" of negative response.

## 6.2  Revision command

pm=30H : Indicates Supervisor program code area's firmware revision in positive response.

Ex) "1234-01A"  (The length of data = 8 bytes)

pm=3AH : Indicates Supervisor program code area's CRCC value in positive response.

Ex) "0123"  (The length of data = 4 bytes)

## 6.3  Download command

Execution of this command rewrites program in the User program code area by downloading from HOST.

This command is used in case to write latest firmware.

NIDEC INSTRUMENTS supply the download data file with the specific format.

Please send each line of the download file with this command.

pm=30H:	Erase current User program code area.

Need to execute first to execute download.

Error "70" arise in case Erase isn't executed normally.

This error relates to board degradation. Need to change the board.

pm=31H:	Write download data (Fixed length 176bytes or 12bytes).

Error "70" arise in case Write isn't executed normally.

Repeat the download again (from pm=30H).

pm=32H:	Execute the CRC check of User program code area and confirm it's condition.

Error "71" arise in case CRC check is wrong.

Repeat the download again (from pm=30H).

pm=33H:	Inquire download count

This command reports the download count as four digit of ASCII decimal number ("0000" to "9999"). After the download counter reaches 9,999 times, it always returns "9999".

Max. 1,000 times download is guaranteed by CPU on ICRW.

pm=34H: Download attestation

A supervisor checks the right download file. When this command is not executed or the response of

negative is returned, download cannot be performed.

Structure of the file for downloading

Rev1234-01A [CRLF]                                        <= NIDEC INSTRUMENTS revision Header

CJ41xxxxxxx[CRLF]                                         <= Download attestation

CJ0 [CRLF]                                                 <= Erase command.

CJ1xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx(176bytes) [CRLF]    <= transmit download data

:                                                           :

CJ1xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx(176bytes) [CRLF]        :

CJ1xxxxxxxxxxxx(12bytes) [CRLF]                                 :

:

CJ1xxxxxxxxxxxx(12bytes) [CRLF]                                 :

CJ1xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx(180byte) [CRLF]       :Signature data1

CJ1xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx(180byte) [CRLF]       :Signature data2

CJ1xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx(152byte) [CRLF]           :Signature data3

CJ2[CRLF]                                                 <= CRC check command

(EOF)                                                      <= End of File

(CTRL-Z(1AH) code is not added at the EOF)

The flow chart of the download procedure

(1) Execute the Initialize command.

(2) If response is "N0@02", the program in "Supervisor Program Area" is execute and move to (4).

(3) If response is not "N0@02", Change to the "Supervisor program code area" by using "Switch command"

and restart from (1).

(4) Characters are read from the 2nd line of the Download file that NIDEC INSTRUMENTS supplies for line by line.

(5) If Host finds EOF then move to (8).  Downloading is completed.

(6) The characters read by (3) are sent to ICRW as a command.

(7) If ICRW detected positive response, repeat (4).

If ICRW detected negative response, downloading is failure.

(8) Turn off the ICRW. Or Change to "User program code area" by using "Switch command".

(9) Execute "Initialize command".

Caution:

Please do not shut the power off or disconnect the interface line while downloading.

If the download process is aborted, the ICRW might detect tamper as wrong firmware. In this case, the download process can be executed again but the ICRW doesn’t work any more (responds 74 error to all the command) after download process is finished.

* Even if the ICRW becomes this tamper-detect state, this state can be recovered by the special tool provided by NIDEC INSTRUMENTS.

## 6.4  Switch command

Execute the integrity check of User program code area.

Switch the control to User program code area from Supervisor program code area in case of normal.

Error "71"or"74" arise and not switch to the User program code area, in case the integrity check is failure.

Repeat the download again.

Note : Start from Initialize command of User program code area after the switch is completed.

## 6.5  Command – Error matrix
