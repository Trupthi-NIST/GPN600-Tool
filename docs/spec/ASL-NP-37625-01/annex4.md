# ANNEX4  C-APDU Format

The C-APDU consists of a mandatory header of four consecutive bytes denoted CLA, INS, P1 andP2, followed by a conditional body of variable length. The meanings of every byte are below.


|  | byte | Meanings |
|---|---|---|
| Mandatory Header | CLA | Instruction Class |
| Mandatory Header | INS | Instruction Code |
| Mandatory Header | P1 | Instruction Parameter 1 |
| Mandatory Header | P2 | Instruction Parameter 2 |
| Conditional Body | Lc | Byte Length of Data Field |
| Conditional Body | Data | Data Field |
| Conditional Body | Le | Byte Length of Expected Response Length |

About the details of each bytes, refer to specifications of every card's standard.

The C-APDU structure has following four cases.


| Case | Structure |
|---|---|
| 1 | CLA  INS  P1  P2 |
| 2 | CLA  INS  P1  P2  Le |
| 3 | CLA  INS  P1  P2  Lc  Data |
| 4 | CLA  INS  P1  P2  Lc  Data  Le |

The host shall transmit the command of Case1, Case2, Case3 and Case4 correctly.

Especially for the case 1 on T=0 protocol, ICRW adds '00' internally as the fifth byte of the command to the card.
