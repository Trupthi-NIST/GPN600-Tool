# ANNEX5  Sequence of activating IC card

1. In case of Vcc=30H

(*1) ICRW initiates the deactivation of ICC, and sends back error code " 61".

(*2) After ICRW received ATR which shows T=1 protocol, ICRW transmits S (IFSreq) to ICC. If S (IFSresp) can't be received properly from ICC, ICRW initiates the deactivation of ICC, and sends back error code " 63" or "64".

When S (IFSresp) is received properly in the above or when ATR is not T=1 protocol, ICRW transmits the contents of ATR which is received from ICC to HOST.

(*3) When ATR content is not based on such protocol, which is supported by ICRW, error code "69" with ATR data will be sent back and ICRW will deactivate the IC card.

(Reference: EMV Integrated Circuit Card Specification for Payment Systems. Version 4.3 November 2011)

2. In case of Vcc=33H

(*4) ICRW initiates the deactivation of ICC, and sends back error code " 61".

(*5) ICRW checks IC-card's class indicator, which is not supported by ICRW, error code "66" with ATR data will be sent back and ICRW will deactivate the IC card.

(*6) After ICRW received ATR which shows T=1 protocol, ICRW transmits S (IFSreq) to ICC. If S (IFSresp) can't be received properly from ICC, ICRW initiates the deactivation of ICC, and sends back error code " 63" or "64". When S (IFSresp) is received properly in the above or when ATR is not T=1 protocol, ICRW transmits the contents of ATR which is received from ICC to HOST.

(*7) When ATR content is not based on such protocol, which is supported by ICRW, error code "66" with ATR data will be sent back and ICRW will deactivate the IC card.

(Reference: ISO/IEC 7816-3)

3. In case of Vcc=35H or 36H

(*8) ICRW initiates the deactivation of ICC, and sends back error code " 61".

(*9) ICRW checks IC-card's class indicator, which is not supported by ICRW, error code "66" with ATR data will be sent back and ICRW will deactivate the IC card.

(*10) After ICRW received ATR which shows T=1 protocol, ICRW transmits S (IFSreq) to ICC. if S (IFSresp) can't be received properly from ICC, ICRW initiates the deactivation of ICC, and sends back error code " 63" or "64".

When S (IFSresp) is received properly in the above or when ATR is not T=1 protocol, ICRW transmits the contents of ATR which is received from ICC to HOST.

(*11) When ATR content is not based on such protocol, which is supported by ICRW, error code "66" with ATR data will be sent back and ICRW will deactivate the IC card.

(Reference: ISO/IEC 7816-3)

4. ICC power on command (CI08) sequence

(*12) ICRW initiates the deactivation of ICC, and sends back error code " 61".

(*13) ICRW checks IC-card's class indicator, which is not supported by ICRW, error code "66" with ATR data will be sent back and ICRW will deactivate the IC card.

(*14) After ICRW received ATR which shows T=1 protocol, ICRW transmits S (IFSreq) to ICC. If S (IFSresp) can't be received properly from ICC, ICRW initiates the deactivation of ICC, and sends back error code "61". When S (IFSresp) is received properly in the above or when ATR is not T=1 protocol, ICRW transmits the contents of ATR which is received from ICC to HOST.

(*15) When ATR content is not based on such protocol, which is supported by ICRW, error code "66" with ATR data will be sent back and ICRW will deactivate the IC card.

(Reference: ISO/IEC 7816-3)
