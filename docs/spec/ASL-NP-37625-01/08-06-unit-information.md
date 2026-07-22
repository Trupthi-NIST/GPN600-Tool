# 8.6  Unit information

### 8.6.1  Read Approval number

pm=30H : Indicates EMV Type Approval Reference number in positive response (in ASCII code). EMVCo Approval number is shown in Specification ASR-NP-31867-01ASR-NP- 37625-01. (The length of data = 21bytes)

### 8.6.2  Read Pass counter

This is to count removals after full insertion

This is to count swipe the mag-stripe card

The count is performed only when magnetic reading is enabled and magnetic field is detected.

Count value = "0000000" to "9999999"

Up to 1,000,000 counts are guaranteed. Counts more than 1,000,000 are not guaranteed.

This counter is stored in a non-volatile memory.

Note：If a card is swiped multiple times with magnetic reading disabled, or if a card without magnetic stripe is swiped multiple times, the mechanical part may reach the end of its life before the counter value reaches the specified number of times.

### 8.6.3  Read unit information

pm=41H : Indicates the Serial number of each device in positive response (in ASCII code).

(The length of data = 8bytes)

pm=45H : Indicates Model Name in positive response (in ASCII code).

(The length of data = 15bytes)

pm=46H : Indicates Hardware Version(HWV) in positive response (in ASCII code).

(The length of data = 5bytes)
