# ANNEX6  Method of IC card communication

IC card communication flow

Example

HOST                         ICRW

(exp.1)  Transmit 1000 bytes or less of data.

Receive 1000 bytes or less of data.

"CI9" data

"PI4" data

(exp.2)  Transmit data by command chaining(Each data size is 1000 bytes or less)

Receive 1000 bytes or less of data

"CI5" data1

"PI7"

"CI5" data2

"PI7"

"CI6" data3

"PI4" data

(exp.3)  Transmit 1000 bytes or less of data

Receive data by command chaining (Each data size is 1000 bytes or less)

"CI9" data

"PI5" data1

"CI7"

"PI5" data2

"CI7"

"PI6" data3

(exp.4)  Transmit data by command chaining (Each data size is 1000 bytes or less)

Receive data by command chaining (Each data size is 1000 bytes or less)

"CI5" data1

"PI7"

"CI5" data2

"PI7"

"CI6" data3

"PI5" data1

"CI7"

"PI5" data2

"CI7"

"PI6" data3

(exp.5)  Interruption with receipt of ABORT request

"CI5"data1

"PI?"
