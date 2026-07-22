# 8.17  Contact EMV Level 2 command

### 8.17.1  StoreTerminalCFGdata


| Command | “C” | 6EH | 5AH | Command Data |  |  |  |  |  |  |  |
|---|---|---|---|---|---|---|---|---|---|---|---|
|  |  |  |  |  |  |  |  |  |  |  |  |
| Positive response | “P” | 6EH | 5AH | st1 | st0 |  |  |  |  |  |  |
|  |  |  |  |  |  |  |  |  |  |  |  |
| Negative response | “N” | 6EH | 30H | er1 | er0 |  |  |  |  |  |  |

StoreTerminalCFGdata transmits to Card Reader a set of Terminal Configuration that is used by EMV kernel at the start of  transaction .

This command must be executed before ReadRecord command.

[Data format] :  figures in ( ) represents length in bytes

Command data

Configuration Information takes following form:


| Tag (2) | Length (1) | Value (Length) | Trailing TLV Tag |
|---|---|---|---|

Note：

Tag takes form of fixed length of 2bytes. Single Tag information must not exceed size of 255 bytes.

Card Reader notifies “C5” error when Command data’s length is invalid or entire data is missing.

Card Reader does not hold Following Configuration Info unless those Tag Info is expressly defined.

< Details of Configuration Info >

Essential Information

Following Tag Values are essential to EMV transaction and must be set.


| Tag Name(hex) | Meaning of Tag | Tag Value (size: byte)     (type) |  |
|---|---|---|---|
| 9F33 | Terminal Capabilities | 3 | Binary |
| 9F35 | Terminal Type | 1 | Binary |
| 9F40 | Additional Terminal Capabilities | 5 | Binary |
| 9F1A | Terminal Country Code | 2 | Binary |
| 5F57 | Account Type | 1 | Binary |
| 9F41 | Transaction Sequence Counter | 2-4 | Binary |
| 5F2A | Transaction Currency Code | 2 | Binary |
| 5F36 | Transaction Currency Exponent | 1 | Binary |
| 9F16 | Merchant Identifier | 15 | Binary |
| 9F1C | Terminal Identification | 8 | Binary |

### 8.17.2  StartPayment


| Command | “C” | 6EH | 41H | Command Data |  |  |  |
|---|---|---|---|---|---|---|---|
|  |  |  |  |  |  |  |  |
| Positive response | “P” | 6EH | 41H | st1 | st0 | Response Data |  |
|  |  |  |  |  |  |  |  |
| Negative response | “N” | 6EH | 41H | er1 | er0 |  | Kernel error code (ascii 2bytes) |

StartPayment Returns the List of Application ID (AID) supported by the IC Card.

[Data format] : figures in ( ) represents length in byte

Command data


| Number of AIDs  (1) | AIDInfo1 (*1) (max 19) | AID Info 2 (max 19) | ・・・・Last AID Info |
|---|---|---|---|

Note:

Command notifies host “C5” error when command data length is Invalid

*1) AID Information


| Priority of  AID (1) | Additional Condition (1) | Length of  AID (1) | AID Value (Length of AID) |
|---|---|---|---|

Additional Condition  ： 0x00 Complete Match , 0x01 Partial Match

Length of AID ： Length of AID portion for matching (5-16 bytes)

Response data

Response is consists of Supported Application Data.

Format:


| Tag(AID) (2bytes) | Length Of AID (1byte) | AID(Length of AID) |
|---|---|---|
| Tag(Label) (2bytes) | Length of Application Label(1byte) | Application Label |
| Tag(API) (2bytes) | Length of API(1byte) | Application Priority Indicator |

Tag(AID):  0x0084 or 0x004F

Tag(Label): 0x0050

Tag(API):  0x0087

Those 3 types of Tag Information are iterated by Number of supported Applications.

Some Application have only Tag(AID) data  and other Tags are omitted.

Note:

The error codes that return the kernel error code: C5, C7, E5

### 8.17.3  ReadRecord

ReadRecord starts up an application of selected AID and reports application data record of selected AID to host.

It reports an error code when selected application was unable to start up.

Notifies the host device of the application data record obtained from the IC card according to the Tag value specified by the host device.

Command data

[Data format] : figures in ( ) represents length in byte


| Application Version (2bytes) | AID Tag Info (2 Bytes) | Length of AID (1) | Supported AID (Length of AID) | Additional Condition (1) | Number of tags to request notification (1) | Tag 1 (2) | …Tag N (2) Trailing |
|---|---|---|---|---|---|---|---|

Application Version ： (Big Endian)

AID Tag Information： Tag Number that corresponds to selected AID(Notified by StartPayment) (Big Endian）

Length of AID  ： Length of AID portion for matching (5-16 bytes)

Additional Condition  ： 0x00 Complete Match, 0x01 Partial Match

Note：

Application Version is the value of 9F09.

If the tag value to be notified is 1 byte, it should be 2 bytes data. (Example: If Tag is 5A, set 0x00, 0x5A)

ReadRecord notifies host “C5” error when command data length is Invalid

Response data

[Data format] : Figures in ( ) represents length in byte


| Overall length of obtained data from ICC (2) | Obtained TLV Data from ICC | Key serial number (10) | Length of DUKPT Encrypted data  (1) | DUKPT Encrypted Data | Reserved (filled with 0x00) (8) |
|---|---|---|---|---|---|

Format of ICC data


| Tag (1or 2) | Length (1) | Value (Length) | Trailing Tag data (TLV format) |
|---|---|---|---|

Note: If the tag output length is less than 2 bytes, the tag will be output as 1 byte.

(Reference) < Tag Number and Corresponding Data Size  >


| Tag Number (hex) | Definition of Tag | Corresponding Data Size (size: byte)     (type) |  |
|---|---|---|---|
| 50 | Application Label | 1-16 | Binary |
| 5F24 | Application Expiration Date | 3 | Binary |
| 5F25 | Application Effective Date | 3 | Binary |
| 5F2A | Transaction Currency Code | 2 | Binary |
| 5F34 | Application PAN Sequence | 1 | Binary |
| 82 | AIP (Application Interchange Profile) | 2 | Binary |
| 84 | DF (Dedicated File) Name | 5-16 | Binary |
| 8E | CVM (Cardholder Verification Method) List | 10-20 | Binary |
| 8F | Certification Authority Public Key Index | 1 | Binary |
| 9F07 | AUC (Application Usage Control) | 2 | Binary |
| 9F08 | Application Version Number Card | 2 | Binary |
| 9F09 | Application Version Number Terminal | 2 | Binary |
| 9F0D | Issuer Action Code Default | 5 | Binary |
| 9F0E | Issuer Action Code Denial | 5 | Binary |
| 9F0F | Issuer Action Code Online | 5 | Binary |
| 9F16 | Merchant Identifier | 15 | Binary |
| 9F1A | Terminal Country Code | 2 | Binary |
| 9F1C | Terminal Identification | 8 | Binary |
| 9F1E | IFD (Interface Device) Serial Number | 8 | Binary |
| 9F33 | Terminal Capabilities | 3 | Binary |
| 9F35 | Terminal Type | 1 | Binary |
| 9F36 | ATC (Application Transaction Counter) | 2 | Binary |
| 9F41 | Transaction Sequence Counter | 2-4 | Binary |

Followings are  subject of DUKPT Encryption

< Encrypted Data (IC Card Magnetic Equivalent Data) >


| No. | Item | Type | Size | Description |
|---|---|---|---|---|
| 1 | ISO Track1 Data Length | Binary | 1 | Fixed to 0x00 |
| 2 | ISO Track1 Data | Ascii | 0 | Nonexistent |
| 3 | ISO Track2 Data Length | Binary | 1 | ISO Track2 data size in hexadecimal |
| 4 | ISO Track2 Data | Ascii | 0～37 | ISO Track2 data in ASCII ASCII Converted Value of Tag57(Track2 Equivalent Data) |
| 5 | ISO Track3 Data Length | Binary | 1 | ISO track3 Data Size in hexadecimal. |
| 6 | ISO Track3 Data | Ascii | 0～107 | ISO track3 Data in ASCII |
| 7 | Padding | Binary | 1～8 | Last Byte： Padding length Other ： Random Number |

Note：

Card Reader will not report a Tag Information which is nonexistent on current transaction.

Host’s Receive buffer for Response Data should have size of more than 1K bytes.

The error codes that return the kernel error code: C7, C8

### 8.17.4  SetEMVConfig

SetEMVConfig registers essential information for transaction after ReadRecoed command based on application data record that obtained from IC card.

[Data format] : Figures in ( ) represents length in bytes.

Command data


| Fixed Data (12) | Tag Information (Variable, see below) | Trailing Tag in TLV format |
|---|---|---|

Description of fixed data (all in binary form)


| Parameter | (size: byte) | Description |
|---|---|---|
| Amount | 6 | Transaction amount |
| Amount(Other) | 6 | Transaction amount(other) |

Note:

Amount and Amount(other) are BCD code.

Format of Tag Information


| Tag (2) | Length (1) | Value (Length) |
|---|---|---|

Note：

Data Length of value is 0~255 bytes.

SetEMVConfig notifies host “C5” error when command data length is Invalid

Tag Information which registered by SetEMVConfig


| TagValue (hex) | Parameter | (size: byte)     (type) |  |
|---|---|---|---|
| 9F1B | Floor limit | 4 | Binary |
| 9F49 | Default DDOL | 3 | Binary |
| DF1E | TAC-Default | 5 | Binary |
| DF1F | TAC-Denial | 5 | Binary |
| DF20 | TAC-Online | 5 | Binary |
| DF1C | Maximum Target Percentage to be used for Biased Random Selection | 4 | Binary |
| DF1D | Target Percentage to be used for Random Selection | 4 | Binary |
| DF21 | Threshold Value for Biased Random Selection | 4 | Binary |
| FFA1 | CAPK RID | 5 | Binary |
| FFA2 | CAPK index | 1 | Binary |
| FFA3 | CAPK modulus | 248 max | Binary |
| FFA4 | CAPK exponent(0x03 or 0x10001) | 1 or 3 | Binary |
| FFA5 | Hash value(SHA1) | 20 | Binary |

### 8.17.5  FirstActionAnalysis

FirstActionAnalysis judges transaction on offline state and notify host that result (Approved, Denied or Go Online)

Notifies the host device of the application data record obtained from the IC card according to the Tag value specified by the host device.

[Data format] : Figures in ( ) represents length in bytes

Command data


| n_ARQC Number of tags to request notification (Go Online)  (1) |
|---|
| Tag(2) |
| …. |
| n_TC Number of tags to request notification (Approved) (1) |
| Tag (2) |
| … |
| n_AAC Number of tags to request notification (Declined) (1) |
| Tag (2) |
| … |

Response data


| Transaction Result(1) | Key serial number (10) | Length of DUKPT Cryptogram (ICC data) (2) | Obtained ICC data(DUKPT encrypted) (Length of DUKPT Cryptogram) | Reserved Filled with 0x00 (8) |
|---|---|---|---|---|

Transaction Result

TC  	： 01h

AAC	： 02h

ARQC	： 03h

ICC data

DUKPT Encrypted ICC data and its length will be attached to Command Response. See below table for detailed Tag Information.

ICC Data Format(for single tag)


| Tag (1or2) | Length (1) | Value (Length) | ・・・Trailing Tag Info |
|---|---|---|---|

Note: If the tag output length is less than 2 bytes, the tag will be output as 1 byte.

(Reference)< Detailed Tag Value and its data size and data type >


| Tag Value (hex) | Detail of Tag | Attached ICC data |  | Data Presence on Each Result |  |  |
|---|---|---|---|---|---|---|
| Tag Value (hex) | Detail of Tag | Size (bytes) | Type | ARQC | TC | AAC |
| 50 | Application Label | 1-16 | Binary | 〇 | 〇 | 〇 |
| 57 | Track2 Equivalent Data | 1-37 | Ascii | 〇 | 〇 | 〇 |
| 5A | APPLICATION　PAN | up to 10 | Binary | 〇 | 〇 | 〇 |
| 5F24 | Application Expiration Date | 3 | Binary | 〇 | 〇 | 〇 |
| 5F25 | Application Effective Date | 3 | Binary | 〇 | 〇 | 〇 |
| 5F2A | Transaction Currency Code | 2 | Binary | 〇 | 〇 | 〇 |
| 5F34 | Application PAN Sequence | 1 | Binary | 〇 | 〇 | 〇 |
| 82 | AIP (Application Interchange Profile) | 2 | Binary | 〇 | 〇 | 〇 |
| 84 | DF (Dedicated File) Name | 5-16 | Binary | 〇 | 〇 | 〇 |
| 8E | CVM (Cardholder Verification Method) List | 10-20 | Binary | 〇 | 〇 | 〇 |
| 8F | Certification Authority Public Key Index | 1 | Binary | 〇 | 〇 | 〇 |
| 95 | Terminal Verification Results | 5 | Binary | 〇 | 〇 | 〇 |
| 9A | Transaction Date | 3 | Binary | 〇 | 〇 | 〇 |
| 9C | Transaction Type | 1 | Binary | 〇 | 〇 | 〇 |
| 9F02 | Amount, Authorised | 6 | Binary | 〇 | 〇 | 〇 |
| 9F03 | Amount, Other | 6 | Binary | 〇 | 〇 | 〇 |
| 9F07 | AUC (Application Usage Control) | 2 | Binary | 〇 | 〇 | 〇 |
| 9F08 | Application Version Number Card | 2 | Binary | 〇 | 〇 | 〇 |
| 9F09 | Application Version Number Terminal | 2 | Binary | 〇 | 〇 | 〇 |
| 9F0D | Issuer Action Code Default | 5 | Binary | 〇 | 〇 | 〇 |
| 9F0E | Issuer Action Code Denial | 5 | Binary | 〇 | 〇 | 〇 |
| 9F0F | Issuer Action Code Online | 5 | Binary | 〇 | 〇 | 〇 |
| 9F10 | Issuer Application Data | 0-32 | Binary | 〇 | 〇 | 〇 |
| 9F16 | Merchant Identifier | 15 | Binary | 〇 | 〇 | 〇 |
| 9F1A | Terminal Country Code | 2 | Binary | 〇 | 〇 | 〇 |
| 9F1C | Terminal Identification | 8 | Binary | 〇 | 〇 | 〇 |
| 9F1E | IFD (Interface Device) Serial Number | 8 | Binary | 〇 | 〇 | 〇 |
| 9F21 | Transaction Time | 3 | Binary | 〇 | 〇 | 〇 |
| 9F26 | Application Cryptogram | 8 | Binary | 〇 | 〇 | 〇 |
| 9F27 | Cryptogram Information Data | 1 | Binary | 〇 | 〇 | 〇 |
| 9F33 | Terminal Capabilities | 3 | Binary | 〇 | 〇 | 〇 |
| 9F34 | Cardholder Verification Method (CVM) Results | 3 | Binary | 〇 | 〇 | 〇 |
| 9F35 | Terminal Type | 1 | Binary | 〇 | 〇 | 〇 |
| 9F36 | ATC (Application Transaction Counter) | 2 | Binary | 〇 | 〇 | 〇 |
| 9F37 | Unpredictable Number | 4 | Binary | 〇 | 〇 | 〇 |
| 9F41 | Transaction Sequence Counter | 2-4 | Binary | 〇 | 〇 | 〇 |

Double byte data is expressed as Big endian

<Format of DUKPT Encryption>


| Content | Size | Descriptiion |
|---|---|---|
| DUKPT Encrypted Data | Variable | ICC data Refer to above table for detail of each Tags |
| DUKPT Encrypted Data | 1～8 | Last byte ： Padding Length Others ： Random Number |

Note：

Card Reader will not report Tag information which is nonexistent on current transaction.

Host’s Receive buffer for Response Data should have size of more than 1K bytes.

The error codes that return the kernel error code: C8

### 8.17.6  SecondActionAnalysis

SecondActionAnalysis receives online authorization results performed by issuer from host, then determines secondary transaction result (Approved or Denied) and reports the result to host.

Notifies the host device of the application data record obtained from the IC card according to the Tag value specified by the host device.

[Data format] : Figures in ( ) represents length in bytes

Command data


| Number of Tag Information （1 Byte） |
|---|
| Tag Number （2 Bytes） |
| Tag Data Length (1 Byte) |
| Tag Data （Variable Length） |
| Tag Number （2 Bytes） |
| Tag Data Length (1 Byte) |
| Tag Data （Variable Length） |
| Tag Number （2 Bytes） |
| Tag Data Length (1 Byte) |
| Tag Data （Variable Length） |
| n_TC Number of tags to request notification (Approved) (1) |
| Tag (2) |
| … |
| n_AAC Number of tags to request notification (Declined) (1) |
| Tag (2) |
| … |

Note：

SecondActionAnalysis notifies host “C5” error when command data length is invalid.

If this command is executed with 0 specified for the number of tags, it will be treated as if a communication error has occurred with the payment center.

Response data


| Authorization Result (1) | Key serial Number (10) | Length of ICC data (DUKPT Encrypted) (2) | Length of ICC data (DUKPT Encrypted) (Length of ICC data) | Reserved Filled with 0x00 (8) |
|---|---|---|---|---|

Authorization Result

TC (Transaction certificate)                  ： 0x01

AAC (Application authentication cryptogram)　  ： 0x02

ICC data

DUKPT Encrypted ICC data and its length will attached to Command Response. See below table for detailed Tag Information.

Note: If the tag output length is less than 2 bytes, the tag will be output as 1 byte.

(Reference)< Detailed Tag Value and its data size and data type >


| Tag Value (hex) | Detail of Tag | Attached ICC data |  | Data Presence on Each Result |  |
|---|---|---|---|---|---|
| Tag Value (hex) | Detail of Tag | Size (bytes) | Type | TC | AAC |
| 50 | Application Label | 1-16 | Binary | 〇 | 〇 |
| 57 | Track2 Equivalent Data | 1-37 | Ascii | 〇 | 〇 |
| 5A | APPLICATION　PAN | Up to 10 | Binary | 〇 | 〇 |
| 5F24 | Application Expiration Date | 3 | Binary | 〇 | 〇 |
| 5F25 | Application Effective Date | 3 | Binary | 〇 | 〇 |
| 5F2A | Transaction Currency Code | 2 | Binary | 〇 | 〇 |
| 5F34 | Application PAN Sequence | 1 | Binary | 〇 | 〇 |
| 82 | AIP (Application Interchange Profile) | 2 | Binary | 〇 | 〇 |
| 84 | DF (Dedicated File) Name | 5-16 | Binary | 〇 | 〇 |
| 8E | CVM (Cardholder Verification Method) List | 10-20 | Binary | 〇 | 〇 |
| 8F | Certification Authority Public Key Index | 1 | Binary | 〇 | 〇 |
| 95 | Terminal Verification Results | 5 | Binary | 〇 | 〇 |
| 9A | Transaction Date | 3 | Binary | 〇 | 〇 |
| 9C | Transaction Type | 1 | Binary | 〇 | 〇 |
| 9F02 | Amount, Authorised | 6 | Binary | 〇 | 〇 |
| 9F03 | Amount, Other | 6 | Binary | 〇 | 〇 |
| 9F07 | AUC (Application Usage Control) | 2 | Binary | 〇 | 〇 |
| 9F08 | Application Version Number Card | 2 | Binary | 〇 | 〇 |
| 9F09 | Application Version Number Terminal | 2 | Binary | 〇 | 〇 |
| 9F0D | Issuer Action Code Default | 5 | Binary | 〇 | 〇 |
| 9F0E | Issuer Action Code Denial | 5 | Binary | 〇 | 〇 |
| 9F0F | Issuer Action Code Online | 5 | Binary | 〇 | 〇 |
| 9F10 | Issuer Application Data | 0-32 | Binary | 〇 | 〇 |
| 9F16 | Merchant Identifier | 15 | Binary | 〇 | 〇 |
| 9F1A | Terminal Country Code | 2 | Binary | 〇 | 〇 |
| 9F1C | Terminal Identification | 8 | Binary | 〇 | 〇 |
| 9F1E | IFD (Interface Device) Serial Number | 8 | Binary | 〇 | 〇 |
| 9F21 | Transaction Time | 3 | Binary | 〇 | 〇 |
| 9F26 | Application Cryptogram | 8 | Binary | 〇 | 〇 |
| 9F27 | Cryptogram Information Data | 1 | Binary | 〇 | 〇 |
| 9F33 | Terminal Capabilities | 3 | Binary | 〇 | 〇 |
| 9F34 | Cardholder Verification Method (CVM) Results | 3 | Binary | 〇 | 〇 |
| 9F35 | Terminal Type | 1 | Binary | 〇 | 〇 |
| 9F36 | ATC (Application Transaction Counter) | 2 | Binary | 〇 | 〇 |
| 9F37 | Unpredictable Number | 4 | Binary | 〇 | 〇 |
| 9F41 | Transaction Sequence Counter | 2-4 | Binary | 〇 | 〇 |
| DF4F | JI2 Equivalent Data | 1-69 | Ascii | 〇 | 〇 |
| DF7F | Issuer Script Results | Up to 5 | Binary | 〇 | 〇 |

Format of DUKPT Encryption>


| Content | Size | Description |
|---|---|---|
| DUKPT Encrypted Data | Variable | ICC data Refer to above table for detail of each Tags |
| DUKPT Encrypted Data | 1～8 | Last byte ： Padding Length Others ： Random Number |

Note：

Host’s Receive buffer for Response Data should have size of more than 1K bytes.

The error codes that return the kernel error code:C8

### 8.17.7  Set Date & Time

Initialize Date and Time of card reader.

The Card reader retain and update date and time.

[Data format] : Figures in ( ) represents length in bytes.

Command data (Each Value is represented in binary)


| Year (1) | Month (1) | Day (1) | Hour (1) | Minute (1) | Second (1) |
|---|---|---|---|---|---|

Year 　： Year from 1900

Month　：  1 to 12

Day   ： 1 to 30/31 *1

Hour ：  0 to 23

Minute ： 0 to 59

Second ： 0 to 61 *2

*1  Month 4, 6, 9, 11: 30

Month 2: 28 (29 in leap year)

*2  Maximum 2 leap seconds

Note：

Set Date & Time notifies host “C5” error when command data length is Invalid

This command cannot set dates before the year 2000.

### 8.17.8  EMVMemoryReset

This command initializes memory for EMV transaction.

This command must be executed before performing transaction process by using commands on contact EMV level2 commands

### 8.17.9  Magnetic Data Notification

Notifies host a Card’s Magnetic data in encrypted form. This command returns always Positive Response regardless to result of Magnetic stripe read. To obtain read status refer to status code (st0).

[Data format] :

Response data

Figures in ( ) represents length in bytes


| Key serial number (10) | Length of DUKPT Encrypted Data (1) | DUKPT Encrypted Data (Length of DUKPT Encrypted Data) | Reserved Filled with 0x00 (8) | Service Code (3) |
|---|---|---|---|---|

DUKPT Encrypted Data with following information is added to response.

< Data which is subject to Encrypt (Magnetic Data) >


| No. | Item | Type | Size | Description |
|---|---|---|---|---|
| 1 | ISO Track1 Data Length | Binary | 1 | 0x00 if no data |
| 2 | ISO Track1 Data | Ascii | 0～76 | Omitted if Data Length is zero |
| 3 | ISO Track2 Data Length | Binary | 1 | 0x00 if no data |
| 4 | ISO Track2 Data | Ascii | 0～37 | Omitted if Data Length is zero |
| 5 | ISO Track3 Data Length | Binary | 1 | 0x00 if no data |
| 6 | ISO Track3 Data | Ascii | 0～107 | Omitted if Data Length is zero |
| 7 | Padding | Binary | 1～8 | Last Byte： Padding Length Other ： Random Number |

### 8.17.10  Get EMVTag Info


| Command | “C” | 6EH | 50H | Command data |  |  |
|---|---|---|---|---|---|---|
|  |  |  |  |  |  |  |
| Positive response | “P” | 6EH | 50H | st1 | st0 | Response data |
|  |  |  |  |  |  |  |
| Negative response | “N” | 6EH | 50H | er1 | er0 |  |

Notify the value of designated Tag information which held by card reader.

This command can be executed after a successful Read Record command.

Note:

When this command is executed with the following tags, the 02 error will be informed.

56 - Track 1 Equivalent Data

57 - Track 2 Equivalent Data

5A - Application Primary Account Number (PAN)

DF4F - JIS2 Equivalent Data

5F24 - Application Expiration Date

42 - Issuer Identification Number (IIN)

[Data format] : Figures in ( ) represents length in bytes

Command data


| Tag Value(2Bytes) |
|---|

Response data


| Selected Tag Value (Length) |
|---|

### 8.17.11  Get Transaction Info


| Command | “C” | 6EH | 51H |  |  |  |
|---|---|---|---|---|---|---|
|  |  |  |  |  |  |  |
| Positive response | “P” | 6EH | 51H | st1 | st0 | Response data |
|  |  |  |  |  |  |  |
| Negative response | “N” | 6EH | 51H | er1 | er0 |  |

Notifies the following transaction information held by the EMV kernel during EMV level 2 payment processing. (each value is denoted in binary)

・TVR(5bytes)

・TSI(2bytes)

・Remaining number of PIN attempts (1 byte)

・Whether PIN input is required (1 byte): No request (0x00), Requested (0x01)

### 8.17.12  OfflinePINVerify


| Command | “C” | 6EH | 46H | PIN bypass (30h) |  |  |  |  |  |  |  |  |  |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
|  |  |  |  |  |  |  |  |  |  |  |  |  |  |
| Positive response | “P” | 6EH | 46H | st1 | st0 |  |  |  |  |  |  |  |  |
|  |  |  |  |  |  |  |  |  |  |  |  |  |  |
| Negative response | “N” | 6EH | 46H | er1 | er0 | PIN remaining number(1byte) |  |  |  |  |  |  |  |

By executing this command, the PIN block will be sent to the IC card and offline PIN verification will be performed.

If you want to skip offline PIN verification, add PIN bypass (30H) to this command and send it. (i.e. "CnF0")

If the PINs do not match (or if an inappropriate PIN such as "0000" is entered), the remaining number of PIN attempts will be notified with a negative response.

Note:

- For the execution timing of this command, refer to the command flowchart (Fig.8-1)

Fig.8-1 	Command Execution Flow of EMV level2 transaction (IC)

### Fig.8-1  Command Execution Flow of EMV level2 transaction  (IC)

### Fig.8-2  Command Execution Flow of EMV level2 transaction  (In case of CD Error)

### Table 8-1 Kernel error code


| error code | Meaning |
|---|---|
| "01" | Card mute |
| "02" | Card blocked |
| "03" | Max reached (supported AID number) |
| "04" | No candidate |
| "05" | Contact new selection failure |
| "06" | Contact selection error |
| "07" | Conditions not satisfied |
| "18" | Internal error |
