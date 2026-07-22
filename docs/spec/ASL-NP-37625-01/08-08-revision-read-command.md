# 8.8  Revision read command

pm=30H : Indicates Supervisor program code area's firmware revision in positive response.

ex) "1234-01A"  (The length of data = 8 bytes)

pm=31H : Indicates User program code area's firmware revision in positive response.

ex) "2345-01A"  (The length of data = 8 bytes)

pm=32H : Indicates EMV controller's firmware revision in positive response.

ex) "3456-01A" (The length of data = 8 bytes)

pm=36H : Indicates NFC SoM firmware revision in positive response.

ex) "5678-01A" (The length of data = 8 bytes)

pm=37H : Indicates Display module(Android OS control) firmware revision in positive response.

ex) "7890-01A" (The length of data = 8 bytes)

Method of revision-up:

The first 4 characters are program's number.

Last one character (in this case ' A ') will be updated when a revision changes ordinary.

01A, 01B, 01C, ......

Two characters after ' - ' (in this case ' 01 ') will be updated when a revision changes essentially.

01A, 01B, 01C, (Big Change) 02A, 02B, .....................

But if last one character updated to ' Z ', the two characters after ' - ' (in this case ' 01 ') will be

updated (in this case ' 02 ')

............., 01X, 01Y, 01Z, 02A, 02B, 02C, ..........................

pm=3BH : Indicates User program code area's CRCC value in positive response.

Ex) "1234"  (The length of data = 4 bytes)

pm=41H : Indicates revision of the contact EMV level 2 kernel in positive response.

ex) " Agnos xx.x.xx"  (The length of data = 13 bytes)
