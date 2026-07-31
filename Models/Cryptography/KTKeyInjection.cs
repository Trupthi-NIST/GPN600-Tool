//using System;
//using System.Security.Cryptography;
//using System.Threading.Tasks;
//using GPN600_001_Testtool.Models.Communication;
//using GPN600_001_Testtool.Models.Device;

//namespace GPN600_001_Testtool.Models.Cryptography
//{
//    /// <summary>
//    /// Kt (temporary key) injection via RSA-2048 mutual authentication.
//    /// Protocol steps 3.1.1–3.1.4 (CGP/CGQ/CGR/CGS = 0x50/0x51/0x52/0x53).
//    /// Uses DeviceManager.ExecuteCommand directly — same pattern as InjectMasterKeyAsync.
//    /// </summary>
//    public class KtKeyInjection
//    {
//        private readonly DeviceManager _deviceManager;

//        private RSACryptoServiceProvider _rsaKdh;        // Host key pair (SKDH/VKDH)
//        private RSACryptoServiceProvider _rsaKrd;        // Device verification key (VKRD)
//        private RSACryptoServiceProvider _rsaKrdEncrypt; // Device encryption key (EKRD)

//        // Kt injection uses a long timeout — RSA operations on the device are slow.
//        private const uint KtCommandTimeoutMs = 300000;

//        public KtKeyInjection(DeviceManager deviceManager)
//        {
//            _deviceManager = deviceManager ?? throw new ArgumentNullException(nameof(deviceManager));
//        }

//        /// <summary>
//        /// Run the full Kt injection flow. Returns the KCV on success, null on failure.
//        /// </summary>
//        public async Task<byte[]> ExecuteKtInjectionAsync(string ktHex)
//        {
//            try
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.INFO, "=== Kt Injection Flow Started ===");

//                // Step 1: Parse and validate Kt
//                byte[] kt = ParseKtHex(ktHex);

//                // Step 2: Generate host RSA-2048 key pair
//                GenerateKdhKeyPair();

//                // Step 3.1.1: BindStart — send VKDH modulus, receive VKRD + EKRD
//                if (!await ExecuteBindStart())
//                {
//                    _deviceManager.Log(Models.Logging.LogLevel.ERROR, "Kt injection failed at BindStart (CGP).");
//                    return null;
//                }

//                // Step 3.1.2: ExchangeAuthData — exchange random challenges
//                byte[] rkrd = await ExecuteExchangeAuthData();
//                if (rkrd == null)
//                {
//                    _deviceManager.Log(Models.Logging.LogLevel.ERROR, "Kt injection failed at ExchangeAuthData (CGQ).");
//                    return null;
//                }

//                // Step 3.1.3: BindExecute — complete mutual authentication
//                if (!await ExecuteBindExecute(rkrd))
//                {
//                    _deviceManager.Log(Models.Logging.LogLevel.ERROR, "Kt injection failed at BindExecute (CGR).");
//                    return null;
//                }

//                // Step 3.1.4: KeyTransport — inject the Kt
//                byte[] kcv = await ExecuteKeyTransport(kt);
//                if (kcv == null)
//                {
//                    _deviceManager.Log(Models.Logging.LogLevel.ERROR, "Kt injection failed at KeyTransport (CGS).");
//                    return null;
//                }

//                _deviceManager.Log(Models.Logging.LogLevel.SUCC, "=== Kt Injection Flow Completed Successfully ===");
//                return kcv;
//            }
//            catch (Exception ex)
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.ERROR, $"Kt injection exception: {ex.Message}");
//                return null;
//            }
//            finally
//            {
//                _rsaKdh?.Dispose();
//                _rsaKrd?.Dispose();
//                _rsaKrdEncrypt?.Dispose();
//                _rsaKdh = null;
//                _rsaKrd = null;
//                _rsaKrdEncrypt = null;
//            }
//        }

//        // ─────────────────────────────────────────────────────────────
//        // Step 1: Parse Kt hex string
//        // ─────────────────────────────────────────────────────────────

//        private byte[] ParseKtHex(string ktHex)
//        {
//            if (string.IsNullOrEmpty(ktHex))
//                throw new ArgumentException("Kt hex string cannot be null or empty.");

//            string clean = ktHex.Replace(" ", "").Replace("-", "");
//            if (clean.Length != 32)
//                throw new ArgumentException($"Kt must be exactly 32 hex characters (16 bytes), got {clean.Length}.");

//            byte[] kt = new byte[16];
//            for (int i = 0; i < 16; i++)
//                kt[i] = Convert.ToByte(clean.Substring(i * 2, 2), 16);

//            _deviceManager.TraceWrite($"Kt parsed: {BitConverter.ToString(kt).Replace("-", "")}");
//            return kt;
//        }

//        // ─────────────────────────────────────────────────────────────
//        // Step 2: Generate host RSA-2048 key pair (SKDH / VKDH)
//        // ─────────────────────────────────────────────────────────────

//        private void GenerateKdhKeyPair()
//        {
//            _rsaKdh = new RSACryptoServiceProvider(2048);
//            _deviceManager.TraceWrite("KDH RSA-2048 key pair generated (SKDH/VKDH).");
//            _deviceManager.Log(Models.Logging.LogLevel.INFO, "Generated host RSA-2048 key pair.");
//        }

//        // ─────────────────────────────────────────────────────────────
//        // Step 3.1.1: BindStart (CGP = 'C' 'G' 0x50)
//        // Send VKDH modulus (256 bytes), receive VKRD (256) + EKRD (256)
//        // ─────────────────────────────────────────────────────────────

//        private async Task<bool> ExecuteBindStart()
//        {
//            RSAParameters vkdhParams = _rsaKdh.ExportParameters(false);
//            byte[] modulus = vkdhParams.Modulus; // 256 bytes for RSA-2048

//            // Build command: 'C' 'G' 0x50 + 256-byte modulus
//            byte[] command = new byte[3 + modulus.Length];
//            command[0] = (byte)'C';
//            command[1] = (byte)'G';
//            command[2] = 0x50; // CGP = BindStart
//            Buffer.BlockCopy(modulus, 0, command, 3, modulus.Length);

//            _deviceManager.Log(Models.Logging.LogLevel.INFO,
//                $"Sending CGP (BindStart, VKDH modulus {modulus.Length} bytes)...");

//            var result = await Task.Run(() => _deviceManager.ExecuteCommand(command, KtCommandTimeoutMs));

//            if (!result.Success)
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.ERROR, $"CGP failed: {result.ErrorMessage}");
//                return false;
//            }

//            // Response: 'P' 'G' 'P' st1 st0 + VKRD modulus (256) + EKRD modulus (256) = 517 bytes
//            if (result.ResponseData == null || result.ResponseData.Length < 517)
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.ERROR,
//                    $"CGP response too short: expected ≥517 bytes, got {result.ResponseData?.Length ?? 0}");
//                return false;
//            }

//            byte[] vkrdModulus = new byte[256];
//            byte[] ekrdModulus = new byte[256];
//            Buffer.BlockCopy(result.ResponseData, 5, vkrdModulus, 0, 256);
//            Buffer.BlockCopy(result.ResponseData, 261, ekrdModulus, 0, 256);

//            _rsaKrd = CreateRsaFromModulus(vkrdModulus);
//            _rsaKrdEncrypt = CreateRsaFromModulus(ekrdModulus);

//            _deviceManager.TraceWrite($"VKRD modulus received: {BitConverter.ToString(vkrdModulus, 0, 8).Replace("-", "")}...");
//            _deviceManager.TraceWrite($"EKRD modulus received: {BitConverter.ToString(ekrdModulus, 0, 8).Replace("-", "")}...");
//            _deviceManager.Log(Models.Logging.LogLevel.SUCC, "CGP (BindStart) completed — received VKRD and EKRD.");
//            return true;
//        }

//        // ─────────────────────────────────────────────────────────────
//        // Step 3.1.2: ExchangeAuthData (CGQ = 'C' 'G' 0x51)
//        // Send RKDH (16 bytes), receive RKRD (16) + Signature (256)
//        // ─────────────────────────────────────────────────────────────

//        private async Task<byte[]> ExecuteExchangeAuthData()
//        {
//            // Generate 16-byte random challenge RKDH
//            byte[] rkdh = new byte[16];
//            using (var rng = RandomNumberGenerator.Create())
//                rng.GetBytes(rkdh);

//            _deviceManager.TraceWrite($"RKDH generated: {BitConverter.ToString(rkdh).Replace("-", "")}");

//            // Build command: 'C' 'G' 0x51 + 16-byte RKDH
//            byte[] command = new byte[3 + 16];
//            command[0] = (byte)'C';
//            command[1] = (byte)'G';
//            command[2] = 0x51; // CGQ = ExchangeAuthData
//            Buffer.BlockCopy(rkdh, 0, command, 3, 16);

//            _deviceManager.Log(Models.Logging.LogLevel.INFO, "Sending CGQ (ExchangeAuthData, RKDH 16 bytes)...");

//            var result = await Task.Run(() => _deviceManager.ExecuteCommand(command, KtCommandTimeoutMs));

//            if (!result.Success)
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.ERROR, $"CGQ failed: {result.ErrorMessage}");
//                return null;
//            }

//            // Response: 'P' 'G' 'Q' st1 st0 + RKRD (16) + Signature (256) = 277 bytes
//            if (result.ResponseData == null || result.ResponseData.Length < 277)
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.ERROR,
//                    $"CGQ response too short: expected ≥277 bytes, got {result.ResponseData?.Length ?? 0}");
//                return null;
//            }

//            byte[] rkrd = new byte[16];
//            byte[] signature = new byte[256];
//            Buffer.BlockCopy(result.ResponseData, 5, rkrd, 0, 16);
//            Buffer.BlockCopy(result.ResponseData, 21, signature, 0, 256);

//            _deviceManager.TraceWrite($"RKRD received: {BitConverter.ToString(rkrd).Replace("-", "")}");

//            // Verify: device signed RKDH with SKRD; verify using VKRD (SHA256 + PKCS1)
//            bool signatureValid = VerifySignature(_rsaKrd, rkdh, signature);
//            if (!signatureValid)
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.WARN,
//                    "CGQ signature verification FAILED (continuing for testing purposes).");
//                _deviceManager.TraceWrite("WARNING: RKDH signature verification failed.");
//            }
//            else
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.SUCC,
//                    "CGQ signature verified — device signed RKDH correctly.");
//            }

//            return rkrd;
//        }

//        // ─────────────────────────────────────────────────────────────
//        // Step 3.1.3: BindExecute (CGR = 'C' 'G' 0x52)
//        // Send host signature over RKRD (256 bytes)
//        // ─────────────────────────────────────────────────────────────

//        private async Task<bool> ExecuteBindExecute(byte[] rkrd)
//        {
//            // Sign RKRD with SKDH (SHA256 + PKCS1)
//            byte[] signedRkrd = SignData(_rsaKdh, rkrd);

//            _deviceManager.TraceWrite($"RKRD signed with SKDH ({signedRkrd.Length} bytes).");

//            // Build command: 'C' 'G' 0x52 + 256-byte signature
//            byte[] command = new byte[3 + signedRkrd.Length];
//            command[0] = (byte)'C';
//            command[1] = (byte)'G';
//            command[2] = 0x52; // CGR = BindExecute
//            Buffer.BlockCopy(signedRkrd, 0, command, 3, signedRkrd.Length);

//            _deviceManager.Log(Models.Logging.LogLevel.INFO,
//                $"Sending CGR (BindExecute, signature {signedRkrd.Length} bytes)...");

//            var result = await Task.Run(() => _deviceManager.ExecuteCommand(command, KtCommandTimeoutMs));

//            if (!result.Success)
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.ERROR, $"CGR failed: {result.ErrorMessage}");
//                return false;
//            }

//            _deviceManager.Log(Models.Logging.LogLevel.SUCC, "CGR (BindExecute) completed — mutual authentication established.");
//            return true;
//        }

//        // ─────────────────────────────────────────────────────────────
//        // Step 3.1.4: KeyTransport (CGS = 'C' 'G' 0x53)
//        // Send RSA-OAEP encrypted Kt (256 bytes), receive KCV
//        // ─────────────────────────────────────────────────────────────

//        private async Task<byte[]> ExecuteKeyTransport(byte[] kt)
//        {
//            // Build 256-byte plaintext: 0x7F || Kt (16 bytes) || Random (239 bytes)
//            byte[] plaintext = new byte[256];
//            plaintext[0] = 0x7F;
//            Buffer.BlockCopy(kt, 0, plaintext, 1, 16);

//            byte[] randomPadding = new byte[239];
//            using (var rng = RandomNumberGenerator.Create())
//                rng.GetBytes(randomPadding);
//            Buffer.BlockCopy(randomPadding, 0, plaintext, 17, 239);

//            _deviceManager.TraceWrite("Key transport plaintext constructed (0x7F + Kt + Random = 256 bytes).");

//            // Encrypt with EKRD using RSA OAEP (PKCS#1 v2.1)
//            byte[] encrypted = EncryptWithRsa(_rsaKrdEncrypt, plaintext);

//            _deviceManager.TraceWrite($"Kt encrypted with EKRD ({encrypted.Length} bytes).");

//            // Build command: 'C' 'G' 0x53 + 256-byte encrypted payload
//            byte[] command = new byte[3 + encrypted.Length];
//            command[0] = (byte)'C';
//            command[1] = (byte)'G';
//            command[2] = 0x53; // CGS = KeyTransport
//            Buffer.BlockCopy(encrypted, 0, command, 3, encrypted.Length);

//            _deviceManager.Log(Models.Logging.LogLevel.INFO,
//                $"Sending CGS (KeyTransport, encrypted Kt {encrypted.Length} bytes)...");

//            var result = await Task.Run(() => _deviceManager.ExecuteCommand(command, KtCommandTimeoutMs));

//            if (!result.Success)
//            {
//                _deviceManager.Log(Models.Logging.LogLevel.ERROR, $"CGS failed: {result.ErrorMessage}");
//                return null;
//            }

//            // Response: 'P' 'G' 'S' st1 st0 + KCV (typically 3 bytes)
//            byte[] kcv = null;
//            if (result.ResponseData != null && result.ResponseData.Length > 5)
//            {
//                kcv = new byte[result.ResponseData.Length - 5];
//                Buffer.BlockCopy(result.ResponseData, 5, kcv, 0, kcv.Length);
//                _deviceManager.Log(Models.Logging.LogLevel.SUCC,
//                    $"CGS (KeyTransport) completed — KCV: {BitConverter.ToString(kcv).Replace("-", "")}");
//            }
//            else
//            {
//                // No KCV in response but command was positive — Kt accepted.
//                kcv = new byte[0];
//                _deviceManager.Log(Models.Logging.LogLevel.SUCC, "CGS (KeyTransport) completed — Kt injected (no KCV returned).");
//            }

//            return kcv;
//        }

//        // ─────────────────────────────────────────────────────────────
//        // Helper methods
//        // ─────────────────────────────────────────────────────────────

//        private static RSACryptoServiceProvider CreateRsaFromModulus(byte[] modulus)
//        {
//            var rsa = new RSACryptoServiceProvider(2048);
//            rsa.ImportParameters(new RSAParameters
//            {
//                Modulus = modulus,
//                Exponent = new byte[] { 0x01, 0x00, 0x01 } // 65537
//            });
//            return rsa;
//        }

//        private static bool VerifySignature(RSACryptoServiceProvider rsa, byte[] data, byte[] signature)
//        {
//            using (var sha256 = SHA256.Create())
//                return rsa.VerifyData(data, sha256, signature);
//        }

//        private static byte[] SignData(RSACryptoServiceProvider rsa, byte[] data)
//        {
//            using (var sha256 = SHA256.Create())
//                return rsa.SignData(data, sha256);
//        }

//        private static byte[] EncryptWithRsa(RSACryptoServiceProvider rsa, byte[] data)
//        {
//            return rsa.Encrypt(data, true); // true = OAEP padding (PKCS#1 v2.1)
//        }
//    }
//}



//2307
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Device;

namespace GPN600_001_Testtool.Models.Cryptography
{
    /// <summary>
    /// Kt (temporary key) injection via TR-34 certificate-based key exchange.
    /// ASL-NP-37625-03 §10.4 commands: Cc1/Cc2/Cc3/Cc4 (0x63 0x31/0x32/0x33/0x34).
    /// Uses ECC P-256 (ECDSA-SHA256), ECIES(aes128-cmac), PKCS#7 SignedData/EnvelopedData.
    /// </summary>
    public class KTKeyInjection
    {
        private readonly DeviceManager _deviceManager;
        private const uint Tr34TimeoutMs = 60000;

        // TR-31 Key Block Header (from Fig. 10-4-5 / Fig. 10-4-7)
        private const string Tr31Kbh = "D0112K1AB00N01000105K";

        // ══════════════════════════════════════════════════════════
        // PLACEHOLDER: Replace with actual Nidec-provided cert paths
        // ══════════════════════════════════════════════════════════
        private const string HostCertPath = "";       // e.g. "Certs\\TR34_KDH.pfx"
        private const string HostCertPassword = "";
        private const string CaCertPath = "";         // e.g. "Certs\\Nidec_Root_CA.cer"
        // ══════════════════════════════════════════════════════════

        private X509Certificate2 _hostCert;
        private X509Certificate2 _deviceCert;
        private X509Certificate2 _caCert;
        private byte[] _rtkrd;

        public KTKeyInjection(DeviceManager deviceManager)
        {
            _deviceManager = deviceManager
                ?? throw new ArgumentNullException(nameof(deviceManager));
        }

        /// <summary>
        /// Run the full Kt injection flow (TR-34, §10.4).
        /// Returns KCV on success, null on failure.
        /// </summary>
        public async Task<byte[]> ExecuteKtInjectionAsync(string ktHex)
        {
            try
            {
                _deviceManager.Log(Logging.LogLevel.INFO,
                    "=== Kt Injection (TR-34 §10.4) Started ===");

                byte[] kt = ParseKtHex(ktHex);
                LoadHostCertificate();

                if (!await ExecuteBindStart()) return null;
                if (!await ExecuteBindExecute()) return null;
                if (!await ExecuteKeyTransportStart()) return null;

                byte[] kcv = await ExecuteKeyTransportExecute(kt);
                if (kcv == null) return null;

                _deviceManager.Log(Logging.LogLevel.SUCC,
                    "=== Kt Injection (TR-34) Completed Successfully ===");
                return kcv;
            }
            catch (Exception ex)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    $"Kt injection exception: {ex.Message}");
                return null;
            }
            finally
            {
                _hostCert?.Dispose();
                _deviceCert?.Dispose();
                _caCert?.Dispose();
                _hostCert = null;
                _deviceCert = null;
                _caCert = null;
                _rtkrd = null;
            }
        }

        public async Task<bool> RunBindStartAsync()
        {
            LoadHostCertificate();
            return await ExecuteBindStart();
        }

        public async Task<bool> RunBindExecuteAsync()
        {
            return await ExecuteBindExecute();
        }

        public async Task<bool> RunKeyTransportStartAsync()
        {
            return await ExecuteKeyTransportStart();
        }

        public async Task<byte[]> RunKeyTransportExecuteAsync(string ktHex)
        {
            byte[] kt = ParseKtHex(ktHex);
            return await ExecuteKeyTransportExecute(kt);
        }

        #region ── Hex Parsing ──

        private byte[] ParseKtHex(string hex)
        {
            if (!Aes128Crypto.IsValidHexString(hex, 16))
                throw new ArgumentException(
                    "Kt must be 32 hex characters (16 bytes).");

            byte[] kt = Aes128Crypto.HexStringToBytes(hex);
            _deviceManager.TraceWrite(
                $"Kt parsed: {Aes128Crypto.BytesToHexString(kt, false)}");
            return kt;
        }

        #endregion

        #region ── Certificate Loading ──

        private void LoadHostCertificate()
        {
            if (!string.IsNullOrEmpty(HostCertPath) && File.Exists(HostCertPath))
            {
                _hostCert = new X509Certificate2(
                    HostCertPath, HostCertPassword,
                    X509KeyStorageFlags.Exportable);
                _deviceManager.Log(Logging.LogLevel.INFO,
                    $"Host cert loaded: {_hostCert.Subject}");
            }
            else
            {
                _deviceManager.Log(Logging.LogLevel.WARN,
                    "No host cert file — generating SELF-SIGNED ECC P-256 (testing only).");
                _hostCert = GenerateSelfSignedEccCert(
                    "CN=TR34 Sample KDH, O=TR34 Samples, C=US");
            }

            if (!string.IsNullOrEmpty(CaCertPath) && File.Exists(CaCertPath))
            {
                _caCert = new X509Certificate2(CaCertPath);
                _deviceManager.Log(Logging.LogLevel.INFO,
                    $"CA cert loaded: {_caCert.Subject}");
            }
        }

        #endregion

        #region ── Step 1: Bind Start — Cc1 ('C' 0x63 0x31) ──

        /// <summary>
        /// §10.4.3: Get CredKRD (device X509 certificate).
        /// Send: nothing. Receive: 'P' 0x63 0x31 st1 st0 + CredKRD (DER).
        /// </summary>
        private async Task<bool> ExecuteBindStart()
        {
            byte[] cmd = { (byte)'C', 0x63, 0x31 };

            _deviceManager.Log(Logging.LogLevel.INFO,
                "Cc1 (BindStart) — requesting device certificate...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, Tr34TimeoutMs));

            if (!result.Success)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    $"Cc1 failed: {result.ErrorMessage}");
                return false;
            }

            byte[] credKrd = ExtractPayload(result.ResponseData, 5);
            if (credKrd == null || credKrd.Length == 0)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    "Cc1 response has no certificate data.");
                return false;
            }

            try
            {
                _deviceCert = new X509Certificate2(credKrd);
                _deviceManager.Log(Logging.LogLevel.SUCC,
                    $"Cc1 OK — CredKRD: {_deviceCert.Subject}, "
                    + $"Serial: {_deviceCert.SerialNumber}");
            }
            catch (Exception ex)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    $"Failed to parse CredKRD: {ex.Message}");
                return false;
            }

            if (_caCert != null)
            {
                bool valid = VerifyCertChain(_deviceCert, _caCert);
                _deviceManager.Log(
                    valid ? Logging.LogLevel.SUCC : Logging.LogLevel.WARN,
                    valid ? "CredKRD chain verified."
                          : "CredKRD chain verification failed (continuing).");
            }

            return true;
        }

        #endregion

        #region ── Step 2: Bind Execute — Cc2 ('C' 0x63 0x32 + CredKDH) ──

        /// <summary>
        /// §10.4.4: Send CredKDH (host X509 certificate) to device.
        /// Device verifies using VCA_KDH and extracts VKDH (host public key).
        /// </summary>
        private async Task<bool> ExecuteBindExecute()
        {
            byte[] credKdh = _hostCert.GetRawCertData();

            byte[] cmd = new byte[3 + credKdh.Length];
            cmd[0] = (byte)'C';
            cmd[1] = 0x63;
            cmd[2] = 0x32;
            Buffer.BlockCopy(credKdh, 0, cmd, 3, credKdh.Length);

            _deviceManager.Log(Logging.LogLevel.INFO,
                $"Cc2 (BindExecute) — sending host cert ({credKdh.Length} bytes)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, Tr34TimeoutMs));

            if (!result.Success)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    $"Cc2 failed: {result.ErrorMessage}");
                return false;
            }

            _deviceManager.Log(Logging.LogLevel.SUCC,
                "Cc2 OK — bind established.");
            return true;
        }

        #endregion

        #region ── Step 3: Key Transport Start — Cc3 ('C' 0x63 0x33) ──

        /// <summary>
        /// §10.4.5: Get RTKRD (16-byte random nonce from device, ASN.1 wrapped).
        /// </summary>
        private async Task<bool> ExecuteKeyTransportStart()
        {
            byte[] cmd = { (byte)'C', 0x63, 0x33 };

            _deviceManager.Log(Logging.LogLevel.INFO,
                "Cc3 (KeyTransportStart) — requesting RTKRD nonce...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, Tr34TimeoutMs));

            if (!result.Success)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    $"Cc3 failed: {result.ErrorMessage}");
                return false;
            }

            byte[] rtkrdAsn1 = ExtractPayload(result.ResponseData, 5);
            if (rtkrdAsn1 == null || rtkrdAsn1.Length == 0)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    "Cc3 response has no RTKRD data.");
                return false;
            }

            _rtkrd = ExtractNonceFromRtkrd(rtkrdAsn1);
            if (_rtkrd == null || _rtkrd.Length != 16)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    "Failed to extract 16-byte nonce from RTKRD.");
                return false;
            }

            _deviceManager.Log(Logging.LogLevel.SUCC,
                $"Cc3 OK — RTKRD: {Aes128Crypto.BytesToHexString(_rtkrd, false)}");
            return true;
        }

        #endregion

        #region ── Step 4: Key Transport Execute — Cc4 ('C' 0x63 0x34 + KTKDH) ──

        /// <summary>
        /// §10.4.6: Send KTKDH = PKCS#7 SignedData { EnvelopedData { encrypted Kt } }.
        /// Receive: KCV of injected key.
        /// </summary>
        private async Task<byte[]> ExecuteKeyTransportExecute(byte[] kt)
        {
            byte[] ktkdh = BuildKtkdh(kt);
            if (ktkdh == null)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR, "Failed to build KTKDH.");
                return null;
            }

            byte[] cmd = new byte[3 + ktkdh.Length];
            cmd[0] = (byte)'C';
            cmd[1] = 0x63;
            cmd[2] = 0x34;
            Buffer.BlockCopy(ktkdh, 0, cmd, 3, ktkdh.Length);

            _deviceManager.Log(Logging.LogLevel.INFO,
                $"Cc4 (KeyTransportExecute) — KTKDH ({ktkdh.Length} bytes)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, Tr34TimeoutMs));

            if (!result.Success)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    $"Cc4 failed: {result.ErrorMessage}");
                return null;
            }

            byte[] kcv = ExtractPayload(result.ResponseData, 5);
            if (kcv != null && kcv.Length > 0)
            {
                _deviceManager.Log(Logging.LogLevel.SUCC,
                    $"Cc4 OK — KCV: {Aes128Crypto.BytesToHexString(kcv, false)}");
            }
            else
            {
                kcv = new byte[0];
                _deviceManager.Log(Logging.LogLevel.SUCC,
                    "Cc4 OK — Kt injected.");
            }

            return kcv;
        }

        #endregion

        #region ── KTKDH Construction (PKCS#7 SignedData per Fig. 10-4-5) ──

        private byte[] BuildKtkdh(byte[] kt)
        {
            try
            {
                byte[] plaintext = BuildMasterKeyPlaintext(kt);
                byte[] envelopedData = BuildEnvelopedData(plaintext);
                byte[] signedData = BuildSignedData(envelopedData);
                return signedData;
            }
            catch (Exception ex)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    $"BuildKtkdh failed: {ex.Message}");
                return null;
            }
        }

        #endregion

        #region ── Fig. 10-4-7: Master Key Plaintext Format ──

        /// <summary>
        /// Builds the plaintext that gets encrypted inside EnvelopedData.
        /// Structure per Fig. 10-4-7:
        ///   SEQUENCE {
        ///     INTEGER 1                           (version)
        ///     SEQUENCE { issuerDN, serial }        (host cert identity)
        ///     OCTET STRING { kt 16 bytes }         (the actual key)
        ///     SEQUENCE { OID pkcs7-data }          (content type)
        ///     SET { OCTET STRING { TR31 KBH } }    (key block header)
        ///   }
        /// </summary>
        private byte[] BuildMasterKeyPlaintext(byte[] kt)
        {
            byte[] version = Asn1Integer(1);
            byte[] signerId = BuildSignerIdentifier();
            byte[] ktOctet = Asn1OctetString(kt);
            byte[] contentType = Asn1Sequence(
                Asn1Oid("1.2.840.113549.1.7.1"));
            byte[] kbhSet = Asn1Set(
                Asn1OctetString(Encoding.ASCII.GetBytes(Tr31Kbh)));

            byte[] inner = Concat(version, signerId, ktOctet, contentType, kbhSet);
            byte[] result = Asn1Sequence(inner);

            _deviceManager.TraceWrite(
                $"Master key plaintext: {result.Length} bytes");
            return result;
        }

        #endregion

        #region ── Fig. 10-4-6: EnvelopedData (ECIES encryption) ──

        /// <summary>
        /// Encrypts the plaintext using ECIES (aes128-cmac):
        /// 1. Generate ephemeral ECC P-256 key pair
        /// 2. ECDH with device public key → shared secret
        /// 3. Derive AES-128 key (first 16 bytes of SHA-256 hash)
        /// 4. Compute AES-CMAC tag for integrity
        /// 5. Encrypt with AES-128-CBC, IV = all zeros
        /// </summary>
        private byte[] BuildEnvelopedData(byte[] plaintext)
        {
            // Get device ECC public key from CredKRD
            ECDsa deviceEcdsa = _deviceCert.GetECDsaPublicKey();
            if (deviceEcdsa == null)
                throw new InvalidOperationException(
                    "Device certificate has no ECC public key.");

            ECParameters deviceParams = deviceEcdsa.ExportParameters(false);

            // Generate ephemeral key pair
            using (ECDiffieHellman ephemeralKey =
                ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256))
            {
                ECParameters ephPub = ephemeralKey.ExportParameters(false);

                // Import device pub key as ECDH for key agreement
                using (ECDiffieHellman deviceDhPub = ECDiffieHellman.Create())
                {
                    deviceDhPub.ImportParameters(new ECParameters
                    {
                        Curve = ECCurve.NamedCurves.nistP256,
                        Q = deviceParams.Q
                    });

                    // Derive shared secret → AES-128 key
                    byte[] sharedSecret = ephemeralKey.DeriveKeyFromHash(
                        deviceDhPub.PublicKey, HashAlgorithmName.SHA256);

                    byte[] aesKey = new byte[16];
                    Buffer.BlockCopy(sharedSecret, 0, aesKey, 0, 16);

                    // Encrypt with AES-128-CBC, IV = all zeros (per Fig. 10-4-6)
                    byte[] iv = new byte[16];
                    byte[] encrypted = EncryptAesCbc(aesKey, iv, plaintext);

                    // CMAC tag for ECIES integrity
                    byte[] macTag = ComputeAesCmac(aesKey, encrypted);

                    // Build ASN.1 structure
                    byte[] asn1 = BuildEnvelopedDataAsn1(
                        ephPub, encrypted, iv, macTag);

                    Aes128Crypto.SecureClear(sharedSecret);
                    Aes128Crypto.SecureClear(aesKey);

                    return asn1;
                }
            }
        }

        private byte[] BuildEnvelopedDataAsn1(
            ECParameters ephPub, byte[] encrypted, byte[] iv, byte[] macTag)
        {
            // Ephemeral point: 04 || X(32) || Y(32) = 65 bytes
            byte[] point = new byte[65];
            point[0] = 0x04;
            Buffer.BlockCopy(ephPub.Q.X, 0, point, 1, 32);
            Buffer.BlockCopy(ephPub.Q.Y, 0, point, 33, 32);

            // ECIES parameter: point + macTag
            byte[] eciesParam = Concat(point, macTag);

            // RecipientInfo: version 0, device cert ID, ECIES alg + params, empty enc key
            byte[] recipientInfo = Asn1Sequence(Concat(
                Asn1Integer(0),
                BuildRecipientIdentifier(),
                Asn1Sequence(Concat(
                    Asn1Oid("1.3.132.1.24.0"),
                    Asn1OctetString(eciesParam))),
                Asn1OctetString(new byte[0])));

            // EncryptedContentInfo: pkcs7-data, AES-128-CBC + IV, encrypted content
            byte[] encContentInfo = Asn1Sequence(Concat(
                Asn1Oid("1.2.840.113549.1.7.1"),
                Asn1Sequence(Concat(
                    Asn1Oid("2.16.840.1.101.3.4.1.2"),
                    Asn1OctetString(iv))),
                Asn1ContextImplicit(0, encrypted)));

            // EnvelopedData SEQUENCE
            return Asn1Sequence(Concat(
                Asn1Integer(0),
                Asn1Set(recipientInfo),
                encContentInfo));
        }

        #endregion

        #region ── Fig. 10-4-5: SignedData (PKCS#7 wrapper) ──

        /// <summary>
        /// Builds PKCS#7 SignedData wrapping the EnvelopedData.
        /// Authenticated attributes: contentType, RTKRD, TR31 KBH, messageDigest.
        /// Signature: ECDSA-SHA256.
        /// </summary>
        private byte[] BuildSignedData(byte[] envelopedData)
        {
            byte[] messageDigest;
            using (SHA256 sha = SHA256.Create())
                messageDigest = sha.ComputeHash(envelopedData);

            // Build authenticated attributes SET
            byte[] authAttrs = BuildAuthenticatedAttributes(messageDigest);

            // Sign with host ECDSA private key
            ECDsa hostKey = _hostCert.GetECDsaPrivateKey();
            if (hostKey == null)
                throw new InvalidOperationException(
                    "Host certificate has no ECDSA private key.");

            byte[] signature = hostKey.SignData(
                authAttrs, HashAlgorithmName.SHA256);

            // SignerInfo
            byte[] signerInfo = Asn1Sequence(Concat(
                Asn1Integer(1),
                BuildSignerIdentifier(),
                Asn1Sequence(Asn1Oid("2.16.840.1.101.3.4.2.1")),
                RetagAsImplicit(authAttrs, 0),
                Asn1Sequence(Asn1Oid("1.2.840.10045.4.3.2")),
                Asn1OctetString(signature)));

            // EncapContentInfo: pkcs7-envelopedData + [0] EXPLICIT enveloped data
            byte[] encapContentInfo = Asn1Sequence(Concat(
                Asn1Oid("1.2.840.113549.1.7.3"),
                Asn1ContextExplicit(0, Asn1OctetString(envelopedData))));

            // DigestAlgorithms
            byte[] digestAlgSet = Asn1Set(
                Asn1Sequence(Asn1Oid("2.16.840.1.101.3.4.2.1")));

            // SignedData SEQUENCE
            byte[] signedDataSeq = Asn1Sequence(Concat(
                Asn1Integer(1),
                digestAlgSet,
                encapContentInfo,
                Asn1Set(signerInfo)));

            // Outer ContentInfo: pkcs7-signedData + [0] EXPLICIT
            byte[] result = Asn1Sequence(Concat(
                Asn1Oid("1.2.840.113549.1.7.2"),
                Asn1ContextExplicit(0, signedDataSeq)));

            _deviceManager.TraceWrite(
                $"KTKDH (SignedData): {result.Length} bytes");
            return result;
        }

        private byte[] BuildAuthenticatedAttributes(byte[] messageDigest)
        {
            // 1. contentType = pkcs7-envelopedData
            byte[] attr1 = Asn1Sequence(Concat(
                Asn1Oid("1.2.840.113549.1.9.3"),
                Asn1Set(Asn1Oid("1.2.840.113549.1.7.3"))));

            // 2. RTKRD nonce (OID 1.2.840.113549.1.9.25.3)
            byte[] attr2 = Asn1Sequence(Concat(
                Asn1Oid("1.2.840.113549.1.9.25.3"),
                Asn1Set(Asn1OctetString(_rtkrd))));

            // 3. TR-31 Key Block Header (OID pkcs7-data)
            byte[] attr3 = Asn1Sequence(Concat(
                Asn1Oid("1.2.840.113549.1.7.1"),
                Asn1Set(Asn1OctetString(
                    Encoding.ASCII.GetBytes(Tr31Kbh)))));

            // 4. messageDigest
            byte[] attr4 = Asn1Sequence(Concat(
                Asn1Oid("1.2.840.113549.1.9.4"),
                Asn1Set(Asn1OctetString(messageDigest))));

            return Asn1Set(Concat(attr1, attr2, attr3, attr4));
        }

        #endregion

        #region ── Crypto Helpers ──

        private static byte[] EncryptAesCbc(byte[] key, byte[] iv, byte[] plaintext)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                using (var enc = aes.CreateEncryptor())
                    return enc.TransformFinalBlock(plaintext, 0, plaintext.Length);
            }
        }

        /// <summary>AES-CMAC per RFC 4493 — used for ECIES integrity tag.</summary>
        private static byte[] ComputeAesCmac(byte[] key, byte[] data)
        {
            byte[] zero = new byte[16];
            byte[] l = AesEcbBlock(key, zero);
            byte[] k1 = DeriveSubkey(l);
            byte[] k2 = DeriveSubkey(k1);

            int n = (data.Length + 15) / 16;
            if (n == 0) n = 1;
            bool lastComplete = (data.Length > 0) && (data.Length % 16 == 0);

            byte[] lastBlock = new byte[16];
            if (lastComplete)
            {
                Buffer.BlockCopy(data, (n - 1) * 16, lastBlock, 0, 16);
                for (int i = 0; i < 16; i++) lastBlock[i] ^= k1[i];
            }
            else
            {
                int rem = data.Length - (n - 1) * 16;
                Buffer.BlockCopy(data, (n - 1) * 16, lastBlock, 0, rem);
                lastBlock[rem] = 0x80;
                for (int i = 0; i < 16; i++) lastBlock[i] ^= k2[i];
            }

            byte[] x = new byte[16];
            for (int i = 0; i < n - 1; i++)
            {
                byte[] block = new byte[16];
                Buffer.BlockCopy(data, i * 16, block, 0, 16);
                for (int j = 0; j < 16; j++) x[j] ^= block[j];
                x = AesEcbBlock(key, x);
            }
            for (int j = 0; j < 16; j++) x[j] ^= lastBlock[j];
            return AesEcbBlock(key, x);
        }

        private static byte[] DeriveSubkey(byte[] input)
        {
            byte[] output = new byte[16];
            bool carry = (input[0] & 0x80) != 0;
            for (int i = 0; i < 15; i++)
                output[i] = (byte)((input[i] << 1) | (input[i + 1] >> 7));
            output[15] = (byte)(input[15] << 1);
            if (carry) output[15] ^= 0x87;
            return output;
        }

        private static byte[] AesEcbBlock(byte[] key, byte[] block)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                using (var enc = aes.CreateEncryptor())
                    return enc.TransformFinalBlock(block, 0, 16);
            }
        }

        #endregion

        #region ── ASN.1 DER Encoding Helpers ──

        private byte[] BuildSignerIdentifier()
        {
            byte[] issuer = _hostCert.IssuerName.RawData;
            byte[] serial = Asn1IntegerFromBigEndian(
                _hostCert.GetSerialNumber().Reverse().ToArray());
            return Asn1Sequence(Concat(issuer, serial));
        }

        private byte[] BuildRecipientIdentifier()
        {
            byte[] issuer = _deviceCert.IssuerName.RawData;
            byte[] serial = Asn1IntegerFromBigEndian(
                _deviceCert.GetSerialNumber().Reverse().ToArray());
            return Asn1Sequence(Concat(issuer, serial));
        }

        private static byte[] Asn1Sequence(byte[] content)
        {
            return Asn1Tag(0x30, content);
        }

        private static byte[] Asn1Set(byte[] content)
        {
            return Asn1Tag(0x31, content);
        }

        private static byte[] Asn1OctetString(byte[] content)
        {
            return Asn1Tag(0x04, content);
        }

        private static byte[] Asn1Integer(int value)
        {
            if (value >= 0 && value < 128)
                return new byte[] { 0x02, 0x01, (byte)value };

            byte[] val = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian) Array.Reverse(val);
            int start = 0;
            while (start < val.Length - 1 && val[start] == 0) start++;
            byte[] trimmed = new byte[val.Length - start];
            Buffer.BlockCopy(val, start, trimmed, 0, trimmed.Length);
            return Asn1Tag(0x02, trimmed);
        }

        private static byte[] Asn1IntegerFromBigEndian(byte[] bigEndianBytes)
        {
            if (bigEndianBytes.Length > 0 && (bigEndianBytes[0] & 0x80) != 0)
            {
                byte[] padded = new byte[bigEndianBytes.Length + 1];
                Buffer.BlockCopy(bigEndianBytes, 0, padded, 1, bigEndianBytes.Length);
                return Asn1Tag(0x02, padded);
            }
            return Asn1Tag(0x02, bigEndianBytes);
        }

        private static byte[] Asn1Oid(string oid)
        {
            string[] parts = oid.Split('.');
            using (MemoryStream ms = new MemoryStream())
            {
                int first = int.Parse(parts[0]);
                int second = int.Parse(parts[1]);
                ms.WriteByte((byte)(40 * first + second));

                for (int i = 2; i < parts.Length; i++)
                    WriteOidComponent(ms, long.Parse(parts[i]));

                return Asn1Tag(0x06, ms.ToArray());
            }
        }

        private static void WriteOidComponent(MemoryStream ms, long value)
        {
            if (value < 128)
            {
                ms.WriteByte((byte)value);
                return;
            }
            byte[] buf = new byte[10];
            int pos = 9;
            buf[pos] = (byte)(value & 0x7F);
            value >>= 7;
            while (value > 0)
            {
                pos--;
                buf[pos] = (byte)((value & 0x7F) | 0x80);
                value >>= 7;
            }
            ms.Write(buf, pos, 10 - pos);
        }

        private static byte[] Asn1ContextImplicit(int tag, byte[] content)
        {
            return Asn1Tag((byte)(0x80 | tag), content);
        }

        private static byte[] Asn1ContextExplicit(int tag, byte[] content)
        {
            return Asn1Tag((byte)(0xA0 | tag), content);
        }

        private static byte[] RetagAsImplicit(byte[] setEncoded, int tag)
        {
            byte[] result = (byte[])setEncoded.Clone();
            result[0] = (byte)(0xA0 | tag);
            return result;
        }

        private static byte[] Asn1Tag(byte tag, byte[] content)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                ms.WriteByte(tag);
                WriteLength(ms, content.Length);
                ms.Write(content, 0, content.Length);
                return ms.ToArray();
            }
        }

        private static void WriteLength(MemoryStream ms, int length)
        {
            if (length < 128)
            {
                ms.WriteByte((byte)length);
            }
            else if (length < 256)
            {
                ms.WriteByte(0x81);
                ms.WriteByte((byte)length);
            }
            else if (length < 65536)
            {
                ms.WriteByte(0x82);
                ms.WriteByte((byte)(length >> 8));
                ms.WriteByte((byte)(length & 0xFF));
            }
            else
            {
                ms.WriteByte(0x83);
                ms.WriteByte((byte)(length >> 16));
                ms.WriteByte((byte)((length >> 8) & 0xFF));
                ms.WriteByte((byte)(length & 0xFF));
            }
        }

        #endregion

        #region ── Utility Helpers ──

        private static byte[] Concat(params byte[][] arrays)
        {
            int total = 0;
            for (int i = 0; i < arrays.Length; i++) total += arrays[i].Length;
            byte[] result = new byte[total];
            int offset = 0;
            for (int i = 0; i < arrays.Length; i++)
            {
                Buffer.BlockCopy(arrays[i], 0, result, offset, arrays[i].Length);
                offset += arrays[i].Length;
            }
            return result;
        }

        private static byte[] ExtractPayload(byte[] response, int offset)
        {
            if (response == null || response.Length <= offset)
                return null;
            byte[] payload = new byte[response.Length - offset];
            Buffer.BlockCopy(response, offset, payload, 0, payload.Length);
            return payload;
        }

        private byte[] ExtractNonceFromRtkrd(byte[] rtkrdAsn1)
        {
            try
            {
                // Find OCTET STRING tag (0x04) with length 16 (0x10)
                for (int i = 0; i < rtkrdAsn1.Length - 17; i++)
                {
                    if (rtkrdAsn1[i] == 0x04 && rtkrdAsn1[i + 1] == 0x10)
                    {
                        byte[] nonce = new byte[16];
                        Buffer.BlockCopy(rtkrdAsn1, i + 2, nonce, 0, 16);
                        return nonce;
                    }
                }

                _deviceManager.Log(Logging.LogLevel.WARN,
                    "OCTET STRING(16) not found in RTKRD — using last 16 bytes.");
                if (rtkrdAsn1.Length >= 16)
                {
                    byte[] nonce = new byte[16];
                    Buffer.BlockCopy(rtkrdAsn1,
                        rtkrdAsn1.Length - 16, nonce, 0, 16);
                    return nonce;
                }
                return null;
            }
            catch (Exception ex)
            {
                _deviceManager.Log(Logging.LogLevel.ERROR,
                    $"ExtractNonceFromRtkrd failed: {ex.Message}");
                return null;
            }
        }

        private static bool VerifyCertChain(
            X509Certificate2 cert, X509Certificate2 caCert)
        {
            try
            {
                X509Chain chain = new X509Chain();
                chain.ChainPolicy.ExtraStore.Add(caCert);
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.VerificationFlags =
                    X509VerificationFlags.AllowUnknownCertificateAuthority;
                return chain.Build(cert);
            }
            catch { return false; }
        }

        #endregion

        #region ── Placeholder: Self-signed ECC P-256 cert (testing only) ──

        /// <summary>
        /// Generates a self-signed ECC P-256 certificate for testing.
        /// TODO: Remove when actual Nidec certificate is available.
        /// </summary>
        private static X509Certificate2 GenerateSelfSignedEccCert(string subjectName)
        {
            using (ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256))
            {
                CertificateRequest request = new CertificateRequest(
                    subjectName, ecdsa, HashAlgorithmName.SHA256);

                request.CertificateExtensions.Add(
                    new X509BasicConstraintsExtension(true, false, 0, true));
                request.CertificateExtensions.Add(
                    new X509SubjectKeyIdentifierExtension(request.PublicKey, false));

                X509Certificate2 cert = request.CreateSelfSigned(
                    DateTimeOffset.UtcNow.AddDays(-1),
                    DateTimeOffset.UtcNow.AddYears(100));

                byte[] pfx = cert.Export(X509ContentType.Pfx, "temp");
                return new X509Certificate2(pfx, "temp",
                    X509KeyStorageFlags.Exportable);
            }
        }

        #endregion
    }
}