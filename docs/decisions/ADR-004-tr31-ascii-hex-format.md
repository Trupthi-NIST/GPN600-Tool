# ADR-004: TR-31 Block Fully in ASCII HEX Format

## Status

Accepted

## Context

Spec ASL-NP-37625-03 §6.1 states that the 144-byte TR-31 key block sent to the device must be
ASCII-printable. Initial implementation assembled the block with binary ciphertext and MAC bytes,
causing negative responses (command data error) from the device.

The spec description (p.21, item structure) specifies that the ciphertext and MAC fields are
transmitted as ASCII hexadecimal character strings, not as raw binary data.

## Decision

After AES-128-CBC encryption and CMAC-AES-128 MAC computation, convert both results to
uppercase hex-ASCII before assembling the final block:

```csharp
// 48 bytes binary ciphertext → 96 ASCII characters
string ciphertextHex = BitConverter.ToString(ciphertext).Replace("-", "");
byte[] ciphertextAscii = Encoding.ASCII.GetBytes(ciphertextHex);  // 96 bytes

// 16 bytes binary MAC → 32 ASCII characters
string macHex = BitConverter.ToString(mac).Replace("-", "");
byte[] macAscii = Encoding.ASCII.GetBytes(macHex);  // 32 bytes
```

Final block assembly (Tr31Aes128Crypto.cs:84–90):

```
Header (16 bytes ASCII)       "D0144K1AD00N0000"
Ciphertext (96 bytes hex-ASCII)  "59C3A14EA826..."
MAC (32 bytes hex-ASCII)         "7D750314A06B..."
Total: 144 bytes, all printable ASCII
```

The header (16 ASCII characters) is written as-is. The 16-byte KEY_LENGTH_FIELD and 16-byte key
and 30-byte random padding together form the 48-byte AES-CBC plaintext, which encrypts to 48
binary bytes, then hex-encodes to 96 ASCII characters.

## Consequences

### Positive

- Device accepts the TR-31 block (positive responses confirmed on hardware for CGQ/CGR/CG7/CG8
  and in bench testing for CGS/CGT)
- Block is human-readable in trace logs
- Matches the spec's ASCII format requirement exactly

### Negative

- Ciphertext occupies 96 bytes wire-format instead of 48 bytes binary — block is larger than
  the minimum theoretically possible, but this is mandated by the spec and device firmware

## References

- ASL-NP-37625-03 §6.1 — TR-31 key block format (p.21 header + ciphertext + MAC structure)
- Tr31Aes128Crypto.cs:83–90 — block assembly implementation
- ADR description applies to all three key-injection helpers:
  EncryptKeKeyAes128, EncryptKwaKeyAes128, EncryptKwpKeyAes128
