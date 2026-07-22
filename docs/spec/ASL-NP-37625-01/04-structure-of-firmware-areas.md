# 4.  Structure of Firmware areas

Firmware of ICRW is divided into two parts.

(1) Supervisor program code area

To execute the download firmware.

This area can not be changed later.

(2) User program code area

Store area of user's ICRW control firmware. This area can be reprogrammed by HOST.

If the firmware is successfully downloaded in this area, ICRW executes this area after power on. So HOST usually doesn't care Supervisor program code area.

When the error response "02" returns against initialize command, User program code area is in abnormal condition. And ICRW executes Supervisor program code area. HOST should download the User program code.

Switch command is to switch Supervisor program code area and User program code area. Initialize command shall be executed when after Switch command is executed.
