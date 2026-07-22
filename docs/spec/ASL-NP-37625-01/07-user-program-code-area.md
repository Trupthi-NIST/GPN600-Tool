# 7. User program code area

## 7.1  Command list

Table 7-1


| Command | cm | Function | pm | Details of operation |
|---|---|---|---|---|
| INITIALIZE | 30H | Initialize ICRW | 40H | Disable automatic lighting of LED |
| STATUS | 31H | Inquire status | 30H | Status inquiry. Status response is sent back. |
| STATUS | 31H | Card withdraw | 32H | Waiting the card withdraw. |
| READ | 32H | Read Mag.-data | 31H | Transmit the ISO #1 data. |
| READ | 32H | Read Mag.-data | 32H | Transmit the ISO #2 data. |
| READ | 32H | Read Mag.-data | 33H | Transmit the ISO #3 data. |
| READ | 32H | Read Mag.-data | 36H | Clear read buffer. |
| LED-CONT | 33H | LED Off | 30H | Turns LED off. |
| LED-CONT | 33H | LED Red On | 31H | Turns R-LED on. |
| LED-CONT | 33H | LED Green On | 32H | Turns G-LED on. |
| LED-CONT | 33H | LED Blue On | 33H | Turns B-LED on. |
| INFORMATION | 36H | EMV No. | 30H | Transmit the EMV approval number |
| INFORMATION | 36H | Pass counter | 32H | Transmit the card insertion counter value. |
| INFORMATION | 36H | Serial No. | 41H | Transmit the Serial No. |
| INFORMATION | 36H | Model Name | 45H | Transmit the Model Name |
| SWIPE READ | 39H | Enable Read | 30H | Enable Swipe Read |
| SWIPE READ | 39H | Disable Read | 41H | Disable Swipe Read |
| REVISION | 41H | Supervisor Revision | 30H | Transmit the firmware revision of Supervisor program |
| REVISION | 41H | User Revision | 31H | Transmit the firmware revision of user program |
| REVISION | 41H | EMV Revision | 32H | Transmit the Version of EMV code area |
| REVISION | 41H | NFC Som | 36H | Transmit the firmware revision of NFC SoM |
| REVISION | 41H | Display module | 37H | Transmit the firmware revision of Display module |
| REVISION | 41H | User CRC | 3BH | Transmit the firmware CRCC of user program |
| REVISION | 41H | Contact EMVL2 | 41H | Transmit the contact EMVL2 kernel |

Continued in the next page

Table 7-2


| Command | cm | Function | pm | Details of operation |
|---|---|---|---|---|
| ICC CONTROL | 49H | Activate ICC | 30H | To activate IC card and To close the shutter. |
| ICC CONTROL | 49H | Deactivate ICC | 31H | To deactivate IC card. |
| ICC CONTROL | 49H | Status of ICC | 32H | To inquire IC card status. |
| ICC CONTROL | 49H | Communication1-1 | 35H | To transmit continuously data. Extended comm. |
| ICC CONTROL | 49H | Communication1-2 | 36H | To transmit last data. Extended comm. |
| ICC CONTROL | 49H | Communication1-3 | 37H | To require next data. Extended comm. |
| ICC CONTROL | 49H | Warm Reset ICC | 38H | To warm reset IC card |
| ICC CONTROL | 49H | Automatic Communication | 39H | To exchange data between IC card by protocol T=0 or T=1 |
| Switch | 4BH | Area switch | 30H | Switch to Supervisor program code area. |

Continued in the next page

Table 7-3


| Command | cm | Function | pm | Details of operation |
|---|---|---|---|---|
| TIMER SET | 57H | After insertion | 30H | To set up the timer to abandon the read data. |
| TIMER SET | 57H | After withdrawal | 31H | To set up the timer to abandon the read data. |
| TIMER SET | 57H | Read method | 32H | To set up the timer to retain reading method. |
| Performance Log | 66H | Performance Log | 30H | Send the Performance log to HOST. |
| Error log | 66H | Error Log | 31H | Send the Error log to HOST. |
| Clear performance log | 67H | Clear performance log | 31H | Clear log about magnetic head pass counter |
| Clear performance log | 67H | Clear performance log | 32H | Clear log about reading of the magnetic card |
| Clear performance log | 67H | Clear performance log | 33H | Clear log about ICC |
| PIN Operation | 70H | Enter PIN | 30H | Start to scan key code for PIN entry |
| PIN Operation | 70H | Get Key Code for PIN | 31H | Inform the key code for PIN |
| PIN Operation | 70H | Get PIN Block | 32H | Inform the entered PIN block |
| PIN Operation | 70H | Cancel PIN Operation | 33H | Stop to scan key code for PIN entry |
| QR / Bar code Operation | 71H | Start QR Scan | 30H | Start to scan QR/Bar code |
| QR / Bar code Operation | 71H | Read QR Data | 31H | Read QR/Bar code data which is decoded |
| QR / Bar code Operation | 71H | Cancel QR Scan | 32H | Cancel QR/Bar code scanning (forced terminate) |
| Reset | 7AH | Reset | 30H | Reset |

Continued in the next page

Table 7-4


| Command | cm | Function | pm | Detail |
|---|---|---|---|---|
| Contact EMV Level2 | “n” (6Eh) | StoreTerminalCFGdata | “Z” (5Ah) | Register Configuration Info( before EMV process) |
| Contact EMV Level2 | “n” (6Eh) | StartPayment | “A” (41h) | Read the List ofAID(Application ID) supported by ICcard |
| Contact EMV Level2 | “n” (6Eh) | ReadRecord | “B” (42h) | Read Data Record of An application |
| Contact EMV Level2 | “n” (6Eh) | SetEMVConfig | “C” (43h) | Register Configuration Info |
| Contact EMV Level2 | “n” (6Eh) | FirstActionAnalysis | “D” (44h) | Perform EMV Transaction  (Off-line  Authenticaion) |
| Contact EMV Level2 | “n” (6Eh) | SecondActionAnalysis | “E” (45h) | Perform EMV Transaction  (On-line  Authenticaion) |
| Contact EMV Level2 | “n” (6Eh) | Set Date & Time | “6” (36h) | Initial  Setting  of  Date  and  Time |
| Contact EMV Level2 | “n” (6Eh) | EMVMemoryReset | “0” (30h) | Perform memory reset before each EMV processing |
| Contact EMV Level2 | “n” (6Eh) | Magnetic Data Notification | “5” (35h) | Read  Magnetic  Data (DUKPT encrypted) |
| Contact EMV Level2 | “n” (6Eh) | Get EMV Tag Info(for evaluation) | “P” (50h) | Read  EMV　Tag Info  from  Card  Reader |
| Contact EMV Level2 | “n” (6Eh) | Get Transaction Info | “Q” | Notifies the transaction information of contact EMV L2 payment. |
| Contact EMV Level2 | “n” (6Eh) | OfflinePINVerify | “F” | Offline PIN Verification |

Continued in the next page

Table 7-5


| command | cm | Function | pm | Detail |
|---|---|---|---|---|
| Screen Control | “T” (54h) | Initial screen | “0” (5Ah) | Transition to initial screen |
| Screen Control | “T” (54h) | Magnetic stripe read | “1” (41h) | Transition to i Magnetic stripe read screen |
| Screen Control | “T” (54h) | Contact IC | “2” (42h) | Transition to contact IC screen |
| Screen Control | “T” (54h) | NFC | “3” | Transition to NFC screen |
| Screen Control | “T” (54h) | QR/barcode | “4” | Transition to QR/barcode screen |
| Mute command | “M” (4Dh) | Mute | “0” (5Ah) | Audio Mute |
| Mute command | “M” (4Dh) | Unmute | “1” (41h) | Audio Unmute |
| Get signature | “N” (4Eh) | Signature entry | “0” | Start the screen to enter the signature |
| Get signature | “N” (4Eh) | Get the entered signature data | “1” | Get the entered signature data |
| Get signature | “N” (4Eh) | Leaves the signature screen | “2” | Closes the signature input screen. |
| Amount Display | “O” (4Fh) | Amount Display | “0” | Amount display on the screen |
| Playing movie | “P” (50h) | Start playing movie | “0” (5Ah) | Start playing movie |
| Playing movie | “P” (50h) | Stop playing movie | “1” (41h) | Stop playing movie |
| SAM control | “I” (49h) | SAM power on | “0” (5Ah) | To activate SAM (Slot 0) |
| SAM control | “I” (49h) | SAM power on | “1” (41h) | To activate SAM (Slot 1) |
| SAM control | “I” (49h) | SAM power off | “0” (5Ah) | To deactivate SAM (Slot 0) |
| SAM control | “I” (49h) | SAM power off | “1” (41h) | To activate SAM (Slot 1) |
| SAM control | “I” (49h) | SAM communication | “0” (5Ah) | To exchange data (Slot 0) |
| SAM control | “I” (49h) | SAM communication | “1” (41h) | To exchange data (Slot 1) |

Continued in the next page

Table 7-6


| command | cm | Function | pm | Detail |
|---|---|---|---|---|
| NFC/SoM Operation ( “c” ) | “Q” (51h) | NFC command transmission | “0” (5Ah) | NFC command communication (synchronous) |
| NFC/SoM Operation ( “c” ) | “Q” (51h) | NFC command transmission | “1” (41h) | NFC command transmission (Aynchronous) |
| NFC/SoM Operation ( “c” ) | “Q” (51h) | NFC command transmission | “2” (42h) | NFC response reception (Aynchronous) |

Notes. Do not use any other codes than those shown by this table.

## 7.2  Status code

## 7.3  Error code

Table 7-7


| error code | Meaning |
|---|---|
| "00" |  |
| "01" | Un-defined command |
| "02" | Command execution is impossible. |
| "03" | Hardware is not present. |
| "04" | Command data error |
| "07" | Incomplete at intake and/or withdraw (except error "08" and "09") |
| "08" | Time-out at intake (completed reading at least one magnetic data) |
| "09" | Time-out at Intake and/or withdraw |

Table 7-8


| error code | Meaning |
|---|---|
| "20" | Card has not been read yet or other errors |
| "21" | No Start sentinel |
| "22" | VRC error |
| "23" | No End sentinel.  Too many data |
| "24" | LRC error |
| "27" | SS-ES-LRC card |

Table 7-9


| error code | Meaning |
|---|---|
| "60" | Abnormal condition was found on the power-line (Vcc) of ICC. |
| "61" | The receiving error of ATR. |
| "63" | IC card communication error (IC card does not respond) |
| "64" | IC card communication error (Other than "63") |
| "65" | HOST sends command for IC card communication before receiving ATR. |
| "66" | Tried to communicate with IC card not supported in ICRW. |
| "69" | IC card returned ATR which does not match EMV |
| "70" | F-ROM write error |
| "71" | CRC error of User program code area |
| "72" | EEPROM operation error |
| "74" | Security error |

Table 7-10


| error code | Meaning |
|---|---|
| “D0” | Device error(for QR code reading) |
| “D1” | QR code buffer over error |
|  |  |

Table 7-11


| Error Code | Description |
|---|---|
| “C0” | PIN verification failed |
| “C4” | Timeout error of PIN entering |
| "C5" | Invalid Parameter for EMV processing |
| "C6" | Out of memory for EMV processing |
| "C7" | Processing error due to Non-EMV level2 related issue (such as IC communication) |
| "C8" | EMVTransaction error Returns Error Code generated by EMV kernel as form of 2-bytes data. (IC card ATR reset failure on StartPayment Command returns 0x0000) |
| "C9" | DUKPT Transaction counter overflow |
| "CA" | DUKPT Encryption error |
| "CD" | Unexectable application was selected on ReadRecord |
|  |  |
| “E3” | PIN value is all 0 |
| “E4” | PIN verification failed for reasons other than PIN mismatch |
| “E5” | AID error by blocked card |
|  |  |
| “A2” | NFC module non-response error |
| “A3” | NFC module communication(no ACK) error |
|  |  |
|  |  |
