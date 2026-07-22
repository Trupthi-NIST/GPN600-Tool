# 8.15  QR/Bar code operation command

### 8.15.1  Start QR Scan

Start to scan QR/Bar code data.

After executing Start Scan command, wait for QR code scanning.

QR camera will be automatically disabled when scanning is complete.

It is not able to start QR/Bar code read when PIN entrance is running.

### 8.15.2  Read QR Data

By executing this command, QR or Bar code (max 1000 255bytes) that is decoded is notified

If this command is executed before the QR code has been scanned, a positive response (no data) will be notified.

It is recommended to execute this command after confirming the reading status of the QR code with the Status request command.

Note:

If it is necessary to read again after success reading by this command, start QR Scan command and scan QR code again.

### 8.15.3  Cancel QR Scan

Stop to scan QR / Bar code data.

This command forcibly terminates the QR scanning. Besides, the QR code which has been read is deleted.

Note: After executing this command, the reading light may remain on for a few seconds after the QR code scan stops, but no reading will occur.
