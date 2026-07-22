# 8.16  Reset command

ICRW will send response and re-start from the top of supervisor program code.

Supervisor program executes the FW integrity check of User program code area and confirm its condition.

If the check is finished without problem, ICRW switches the control to User program code area.

When the reset-operation is finished in normal, The LED of ICRW blinks in green.

If ICRW received a command for initializing, ICRW stops blinking the LED.
