# 8.11  Timer Set command

The timer to make the magnetic data read by ICRW ineffective is built in.

When this command is issued, the read data will be abandoned at the favorite time in one-second unit.

It is set up by the value of the time from the reading completion.

tm1,tm0 : It can be set up by the decimal number from "01" to "99". (from 1second to 99 seconds)

The read data are left for 5 seconds if this command isn't transmitted. (This is the setting of default)
