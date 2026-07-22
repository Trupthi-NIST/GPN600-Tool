# 8.23  Amount display command

Specify the payment amount display on the ICRW screen. Specify the payment amount using 7 ASCII characters.

The valid range is ” 0000000” to ” 9999999”.

If the specified value is out of range or other than '0' (30H) ~ '9' (39H), the card reader will return a ”04” error.

For example, if it is set to "9999999", it will be treated as $99999.99.

Also, if it is executed only "CO0" without setting the amount data, the amount display will be cleared on the screen.
