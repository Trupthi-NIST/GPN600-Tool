# 8.13  Error log command

ICRW transmit the error log data to HOST

ICRW can store 100 newest error codes, An error code is stored whenever it returns negative responses.

This command trasnsmits 1 block error log. 1 block consists of 20 errors.

Therefore, HOST can acquire all error logs by repeating this command 5 times.

A demand block specifies Blk (0-4).  Blk0 is the oldest data and Blk4 is the newest data.

The error data in a block is transmitted to old order.


| Blk 0  (100-81) | Blk 1  (80-61) | Blk 2  (60-41) | Blk 3  (40-21) | Blk 4 (20-1) |
|---|---|---|---|---|

One error data consists of 1 byte of card information, "cm","pm" and 2 bytes of error code.

One error data :  Card information + cm + pm + er1 + er0.  Total 5 bytes

An insertion number is saved as card information. (0-255)

If the error occurred after inserting 255 times or more, the Card Information is always 255.

If the same error has occurred for the one card continuously, those errors are not logged except the first error.
