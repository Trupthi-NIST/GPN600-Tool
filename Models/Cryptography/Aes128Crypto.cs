using System;
using System.Security.Cryptography;

namespace GPN600_001_Testtool.Models.Cryptography
{
    public static class Aes128Crypto
    {
        public static byte[] EncryptAes128(byte[] key, byte[] data)
        {
            if (key == null || key.Length != 16)
                throw new ArgumentException("Key must be 16 bytes for AES128", nameof(key));
            if (data == null || (data.Length != 16 && data.Length != 32))
                throw new ArgumentException("Data must be 16 or 32 bytes", nameof(data));

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                using (var encryptor = aes.CreateEncryptor())
                {
                    return encryptor.TransformFinalBlock(data, 0, data.Length);
                }
            }
        }

        public static byte[] DecryptAes128(byte[] key, byte[] encryptedData)
        {
            if (key == null || key.Length != 16)
                throw new ArgumentException("Key must be 16 bytes for AES128", nameof(key));
            if (encryptedData == null || (encryptedData.Length != 16 && encryptedData.Length != 32))
                throw new ArgumentException("Encrypted data must be 16 or 32 bytes", nameof(encryptedData));

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(encryptedData, 0, encryptedData.Length);
                }
            }
        }

        public static byte[] HexStringToBytes(string hexString)
        {
            if (string.IsNullOrEmpty(hexString))
                throw new ArgumentException("Hex string cannot be null or empty", nameof(hexString));

            hexString = hexString.Replace(" ", "").Replace("-", "");
            if (hexString.Length % 2 != 0)
                throw new ArgumentException("Hex string must have even number of characters", nameof(hexString));

            byte[] result = new byte[hexString.Length / 2];
            for (int i = 0; i < result.Length; i++)
                result[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);
            return result;
        }

        public static string BytesToHexString(byte[] bytes, bool spaceSeparated = true)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            return spaceSeparated
                ? BitConverter.ToString(bytes).Replace("-", " ")
                : BitConverter.ToString(bytes).Replace("-", "");
        }

        public static void SecureClear(byte[] data)
        {
            if (data != null) Array.Clear(data, 0, data.Length);
        }

        public static bool IsValidHexString(string hexString, int expectedBytes = 0)
        {
            if (string.IsNullOrEmpty(hexString)) return false;
            string clean = hexString.Replace(" ", "").Replace("-", "");
            if (expectedBytes > 0 && clean.Length != expectedBytes * 2) return false;
            if (clean.Length % 2 != 0) return false;
            foreach (char c in clean)
                if (!Uri.IsHexDigit(c)) return false;
            return true;
        }

        public static byte[] GenerateRandomKey(int keySize)
        {
            if (keySize <= 0)
                throw new ArgumentException("Key size must be greater than 0", nameof(keySize));

            byte[] key = new byte[keySize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(key);
            }
            return key;
        }

        //Adding new methods for AES-CBC AND AES-ECB
        /// <summary>AES-128-CBC decrypt with given IV.</summary>
        public static byte[] DecryptAesCbc(byte[] ciphertext, byte[] key, byte[] iv)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.None;
                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(ciphertext, 0, ciphertext.Length);
                }
            }
        }

        /// <summary>AES-128-CBC encrypt with given IV.</summary>
        public static byte[] EncryptAesCbc(byte[] plaintext, byte[] key, byte[] iv)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.None;
                using (var encryptor = aes.CreateEncryptor())
                {
                    return encryptor.TransformFinalBlock(plaintext, 0, plaintext.Length);
                }
            }
        }

        /// <summary>AES-128-ECB encrypt (any length, no padding).</summary>
        public static byte[] EncryptAesEcb(byte[] plaintext, byte[] key)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                using (var encryptor = aes.CreateEncryptor())
                {
                    return encryptor.TransformFinalBlock(plaintext, 0, plaintext.Length);
                }
            }
        }

        /// <summary>AES-128-ECB decrypt (any length, no padding).</summary>
        public static byte[] DecryptAesEcb(byte[] ciphertext, byte[] key)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(ciphertext, 0, ciphertext.Length);
                }
            }
        }

        /// <summary>AES-CMAC per NIST SP 800-38B / RFC 4493.</summary>
        public static byte[] CalculateCmac(byte[] data, byte[] key)
        {
            if (key == null || key.Length != 16)
                throw new ArgumentException("CMAC key must be 16 bytes.", nameof(key));
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            byte[] l = EncryptAesEcb(new byte[16], key);
            byte[] k1 = CmacDouble(l);
            byte[] k2 = CmacDouble(k1);

            int blockCount = Math.Max(1, (data.Length + 15) / 16);
            bool completeLastBlock = data.Length > 0 && data.Length % 16 == 0;
            byte[] lastBlock = new byte[16];
            int lastOffset = (blockCount - 1) * 16;

            if (completeLastBlock)
            {
                Buffer.BlockCopy(data, lastOffset, lastBlock, 0, 16);
                XorInPlace(lastBlock, k1);
            }
            else
            {
                int remaining = data.Length - lastOffset;
                if (remaining > 0)
                    Buffer.BlockCopy(data, lastOffset, lastBlock, 0, remaining);
                lastBlock[remaining] = 0x80;
                XorInPlace(lastBlock, k2);
            }

            byte[] state = new byte[16];
            for (int block = 0; block < blockCount - 1; block++)
            {
                for (int i = 0; i < 16; i++)
                    state[i] ^= data[(block * 16) + i];
                state = EncryptAesEcb(state, key);
            }

            XorInPlace(state, lastBlock);
            return EncryptAesEcb(state, key);
        }

        /// <summary>
        /// Derives the ANSI X9.24-1 two-key TDES DUKPT transaction key from a BDK and KSN.
        /// </summary>
        public static byte[] DeriveDukptKey(byte[] bdk, byte[] ksn)
        {
            byte[] ipek = DeriveDukptIpek(bdk, ksn);
            try
            {
                return DeriveDukptKeyFromIpek(ipek, ksn);
            }
            finally
            {
                SecureClear(ipek);
            }
        }

        /// <summary>Derives a two-key TDES DUKPT IPEK from a BDK and 10-byte KSN.</summary>
        public static byte[] DeriveDukptIpek(byte[] bdk, byte[] ksn)
        {
            ValidateDukptInputs(bdk, ksn, "BDK");

            byte[] maskedKsn = new byte[8];
            Buffer.BlockCopy(ksn, 0, maskedKsn, 0, 8);
            maskedKsn[7] &= 0xE0;

            byte[] left = EncryptTripleDesEcb(maskedKsn, bdk);
            byte[] maskedBdk = Xor(bdk, DukptKeyMask);
            byte[] right = EncryptTripleDesEcb(maskedKsn, maskedBdk);
            byte[] ipek = new byte[16];
            Buffer.BlockCopy(left, 0, ipek, 0, 8);
            Buffer.BlockCopy(right, 0, ipek, 8, 8);

            SecureClear(maskedBdk);
            SecureClear(left);
            SecureClear(right);
            return ipek;
        }

        /// <summary>Derives a transaction key from an already-provisioned IPEK and KSN.</summary>
        public static byte[] DeriveDukptKeyFromIpek(byte[] ipek, byte[] ksn)
        {
            ValidateDukptInputs(ipek, ksn, "IPEK");

            int counter = ((ksn[7] & 0x1F) << 16) | (ksn[8] << 8) | ksn[9];
            byte[] ksnRegister = new byte[8];
            Buffer.BlockCopy(ksn, 2, ksnRegister, 0, 8);
            ksnRegister[5] &= 0xE0;
            ksnRegister[6] = 0x00;
            ksnRegister[7] = 0x00;

            byte[] currentKey = (byte[])ipek.Clone();
            for (int shiftRegister = 0x100000; shiftRegister > 0; shiftRegister >>= 1)
            {
                if ((counter & shiftRegister) == 0) continue;

                ksnRegister[5] |= (byte)((shiftRegister >> 16) & 0x1F);
                ksnRegister[6] |= (byte)((shiftRegister >> 8) & 0xFF);
                ksnRegister[7] |= (byte)(shiftRegister & 0xFF);

                byte[] nextKey = GenerateDukptKey(currentKey, ksnRegister);
                SecureClear(currentKey);
                currentKey = nextKey;
            }

            return currentKey;
        }

        /// <summary>Creates the PIN-encryption variant of a TDES DUKPT transaction key.</summary>
        public static byte[] DeriveDukptPinKey(byte[] transactionKey)
        {
            ValidateDukptKey(transactionKey, nameof(transactionKey));
            return Xor(transactionKey, DukptPinVariant);
        }

        /// <summary>
        /// Creates the data-encryption key variant, including the standard one-way key step.
        /// </summary>
        public static byte[] DeriveDukptDataKey(byte[] transactionKey)
        {
            ValidateDukptKey(transactionKey, nameof(transactionKey));
            byte[] variantKey = Xor(transactionKey, DukptDataVariant);
            byte[] leftInput = new byte[8];
            byte[] rightInput = new byte[8];
            Buffer.BlockCopy(variantKey, 0, leftInput, 0, 8);
            Buffer.BlockCopy(variantKey, 8, rightInput, 0, 8);
            byte[] left = EncryptTripleDesEcb(leftInput, variantKey);
            byte[] right = EncryptTripleDesEcb(rightInput, variantKey);
            byte[] dataKey = new byte[16];
            Buffer.BlockCopy(left, 0, dataKey, 0, 8);
            Buffer.BlockCopy(right, 0, dataKey, 8, 8);

            SecureClear(variantKey);
            SecureClear(leftInput);
            SecureClear(rightInput);
            SecureClear(left);
            SecureClear(right);
            return dataKey;
        }

        public static byte[] EncryptTripleDesEcb(byte[] plaintext, byte[] key)
        {
            return TransformTripleDes(plaintext, key, CipherMode.ECB, new byte[8], true);
        }

        public static byte[] DecryptTripleDesEcb(byte[] ciphertext, byte[] key)
        {
            return TransformTripleDes(ciphertext, key, CipherMode.ECB, new byte[8], false);
        }

        public static byte[] DecryptTripleDesCbc(byte[] ciphertext, byte[] key, byte[] iv)
        {
            if (iv == null || iv.Length != 8)
                throw new ArgumentException("TDES IV must be 8 bytes.", nameof(iv));
            return TransformTripleDes(ciphertext, key, CipherMode.CBC, iv, false);
        }

        private static readonly byte[] DukptKeyMask = HexStringToBytes(
            "C0C0C0C000000000C0C0C0C000000000");

        private static readonly byte[] DukptPinVariant = HexStringToBytes(
            "00000000000000FF00000000000000FF");

        private static readonly byte[] DukptDataVariant = HexStringToBytes(
            "0000000000FF00000000000000FF0000");

        private static byte[] GenerateDukptKey(byte[] key, byte[] ksnRegister)
        {
            byte[] left = EncryptDukptRegister(Xor(key, DukptKeyMask), ksnRegister);
            byte[] right = EncryptDukptRegister(key, ksnRegister);
            byte[] result = new byte[16];
            Buffer.BlockCopy(left, 0, result, 0, 8);
            Buffer.BlockCopy(right, 0, result, 8, 8);
            SecureClear(left);
            SecureClear(right);
            return result;
        }

        private static byte[] EncryptDukptRegister(byte[] key, byte[] register)
        {
            byte[] leftKey = new byte[8];
            byte[] rightKey = new byte[8];
            Buffer.BlockCopy(key, 0, leftKey, 0, 8);
            Buffer.BlockCopy(key, 8, rightKey, 0, 8);
            byte[] input = Xor(rightKey, register);
            byte[] encrypted;
            using (var des = DES.Create())
            {
                des.Key = leftKey;
                des.Mode = CipherMode.ECB;
                des.Padding = PaddingMode.None;
                using (var transform = des.CreateEncryptor())
                    encrypted = transform.TransformFinalBlock(input, 0, input.Length);
            }

            byte[] result = Xor(encrypted, rightKey);
            SecureClear(leftKey);
            SecureClear(rightKey);
            SecureClear(input);
            SecureClear(encrypted);
            SecureClear(key);
            return result;
        }

        private static byte[] TransformTripleDes(
            byte[] input, byte[] key, CipherMode mode, byte[] iv, bool encrypt)
        {
            ValidateDukptKey(key, nameof(key));
            if (input == null || input.Length == 0 || input.Length % 8 != 0)
                throw new ArgumentException("TDES data must be a non-empty multiple of 8 bytes.", nameof(input));

            using (var tdes = TripleDES.Create())
            {
                tdes.Key = key;
                tdes.Mode = mode;
                tdes.Padding = PaddingMode.None;
                if (mode != CipherMode.ECB) tdes.IV = iv;
                using (var transform = encrypt ? tdes.CreateEncryptor() : tdes.CreateDecryptor())
                    return transform.TransformFinalBlock(input, 0, input.Length);
            }
        }

        private static void ValidateDukptInputs(byte[] key, byte[] ksn, string keyName)
        {
            ValidateDukptKey(key, keyName);
            if (ksn == null || ksn.Length != 10)
                throw new ArgumentException("KSN must be 10 bytes.", nameof(ksn));
        }

        private static void ValidateDukptKey(byte[] key, string parameterName)
        {
            if (key == null || key.Length != 16)
                throw new ArgumentException("Two-key TDES DUKPT key must be 16 bytes.", parameterName);
        }

        private static byte[] Xor(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                throw new ArgumentException("XOR operands must have equal lengths.");
            byte[] result = new byte[left.Length];
            for (int i = 0; i < result.Length; i++) result[i] = (byte)(left[i] ^ right[i]);
            return result;
        }

        private static void XorInPlace(byte[] target, byte[] value)
        {
            for (int i = 0; i < target.Length; i++) target[i] ^= value[i];
        }

        private static byte[] CmacDouble(byte[] input)
        {
            byte[] output = new byte[16];
            byte carry = 0;
            for (int i = 15; i >= 0; i--)
            {
                byte nextCarry = (byte)((input[i] & 0x80) != 0 ? 1 : 0);
                output[i] = (byte)((input[i] << 1) | carry);
                carry = nextCarry;
            }
            if (carry != 0) output[15] ^= 0x87;
            return output;
        }
    }
}
