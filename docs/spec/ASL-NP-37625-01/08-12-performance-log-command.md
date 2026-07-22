# 8.12  Performance log command

ICRW transmit the performance log data to HOST

Performance log contents


| Offset | Size | Description | Error code | PLB No. |
|---|---|---|---|---|
| 0 | 4 | Number of SC card slot pass counter |  |  |
| 4 | 4 | Reserved. |  |  |
| 8 | 4 | Number of magnetic head pass counter |  | 1 |
| 12 | 4 | Number of mag-cards read free of errors on Trk1. |  | 2 |
| 16 | 4 | Number of mag-cards read with error on Trk1. | "21","22","23","24","27" | 2 |
| 20 | 4 | R.F.U.  : Reserved for future use |  | 2 |
| 24 | 4 | R.F.U.  : Reserved for future use |  | 2 |
| 28 | 4 | Number of mag-cards read free of errors on Trk2. |  | 2 |
| 32 | 4 | Number of mag-cards read with error on Trk2. | "21","22","23","24","27" | 2 |
| 36 | 4 | R.F.U.  : Reserved for future use |  | 2 |
| 40 | 4 | R.F.U.  : Reserved for future use |  | 2 |
| 44 | 4 | Number of mag-cards read free of errors on Trk3. |  | 2 |
| 48 | 4 | Number of mag-cards read with error on Trk3. | "21","22","23","24","27" | 2 |
| 52 | 4 | R.F.U.  : Reserved for future use |  | 2 |
| 56 | 4 | R.F.U.  : Reserved for future use |  | 2 |
| 60 | 4 | The number of activation free of errors about IC-cards and SAM. | - | 3 |
| 64 | 2 | The number of activation with errors about IC-cards and SAM. | "61","63","64" | 3 |
| 66 | 2 | The number of communication error about IC-cards and SAM. | "63","64" | 3 |
| 68 | 2 | The number of non-supported IC-cards and SAM. | "66","69" | 3 |

Note) The Number of SC card slot pass counter is updated by inserting or removing a card into the SC slot. The Number of magnetic head pass counter updates the count by swiping a magnetic stripe card over the magnetic head.

They are not counted up at the time of an error "20" (magnetic data has not been read), Each counter value is described in hexadecimal.

Performance log contents


| Offset | Size | Description | Error code | PLB No. |
|---|---|---|---|---|
| 70 | 4 | Reserved. |  | 4 |
| 74 | 2 | Reserved. |  | 4 |
| 76 | 2 | Reserved. |  | 4 |
| 78 | 2 | Reserved. |  | 4 |
| 80 | 4 | Reserved. |  | 5 |
| 84 | 2 | Reserved. |  | 5 |
| 86 | 2 | Reserved. |  | 5 |
| 88 | 2 | Reserved. |  | 5 |
| 90 | 4 | Reserved. |  | 5 |
| 94 | 2 | Reserved. |  | 5 |
| 96 | 2 | Reserved. |  | 5 |
| 98 | 2 | Reserved. |  | 5 |
| 100 | 4 | Reserved. |  | 5 |
| 104 | 2 | Reserved. |  | 5 |
| 106 | 2 | Reserved. |  | 5 |
| 108 | 2 | Reserved. |  | 5 |
| 110 | 4 | Reserved. |  | 5 |
| 114 | 2 | Reserved. |  | 5 |
| 116 | 2 | Reserved. |  | 5 |
| 118 | 2 | Reserved. |  | 5 |
| 120 | 4 | Reserved | - | 6 |
| 124 | 4 | Reserved | "10" | 6 |

Note) PLB No. means Performance log block number.
