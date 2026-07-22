# 8.3  Withdraw command

ICRW is monitoring until the card is removed or monitoring timer of ICRW expires.

Monitoring timer is 00000000 to 99999999 (msec)  00000000 : infinitely

ICRW send positive response when the rear sensor was turned off within the setting time of the monitoring timer and a card is removed In other than this, a negative response is sent.

Error "09" is sent when the monitoring timer of ICRW expires before a rear sensor is turned off.

This command is canceled by Cancel command.

Note) When ICC is being activated, ICRW executes this command after deactivating ICC.

You had better try to send this command again until a proper response is returned even if an error response in the card withdrawal was returned.
