# ANNEX2  Values of ATR parameter

Supported values of ATR


| Vcc ATR |  | 30H | 33H | 35H |  |  | 36H | 38H |
|---|---|---|---|---|---|---|---|---|
| Vcc ATR |  | Supported values |  |  |  |  |  |  |
| TS |  | 3FH, 3BH |  |  |  |  |  |  |
| T0 |  | Any value |  |  |  |  |  |  |
| TA1 |  | See table A2-1 |  |  |  |  |  |  |
| TB1 |  | Any value (*1) | Any value (*1) |  |  |  |  |  |
| TC1 |  | Any value |  |  |  |  |  |  |
| TD1 |  | m.s. nibble : any value l.s. nibble : 0 or 1 |  |  |  |  |  |  |
| TA2 |  | See A2-1, A2-3 and TA2 l.s.nibble = TD1 l.s.nibble | See table A2-1, A2-3 |  |  |  |  |  |
| TB2 |  | Any value (*1) | Any value (*1) |  |  |  |  |  |
| TC2 |  | 01H… FFH |  |  |  |  |  |  |
| TD2 |  | m.s. nibble : any value l.s. nibble : 1, E | m.s. nibble : any value l.s. nibble : any value |  |  |  |  |  |
| NOT T=15 |  | 10H...FEH | 10H...FEH |  |  |  |  |  |
|  | TA3,TA4 | 10H...FEH | 10H...FEH |  |  |  |  |  |
|  | TB3,TB4 | m.s. nibble : 0...4 and l.s. nibble : 0...5 and 2CWI >= (N+1) | m.s. nibble : 0...9 and l.s. nibble : 0...15 and 2CWI >= (N+1) |  |  |  |  |  |
|  | TC3,TC4 | 00H | Any value |  |  |  |  |  |
|  | TD3,TD4 | Any value | Any value |  |  |  |  |  |
| T=15 |  | (*2) | b1=1 | b2=1 or b1=1 |  |  |  | b1=1 or b2=1 or b3=1 |
|  | TA3 | (*2) | b1=1 | b2=1 or b1=1 |  |  |  | b1=1 or b2=1 or b3=1 |
|  | TB3,TC3, TD3 | (*2) | Any value |  |  |  |  |  |
|  | TA4 | b1=1 | b1=1 | b2=1 or b1=1 |  |  |  | b1=1 or b2=1 or b3=1 |
|  | TB4,TC4 TD4 | Any value |  |  |  |  |  |  |

For the meaning of Vcc parameter please refer "activate ICC command".

(*1) ICRW does not generate Vpp.

(*2) FH (T=15) is prohibited in TD2 l.s.nibble.

ANNEX2 	TA1 values supported in specific mode.

Table A2-1: Supportable TA1 values


| Vcc | Condition | Support | Communication speed (F,D) |
|---|---|---|---|
| 30H | TA1 = ‘any’ and TA2=none (Negotiable mode) | Yes | Comply with table A2-2 |
| 30H | TA1 = ‘any’ and TA2.b5=0 (Specific mode) | Yes (*1) | Comply with table A2-3 |
| 30H | TA2.b5=1 | No | - |
| 33H 35H 36H 38H | TA1 = ‘any’ and TA2=none (Negotiable mode) | Yes | Comply with table A2-2 |
| 33H 35H 36H 38H | TA1=‘any’ and TA2.b5=0 (Specific mode) | Yes (*1) | Comply with table A2-3 |
| 33H 35H 36H 38H | TA1=’any’ and TA2.b5=1 | Yes | F=372, D=1 |

(*1) When TA1 exists in following tables, ICRW supports its TA1.

Table A2-2 – Supportable TA1 values and PPS request in EMV/ISO mode


| ATR |  |  | PPS request |  |  | Transmission speed |
|---|---|---|---|---|---|---|
| TA1 | F | D | PPS1 | F | D |  |
| 12H | 372 | 2 | 12H | 372 | 2 | Transmission speed depends on PPS response of PPS1 (*1). |
| 13H | 372 | 4 | 13H | 372 | 4 | Transmission speed depends on PPS response of PPS1 (*1). |
| 92H | 512 | 2 | 92H | 512 | 2 | Transmission speed depends on PPS response of PPS1 (*1). |
| 93H | 512 | 4 | 93H | 512 | 4 | Transmission speed depends on PPS response of PPS1 (*1). |
| All other values of TA1 |  |  | none |  |  | IC card : f=4.80MHz, speed=12,903 bps |

(*1)  If the card returns echoing PPS1, transmission speed is changed to table A2-3. If the card doesn’t transmit PPS1, transmission speed is default (not changed).

Table A2-3 – Supportable TA1 in case of specific mode


| TA1 | F | D | f (MHz) | Transmission speed (bps) = 1/(current etu) current etu = F/(D*f) |
|---|---|---|---|---|
| 11H | 372 | 1 | 4.8MHz | 12,903 bps |
| 12H | 372 | 2 | 4.8MHz | 25,806 bps |
| 13H | 372 | 4 | 4.8MHz | 51,613 bps |
| 91H | 512 | 1 | 4.8MHz | 9,375 bps |
| 92H | 512 | 2 | 4.8MHz | 18,750 bps |
| 93H | 512 | 4 | 4.8MHz | 37,500 bps |

Table A-2 – Supportable TA1 values and PPS reqeust


| D/F | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 9 | A | B | C | D |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 |  |  |  |  |  |  |  |  |  |  |  |  |
| 2 | 02 (21505) | 12 (21505) | 22 (14337) |  |  |  |  | 92 (15625) |  |  |  |  |
| 3 | 03 (43011) | 13 (43011) |  | 33 (21505) | 43 (14337) |  |  | 93 (31250) | A3 (20833) | B3 (15625) |  |  |
| 4 |  |  |  | 34 (43011) |  | 54 (21505) |  | 94 (62500) | A4 (41667) | B4 (31250) | C4 (20833) | D4 (15625) |
| 5 |  |  |  |  |  | 55 (43011) |  |  |  | B5 (62500) | C5 (41667) | D5 (31250) |
| 6 |  |  |  |  |  |  |  |  |  |  |  | D6 (62500) |
| 7 |  |  |  |  |  |  |  |  |  |  |  |  |
| 8 |  |  |  |  | 48 (43011) | 58 (32258) | 68 (25806) |  | A8 (62500) |  | C8 (31250) |  |
| 9 |  |  |  |  |  |  | 69 (43011) |  |  |  |  |  |

(  ) : communication speed (bps).  CLK frequency is 4.00MHz.

Note 1) PPS1 of PPS request is the same as TA1.

Note 2) If the card returns echoing PPS1, transmission speed is changed to table A-2. If the card doesn’t transmit PPS1, transmission speed is default(not changed).

Table A- 3 – Supportable TA1 in case of specific mode


| D/F | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 9 | A | B | C | D |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 01 (10735) | 11 (10735) | 21 (7168) | 31 (5376) | 41 (3584) | 51 (2688) | 61 (2151) | 91 (7813) | A1 (5208) | B1 (3906) | C1 (2604) | D1 (1953) |
| 2 | 02 (21505) | 12 (21505) | 22 (14337) | 32 (10735) | 42 (7168) | 52 (5376) | 62 (4301) | 92 (15625) | A2 (10417) | B2 (7813) | C2 (5208) | D2 (3906) |
| 3 | 03 (43011) | 13 (43011) |  | 33 (21505) | 43 (14337) | 53 (10753) | 63 (8602) | 93 (31250) | A3 (20833) | B3 (15625) | C3 (10417) | D3 (7813) |
| 4 |  |  |  | 34 (43011) |  | 54 (21505) |  | 94 (62500) | A4 (41667) | B4 (31250) | C4 (20833) | D4 (15625) |
| 5 |  |  |  |  |  | 55 (43011) |  |  |  | B5 (62500) | C5 (41667) | D5 (31250) |
| 6 |  |  |  |  |  |  |  |  |  |  |  | D6 (62500) |
| 7 |  |  |  |  |  |  |  |  |  |  |  |  |
| 8 |  |  |  |  | 48 (43011) | 58 (32258) | 68 (25806) |  | A8 (62500) |  | C8 (31250) |  |
| 9 |  |  |  |  |  |  | 69 (43011) |  |  |  |  |  |

(  ) : communication speed (bps).  CLK frequency is 4.00MHz.

ANNEX3  Values of ATR parameter

Supported values of ATR


| Vcc ATR |  | 30H | 33H | 35H |  |  | 36H | 38H |
|---|---|---|---|---|---|---|---|---|
| Vcc ATR |  | Supported values |  |  |  |  |  |  |
| TS |  | 3FH, 3BH |  |  |  |  |  |  |
| T0 |  | any value |  |  |  |  |  |  |
| TA1 |  | See ANNEX1 |  |  |  |  |  |  |
| TB1 |  | 00H (cold reset) Any value (warm reset)  (*1) | Any value (*1) |  |  |  |  |  |
| TC1 |  | Any value |  |  |  |  |  |  |
| TD1 |  | m.s. nibble : any value l.s. nibble : 0 or 1 |  |  |  |  |  |  |
| TA2 |  | See ANNEX 1 and TA2 l.s.nibble = TD1 l.s.nibble | See ANNEX 1 |  |  |  |  |  |
| TB2 |  | None (prohibit) | Any value (*1) |  |  |  |  |  |
| TC2 |  | 01H… FFH |  |  |  |  |  |  |
| TD2 |  | m.s. nibble : any value l.s. nibble : 1, E | m.s. nibble : any value l.s. nibble : any value |  |  |  |  |  |
| NOT T=15 |  | 10H...FEH | 10H...FEH |  |  |  |  |  |
|  | TA3,TA4 | 10H...FEH | 10H...FEH |  |  |  |  |  |
|  | TB3,TB4 | m.s. nibble : 0...4 and l.s. nibble : 0...5 and 2CWI > (N+1) | m.s. nibble : 0...9 and l.s. nibble : 0...15 and 2CWI > (N+1) |  |  |  |  |  |
|  | TC3,TC4 | 00 | Any value |  |  |  |  |  |
|  | TD3,TD4 | any value | any value |  |  |  |  |  |
| T=15 |  | (*2) | b1=1 | b2=1 or b1=1 |  |  |  | b1=1 or b2=1 or b3=1 |
|  | TA3 | (*2) | b1=1 | b2=1 or b1=1 |  |  |  | b1=1 or b2=1 or b3=1 |
|  | TB3,TC3, TD3 | (*2) | any value |  |  |  |  |  |
|  | TA4 | b1=1 | b1=1 | b2=1 or b1=1 |  |  |  | b1=1 or b2=1 or b3=1 |
|  | TB4,TC4 TD4 | any value |  |  |  |  |  |  |

A meaning of Vcc parameter please refer "activate ICC command".

(*1) ICRW does not generate Vpp.

(*2) FH(T=15) is prohibited in TD2 l.s.nibble.
