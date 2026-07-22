# 8.19  Screen control command

By executing this command, the display will be controlled to the screen corresponding to each function.

pm=30H : Transition to initial screen

pm=31H : Transition to magnetic stripe read screen

pm=32H : Transition to contact IC screen

pm=33H : Transition to NFC screen

pm=34H : Transition to QR/barcode screen

Note:

・To move to the PIN input screen, execute the EnterPIN command (Cp0).

・To move to the Signature operation screen, execute the Signature entry command (CN0).

・No control other than screen transition is performed.

・Basically, any command is accepted even during screen transition.

・Regardless of the screen state, it will be transited to the initial screen by CT0 command.

However, while a screen other than the initial screen is running, error code "02" will be returned in response to other screen transition commands.

- If the PIN entry screen is displayed, this command will not return you to the initial screen (please execute the Cancel PIN Operation command)
