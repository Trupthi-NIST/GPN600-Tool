# 8.4  Mag-Track Read command

This function is to read data from mag-stripe and to transmit the data to HOST.

pm=31H : read data on ISO Track #1

pm=32H : read data on ISO Track #2

pm=33H : read data on ISO Track #3

Note: Reading data (plain text out) is not implemented in production firmware. It is only implemented in firmware for evaluation.

ICRW transmits the reading data on the magnetic stripe.

The transmitted data exclude Start sentinel, End sentinel, LRC, or Parity bit on the magnetic stripe.

When Read Error occurs, ICRW sends negative response.

Data on the magnetic stripe is converted to ASCII code according to conversion table and transmitted.

When the card has no magnetic track, ICRW sends negative response.

When the card has a track with the sentinels but no data, ICRW sends negative response.

Note) In order to execute this command and read magnetic tracks, magnetic read must be enabled with the SwipeRead command.

pm=36H : Clear reading data buffer
