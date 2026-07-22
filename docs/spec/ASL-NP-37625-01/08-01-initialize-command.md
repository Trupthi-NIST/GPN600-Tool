# 8.1  Initialize command

This is to set the operation conditions for ICRW and to initialize ICRW.

Execute this command at first whenever power is turned on or after switch from Supervisor program code area.

ICRW determines text configuration.

In case error response "02" is returned, ICRW executes Supervisor program code area, then HOST should execute download. Because User program code area is in abnormal condition.

Note1) ICRW doesn't lock when an initialize command is received so that it can pull out the card

which isn't known. even if ICRW detects a card with RES and Lt at that time receives it with 31H.

Note2) The distinction of the parameter "Led","Ft" and the parameter "Lt" isn't done. Therefore, the number of the data of the receiving telegram When it is scarce, it is handled as a thing that the parameter of the rest is omitted.

Note3) After power supply is turned on or ICRW switches from Supervisor program code area by execution of switch command (waiting for execution of an Initialize command), blink of green LED is ended and turned off even Led=30H. Initialize command is necessary at each timing.
