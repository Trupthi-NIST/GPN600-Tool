# ANNEX7  Calculation method of CRCC

CRCC(X16+X12+X5+1) is made by the following method.

/*

[data]

hex	0xF2, 0x00, 0x03, 0x43, 0x30, 0x30

CRC	0xF61B

*/

#define INIT		0x0000		/* Initial value */

#define POLYNOMIAL	0x1021		/* Polynomial X16+X12+X5+1 */

unsigned short calc_crc(unsigned short crc,unsigned short ch);

unsigned short GetCRC(unsigned char *p,unsigned short n);

unsigned short calc_crc(unsigned short crc,unsigned short ch)

{

unsigned short i;

ch <<= 8;

for (i = 8; i > 0; i--) {

if ((ch ^ crc ) & 0x8000) {

crc = (crc << 1) ^ POLYNOMIAL;

} else {

crc <<= 1;

}

ch <<= 1;

}

return crc;

}

/* Generate GetCRC */

unsigned short GetCRC(unsigned char *p,unsigned short n)

{

unsigned char  ch;

unsigned short  i;

unsigned short  crc = INIT;

for (i = 0; i < n; i++) {

ch = *p++;

crc = calc_crc(crc,(unsigned short)ch);

}

return crc;

}

int main(void)

{

/* Transmission command

STX : F2H

LEN : 00 03H

TEXT: Initialize command ("C00")

*/

unsigned char TransCommand[8] ={0xF2,0x00,0x03,0x43,0x30,0x30,0x00,0x00};

unsigned short TextLength = 6; 		/* length of (STX+LEN+TEXT) */

unsigned short crc; 			/* CRC */

crc = GetCRC(TransCommand, TextLength);

TransCommand[6] = (crc >> 8) & 0xFF;

TransCommand[7] = crc & 0xFF;

return 0;

}

The end of the document
