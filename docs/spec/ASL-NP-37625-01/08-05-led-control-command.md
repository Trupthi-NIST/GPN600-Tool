# 8.5  LED control command

This function controls the LED connected with the outside of ICRW. LED On commands for every color are able to change directly from the condition of other color on.

pm: The lighting color establishment of LED

pm=30H : LED Off

pm=31H : LED Red On

pm=32H : LED Green On

pm=33H : LED Blue On

Ft:  A setup of an interval of flashing

As for the flash control (the interval of the flash) of LED, lighting time changes by the parameter "Ft".

Ft=30H      (When "Ft" is omitted) no flashing. the lighting mode.

Ft=31H      4sec lighting and 4sec lights-out are repeated

Ft=32H      2sec lighting and 2sec lights-out are repeated

Ft=33H      1sec lighting and 1sec lights-out are repeated

Ft=34H      0.5sec lighting and 0.5sec lights-out are repeated

Ft=35H      0.25sec lighting and 0.25sec lights-out are repeated

Ft=36H      0.125sec lighting and 0.125sec lights-out are repeated

Note1) When the number of the data of the receiving telegram was small by one character, It is handled as "Ft" of the parameter being omitted and, make it Ft=30H when it is made lights-out.
