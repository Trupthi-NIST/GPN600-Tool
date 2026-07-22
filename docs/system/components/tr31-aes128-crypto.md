# Tr31Aes128Crypto

## Responsibility

TR-31 key block construction for the GPN600-001 security commands. Produces 144-byte fully
ASCII-printable key blocks per spec ASL-NP-37625-03 §6.1, using AES-128 throughout
(CMAC-AES-128 for key derivation and MAC, AES-128-CBC for encryption). There is no Triple-DES
and no RSA in this class.

## Public Interface

```csharp
public static class Tr31Aes128Crypto
{
    // CGQ and CGS payloads: wrap a key (Ke) under KBPK (Km or Ke).
    // Header: D0144K1AD00N0000
    static byte[] EncryptKeKeyAes128(byte[] kbpk, byte[] keyData, string portName = null);

    // CGR payload: wrap Kwa under Ke.
    // Header: D0144D0AB00N0000
    static byte[] EncryptKwaKeyAes128(byte[] kbpk, byte[] keyData, string portName = null);

    // CGT payload: wrap Kwp under Ke.
    // Header: D0144D0AB00N0000 (same as Kwa per spec p.21, confirmed by team)
    static byte[] EncryptKwpKeyAes128(byte[] kbpk, byte[] keyData, string portName = null);
}
```

All three methods validate that `kbpk` and `keyData` are exactly 16 bytes, then delegate to the
private `EncryptKeyBlock` implementation (Tr31Aes128Crypto.cs:57).

## TR-31 Block Structure

```
┌──────────────────────────────────────────────────────────────┐
│ Total: 144 bytes, entirely ASCII-printable                   │
├──────────────────┬──────────────────────┬────────────────────┤
│ Header           │ Ciphertext           │ MAC                │
│ 16 bytes ASCII   │ 96 bytes hex-ASCII   │ 32 bytes hex-ASCII │
└──────────────────┴──────────────────────┴────────────────────┘
```

Header examples (Tr31Aes128Crypto.cs:27–47):

| Command | Header | Meaning |
|---------|--------|---------|
| CGQ, CGS | `D0144K1AD00N0000` | Version D, 144 bytes, Key Usage K1, AES, Mode D (Data), Exportability 00, Opt. Blocks none |
| CGR, CGT | `D0144D0AB00N0000` | Version D, 144 bytes, Key Usage D0, AES, Mode B (Both Encrypt+Decrypt), Exportability 00 |

Header format: `D` + total-length(4 decimal) + key-usage(2) + `A` + mode(1) + `00N0000`
(Tr31Aes128Crypto.cs:49–55).

## Encryption Algorithm

### Subkey Derivation (CMAC-AES-128, RFC 4493)

Two subkeys are derived from the KBPK (Tr31Aes128Crypto.cs:69–70):

```
L = AES-ECB(KBPK, 0x00...00)          # 16-byte zero block

K1 = LeftShift(L);     if MSB(L)=1 then K1[15] ^= 0x87
K2 = LeftShift(K1);    if MSB(K1)=1 then K2[15] ^= 0x87

ENC_KEY = CMAC-AES128(KBPK, KDID_ENC_KEY)
MAC_KEY = CMAC-AES128(KBPK, KDID_MAC_KEY)
```

KDID values per spec §6.1(a) (Tr31Aes128Crypto.cs:15–16):

| Key | KDID (8 bytes) |
|-----|----------------|
| ENC_KEY | `01 00 00 00 00 02 00 80` |
| MAC_KEY | `01 00 01 00 00 02 00 80` |

### Plaintext and Padding

30 random padding bytes are appended after the 16-byte key to reach the 48-byte plaintext
(KeyLength-field(2) + Key(16) + Padding(30) = 48 bytes). This produces a 48-byte binary
ciphertext which hex-encodes to 96 ASCII characters (Tr31Aes128Crypto.cs:21, 72–73).

### MAC Computation

```
MAC_input = Header(16 bytes ASCII) || KEY_LENGTH_FIELD(2) || Key(16) || Padding(30)
MAC = CMAC-AES128(MAC_KEY, MAC_input)   # 16 bytes
```

KEY_LENGTH_FIELD is `0x00 0x80` (128 bits, fixed regardless of padding) (Tr31Aes128Crypto.cs:19).

### Encryption

```
Plaintext  = KEY_LENGTH_FIELD(2) || Key(16) || Padding(30)    # 48 bytes
Ciphertext = AES-128-CBC(ENC_KEY, IV=MAC, Plaintext)          # 48 bytes binary
           → hex-encode → 96 bytes ASCII
```

The MAC is used as the AES-CBC IV (Tr31Aes128Crypto.cs:81).

### Final Block Assembly

```python
output = Header_ASCII(16) + HexEncode(Ciphertext)(96) + HexEncode(MAC)(32)
       = 144 bytes total, all printable ASCII
```

## Trace Integration

When `portName` is not null, intermediate values (KBPK, key data, header, final block) are
written to the NidecLib trace log via `NidecLibWrapper.TraceWrite`. Trace failures are silently
swallowed so they cannot break crypto (Tr31Aes128Crypto.cs:192–196).

## File Location

`Models/Cryptography/Tr31Aes128Crypto.cs`
