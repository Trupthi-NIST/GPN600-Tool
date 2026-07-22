# 10.  Explanation of basic function

(Refer to a Fig.1. : State change chart)

## 10.1  Power on procedure

This process starts when the power is turned on or when a Reset command is executed.

The ICRW initializes hardware, and carries out Selftest after that.

## 10.2  Hardware Failure

The ICRW stops a function when some problems are detected in ROM/RAM.

Try to turn on the power again.

Exchange it for another equipment when the same error is still repeated.

## 10.3  Initialization procedure

After ICRW finished initialization after the power supply injection normally,

LED of ICRW goes on and off by green as a sign of waiting for the reception of the INITIAL-command.

Then, a RTS signal line becomes active to permit data transmission from HOST.

After it confirms that a RTS signal is Active condition, Host must transmit INITIAL-command as the first command.

ICRW recognizes baud-rate by this command reception, and does the establishment of the much more necessary inside. After power supply injection is thrown, HOST must transmit this command first.

ICRW doesn't set up the baud-rate again if it is not which condition of "After the power was turned on" and "After the mode was switched".

## 10.4  Unknown Card

The ICRW expects that a card isn't left behind inside.

Therefore, when a card is left, it is judged that it is in the condition that ICRW is unusual.

ICRW waits for that a card is pulled out.

By the Initialize command, When it was set that ICRW reads a card only while card is pulled out,

When a card is being detected with RES at that time, backward read is done while card is pulled out.

## 10.5  No Card is in the ICRW

The ICRW waits for the card insertion.

When ICRW received the initialize-command from HOST, ICRW initiates new condition.

When a card is inserted, ICRW starts magnetic reading in the insertion, and magnetic data are read from magnetic-stripe. (Except for the mode that magnetism is read only at the time of pulling out)

ICRW also becomes this condition when a card is completely pulled out. (Except for the mode that a card is read only at the time of pulling out) It is the condition that a card isn't detected with the sensor FRS and RES.

The data are decoded when reading in pulling out is done with ICRW.

After that, a BUFFER-CLEAR command is waited for to accept the insertion of the next card.

HOST can transmit a READ command to know the data on the magnetic stripe read by magnetic reading in pulling out or error data (error condition).

The ICRW keeps these data until a BUFFER-CLEAR command is issued.

Before going into the operation of the next card, it means that HOST must clear buffer memory for reading of ICRW.

When a card was pushed in before HOST transmitted a BUFFER-CLEAR command. read-buffer which read magnetic data is destroyed.

## 10.6  The Card is in the ICRW

After the insertion of the card is started, when RES doesn't become active within 1.0 seconds or, after pulling out of the card is started, when FRS doesn't become inactive within 1.0 seconds, ICRW puts a status code.

The HOST can know that a card was left inside ICRW by this.

## 10.7  The Card is in the ICRW completely

When a card is completely inserted, the card reaches a RES position.

Reading in the card insertion is completed here, and data are decoded.

(The condition that a card is read only at the time of pulling out is excluded.)

ICRW puts a status code even on the unwilling reading result.

The HOST can know the existence of the data on each track by the code.

The HOST can transmit a READ command to read data on the magnetic stripe.

After a BUFFER-CLEAR command is received, ICRW clears read-buffer, and starts reading in the card pulling out. (The condition that a card is read only at the time of pulling out is excluded.)

When a card is held by a RES position, ICRW starts reading in the card pulling out by receiving this command.

A BUFFER-CLEAR command is unnecessary to start reading in pulling out when it is used by the card reading mode only at the time of the card pulling out.

The ICRW waits that the Host activates the IC card and starts a communication.

The HOST must issue an ACTIVATE command.
