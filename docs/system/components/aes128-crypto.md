# Aes128Crypto

## Responsibility

AES-128 ECB encrypt/decrypt and supporting utilities. Used by `DeviceManager` for challenge
verification (CG7/CG8), PIN block host-decryption (DecryptPinBlock), key generation, and
hex conversion. Used internally by `Tr31Aes128Crypto` for the CMAC single-block primitive.

There is no AES-CBC, no Triple-DES, and no asymmetric crypto in this class.

## Public Interface

```csharp
public static class Aes128Crypto
{
    // AES-128 ECB, no padding. data must be 16 or 32 bytes. (Aes128Crypto.cs:8)
    static byte[] EncryptAes128(byte[] key, byte[] data);

    // AES-128 ECB, no padding. encryptedData must be 16 or 32 bytes. (Aes128Crypto.cs:27)
    static byte[] DecryptAes128(byte[] key, byte[] encryptedData);

    // Hex string → byte array. Strips spaces and hyphens. (Aes128Crypto.cs:46)
    static byte[] HexStringToBytes(string hexString);

    // byte array → hex string, optionally space-separated. (Aes128Crypto.cs:61)
    static string BytesToHexString(byte[] bytes, bool spaceSeparated = true);

    // Zero-fill array in place (for key material wipe). (Aes128Crypto.cs:69)
    static void SecureClear(byte[] data);

    // Validate hex string; optionally check expected byte count. (Aes128Crypto.cs:73)
    static bool IsValidHexString(string hexString, int expectedBytes = 0);

    // Generate a cryptographically random key of keySize bytes. (Aes128Crypto.cs:85)
    static byte[] GenerateRandomKey(int keySize);
}
```

## Behaviour Notes

- `EncryptAes128` and `DecryptAes128` both use `CipherMode.ECB` with `PaddingMode.None`.
  The caller is responsible for ensuring the data length is exactly 16 or 32 bytes
  (Aes128Crypto.cs:15–16, 33–34).
- `SecureClear` calls `Array.Clear` to zero the array. It is a no-op on null input
  (Aes128Crypto.cs:70–72). All key material in `DeviceManager` and `Tr31Aes128Crypto` is
  cleared through this method in `finally` blocks.
- `GenerateRandomKey` uses `RandomNumberGenerator.Create()` (cryptographically secure RNG)
  (Aes128Crypto.cs:90–93).

## Usage in DeviceManager

| Operation | Call |
|-----------|------|
| CG7 — decrypt device challenge | `DecryptAes128(kwaBytes, encryptedRndA)` |
| CG8 — encrypt host challenge | `EncryptAes128(kwaBytes, mixed32bytes)` |
| CG8 — verify device response | `DecryptAes128(kwaBytes, encryptedRndB)` |
| DecryptPinBlock step 1 | `DecryptAes128(_currentKwp, _lastEncryptedPinBlock)` |
| DecryptPinBlock step 3 | `DecryptAes128(_currentKwp, intermediateA)` |
| Key generation | `GenerateRandomKey(16)` (Ke, Kwa, Kwp when not provided by caller) |

## File Location

`Models/Cryptography/Aes128Crypto.cs`
