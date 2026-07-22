using System;

namespace GPN600_001_Testtool.Models.Data
{
    /// <summary>
    /// CAPK (CA Public Key) configuration for EMV Level 2 — used for offline PIN
    /// verification and ICC authentication.
    /// </summary>
    public class CapkConfig
    {
        public byte[] Rid { get; set; }
        public byte Index { get; set; }
        public byte[] Modulus { get; set; }
        public byte[] Exponent { get; set; }
        public byte[] Hash { get; set; }

        public int ModulusLength => Modulus?.Length ?? 0;
        public int ExponentLength => Exponent?.Length ?? 0;

        /// <summary>
        /// Default test CAPK (Mastercard RID, index 0x99) — values from sister project
        /// OfflineTest_cardinfo.txt. Used as a hardcoded default for the test tool.
        /// </summary>
        public static CapkConfig GetDefaultConfig() => new CapkConfig
        {
            Rid = new byte[] { 0xA0, 0x00, 0x00, 0x00, 0x03 },
            Index = 0x99,
            Modulus = HexToBytes(
                "AB79FCC9520896967E776E64444E5DCDD6E13611874F39857225204252959EEA" +
                "4BD0C2781DE7F31CD3D041F565F747306EED62954B17EDABA3A6C5B85A1DE1BE" +
                "B9A34141AF38FCF8279C9DEA0D5A6710D08DB4124F04194587E20359BAB47B75" +
                "75AD94262D4B25F264AF33DEDCF28E09615E937DE32EDC03C54445FE7E382777"),
            Exponent = new byte[] { 0x03 },
            Hash = HexToBytes("4ABFFD6B1C51212D05552E431C5B17007D2F5E6D")
        };

        private static byte[] HexToBytes(string hex)
        {
            hex = hex.Replace(" ", "").Replace("-", "");
            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }
    }
}
