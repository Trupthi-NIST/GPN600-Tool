# 8.22  Signature Operation command

### 8.22.1  Signature entry

Start a screen to enter the signature when making a payment.

### 8.22.2  Get the entered signature data

Get the entered signature data.

The signature data is a .png file encoded using BASE64.

n is 0

When the total size of the signature data is length (bytes), the value calculated by (length + 499) / 500 is notified in 1 byte.

When 1 block is 500 bytes, this value indicates how many blocks of data can be obtained.

If the replied value is 0, it means that there is no data.

Note that when you tap the CONFIRM button on the signature input screen, a timer starts; if it exceeds 60 seconds, the signature data becomes invalid and this command returns an error code "02". Executing this command resets the timer.

If the signature data does not exist (if the Cancel button is pressed during input, or a timeout occurs during input), the error code "02" is also returned.

n is 1 to 255

The “n”th block of signature data is replied. The signature data of the final block may be less than 500 bytes.

A maximum of 500*255 = approximately 128Kbytes of signature data can be obtained.

### 8.22.3  Leaves the signature screen

Closes the signature input screen.

When this command is executed or the Cancel button on the screen is tapped, the entered signature data is cleared.

If this command is executed while entering signature data, it will return a "02" error.
