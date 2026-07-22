# 8.20  NFC/SoM Operation command

### 8.20.1  NFC command communication (synchronous)

Sends OPCODE+ command data to the NFC module, and sends OPCODE+ response data received from the NFC module to the host device.

If there is no ACK response from the NFC module or if a NAK response is returned, the NFC module communication error “A3” (41h, 33h) will be sent to the host device.

Note : For details on OPCODE and command data, please refer to the NFC Integration Guide ASL-NP-37625-xx(tbd ).

### 8.20.2  NFC command transmission (Aynchronous)

Send OPCODE+ command data to the NFC module.

If there is no ACK response from the NFC module or if a NAK response is returned, the NFC module communication error "A3" (41h, 33h) will be sent to the host device.

After executing this command, execute the NFC response reception command “cQ2” to receive OPCODE+ from the NFC module.　Please receive the response data.

### 8.20.3  NFC response reception (Aynchronous)

After executing the NFC command sending command “cQ1”, send the OPCODE+ response data received from the NFC module to the host device.

If there is no response from the NFC module yet, the NFC module non-response error "A2" (41h, 32h) will be sent to the host device.

This command can only be executed after executing the NFC command sending command “cQ1”.

If the response data contains the following data to be encrypted, the following additional data will be added to the end in TLV (Tag-Length-Value) format.

Additional Data

[Data format]:


| Tag | Length(byte) | Value |
|---|---|---|
| 3A07 | 1 | Key Serial Number(10 bytes of hexadecimal ASCII) example："3A070AFFFF9876543210000001" |
| 3A04 | 2 | Encrypted IC data See below for data content and DUKPT encryption format |

Data to be encrypted


| TAG | VAL | Size(byte) |
|---|---|---|
| 56 | Track 1 data | ～76 |
| 57 | Track 2 data | ～19 |
| 5A | Application PAN | ～10 |
| 5F24 | Application Expiration Date | 3 |

DUKPT Encrypted Data Format


| Contents | size | 備考 |
|---|---|---|
| Encrypted data | N (variable) | The data to be encrypted |
| Encrypted data | 1～8 | Last byte ： Padding Length Others ： Random Number |
| MAC | 8 | MAC value calculated based on the data to be encrypted and padding data |
