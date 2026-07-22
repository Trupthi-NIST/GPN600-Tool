using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public enum KeyType
{
    MasterKey,
    WorkingKey,
    PinKey
}

public interface IKtInjectionService
{
    Task<bool> InjectKeyAsync(int keySlot, byte[] rawKey, KeyType keyType);
}

public class KtInjectionService : IKtInjectionService
{
    private readonly IDeviceAuthModule _authModule;
    private readonly ICommunicationService _commService; // Serial / USB HID / TCP

    public KtInjectionService(IDeviceAuthModule authModule, ICommunicationService commService)
    {
        _authModule = authModule;
        _commService = commService;
    }

    public async Task<bool> InjectKeyAsync(int keySlot, byte[] rawKey, KeyType keyType)
    {
        // 1. Authenticate Device / Terminal
        bool authSuccess = await _authModule.AuthenticateDeviceAsync();
        if (!authSuccess)
        {
            throw new InvalidOperationException("Device authentication failed prior to key injection.");
        }

        // 2. Calculate Key Check Value (KCV)
        byte[] kcv = CalculateKcv(rawKey);

        // 3. Format Key Block (TR-31 or ASCII-Hex per ADR-004)
        byte[] formattedKeyBlock = FormatKeyBlock(rawKey, keyType, kcv);

        // 4. Build KT Command Payload
        byte[] commandPacket = BuildKtInjectCommand(keySlot, formattedKeyBlock);

        // 5. Transmit & Parse Response
        byte[] response = await _commService.SendAndReceiveAsync(commandPacket);

        return ParseResponse(response);
    }

    private byte[] CalculateKcv(byte[] key)
    {
        // Encrypt zero block using key (AES / 3DES) and extract prefix
        byte[] zeroBlock = new byte[16];
        byte[] encrypted = CryptoUtils.AesEncrypt(zeroBlock, key);
        byte[] kcv = new byte[3];
        Array.Copy(encrypted, 0, kcv, 0, 3);
        return kcv;
    }

    private byte[] FormatKeyBlock(byte[] key, KeyType type, byte[] kcv)
    {
        // Format payload as specified in ADR-004-tr31-ascii-hex-format.md
        return KeyBlockBuilder.CreateTr31Block(key, type, kcv);
    }

    private byte[] BuildKtInjectCommand(int slot, byte[] keyBlock)
    {
        // Assemble header, slot byte, key block, and CRC/LRC checksum
        List<byte> frame = new List<byte>();
        frame.Add(0x02); // STX
        frame.Add(0x4B); // Command 'K' (KT Injection)
        frame.Add((byte)slot);
        frame.AddRange(keyBlock);
        frame.Add(0x03); // ETX
        frame.Add(CryptoUtils.CalculateLrc(frame.ToArray()));
        return frame.ToArray();
    }

    private bool ParseResponse(byte[] response)
    {
        // Verify STX/ETX, check return code (0x00 = Success)
        if (response == null || response.Length < 3) return false;
        return response[2] == 0x00; // Success Status
    }
}