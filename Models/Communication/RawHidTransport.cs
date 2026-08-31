using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace GPN600_001_Testtool.Models.Communication
{
    /// <summary>
    /// Isolated raw-HID transport used only by the fuzzing module. Normal command traffic
    /// continues to use NidecLibWrapper.
    /// </summary>
    public sealed class RawHidTransport : IDisposable
    {
        public const ushort VendorId = 0x077A;
        public const ushort ProductId = 0x1105;
        public const int ReportLength = 64;
        public const int ReportDataLength = 63;

        private readonly SafeFileHandle _handle;
        private readonly FileStream _stream;

        private RawHidTransport(SafeFileHandle handle)
        {
            _handle = handle;
            _stream = new FileStream(handle, FileAccess.ReadWrite, ReportLength, true);
        }

        public static RawHidTransport Open(ushort vendorId = VendorId, ushort productId = ProductId)
        {
            foreach (string path in EnumerateDevicePaths())
            {
                SafeFileHandle handle = CreateFile(
                    path,
                    GenericRead | GenericWrite,
                    FileShareRead | FileShareWrite,
                    IntPtr.Zero,
                    OpenExisting,
                    FileFlagOverlapped,
                    IntPtr.Zero);

                if (handle.IsInvalid)
                {
                    handle.Dispose();
                    continue;
                }

                var attributes = new HidAttributes { Size = Marshal.SizeOf(typeof(HidAttributes)) };
                if (HidD_GetAttributes(handle, ref attributes)
                    && attributes.VendorId == vendorId
                    && attributes.ProductId == productId)
                    return new RawHidTransport(handle);

                handle.Dispose();
            }

            throw new InvalidOperationException(
                $"Raw HID device VID_{vendorId:X4}&PID_{productId:X4} could not be opened. "
                + "Disconnect it from the normal NidecLib connection before running frame-level fuzzing.");
        }

        public async Task<byte[]> ExchangeReportAsync(byte[] report, int timeoutMs)
        {
            if (report == null || report.Length != ReportLength)
                throw new ArgumentException("A HID report must be exactly 64 bytes.", nameof(report));
            if (timeoutMs <= 0)
                throw new ArgumentOutOfRangeException(nameof(timeoutMs));

            await _stream.WriteAsync(report, 0, report.Length).ConfigureAwait(false);
            await _stream.FlushAsync().ConfigureAwait(false);

            byte[] response = new byte[ReportLength];
            int count;
            using (var timeout = new CancellationTokenSource(timeoutMs))
            {
                try
                {
                    count = await _stream.ReadAsync(
                        response, 0, response.Length, timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return null;
                }
            }
            if (count <= 0) return null;
            if (count == response.Length) return response;

            byte[] trimmed = new byte[count];
            Buffer.BlockCopy(response, 0, trimmed, 0, count);
            return trimmed;
        }

        public static byte[] BuildSingleReport(byte reportId, ushort declaredLength, byte[] body)
        {
            if (body == null) body = new byte[0];
            if (body.Length > ReportDataLength - 2)
                throw new ArgumentException("Single-report body cannot exceed 61 bytes.", nameof(body));

            byte[] report = new byte[ReportLength];
            report[0] = reportId;
            report[1] = (byte)(declaredLength >> 8);
            report[2] = (byte)(declaredLength & 0xFF);
            Buffer.BlockCopy(body, 0, report, 3, body.Length);
            return report;
        }

        public static byte[] ExtractLogicalBody(byte[] report)
        {
            if (report == null || report.Length < 3) return null;
            int declaredLength = (report[1] << 8) | report[2];
            int available = report.Length - 3;
            int length = Math.Min(declaredLength, available);
            byte[] body = new byte[length];
            if (length > 0) Buffer.BlockCopy(report, 3, body, 0, length);
            return body;
        }

        public void Dispose()
        {
            _stream?.Dispose();
            _handle?.Dispose();
        }

        private static IEnumerable<string> EnumerateDevicePaths()
        {
            HidD_GetHidGuid(out Guid hidGuid);
            IntPtr deviceInfoSet = SetupDiGetClassDevs(
                ref hidGuid, IntPtr.Zero, IntPtr.Zero, DigcfPresent | DigcfDeviceInterface);
            if (deviceInfoSet == InvalidHandleValue)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to enumerate HID devices.");

            try
            {
                uint index = 0;
                while (true)
                {
                    var interfaceData = new SpDeviceInterfaceData
                    {
                        Size = Marshal.SizeOf(typeof(SpDeviceInterfaceData))
                    };
                    if (!SetupDiEnumDeviceInterfaces(
                        deviceInfoSet, IntPtr.Zero, ref hidGuid, index, ref interfaceData))
                    {
                        int error = Marshal.GetLastWin32Error();
                        if (error == ErrorNoMoreItems) yield break;
                        throw new Win32Exception(error, "Unable to enumerate a HID interface.");
                    }

                    SetupDiGetDeviceInterfaceDetail(
                        deviceInfoSet, ref interfaceData, IntPtr.Zero, 0, out uint requiredSize, IntPtr.Zero);
                    IntPtr detailBuffer = Marshal.AllocHGlobal((int)requiredSize);
                    try
                    {
                        Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 6);
                        if (!SetupDiGetDeviceInterfaceDetail(
                            deviceInfoSet, ref interfaceData, detailBuffer, requiredSize,
                            out requiredSize, IntPtr.Zero))
                            throw new Win32Exception(Marshal.GetLastWin32Error(),
                                "Unable to read a HID device path.");

                        string path = Marshal.PtrToStringUni(IntPtr.Add(detailBuffer, 4));
                        if (!string.IsNullOrEmpty(path)) yield return path;
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(detailBuffer);
                    }

                    index++;
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }

        private const uint GenericRead = 0x80000000;
        private const uint GenericWrite = 0x40000000;
        private const uint FileShareRead = 0x00000001;
        private const uint FileShareWrite = 0x00000002;
        private const uint OpenExisting = 3;
        private const uint FileFlagOverlapped = 0x40000000;
        private const uint DigcfPresent = 0x00000002;
        private const uint DigcfDeviceInterface = 0x00000010;
        private const int ErrorNoMoreItems = 259;
        private static readonly IntPtr InvalidHandleValue = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        private struct HidAttributes
        {
            public int Size;
            public ushort VendorId;
            public ushort ProductId;
            public ushort VersionNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SpDeviceInterfaceData
        {
            public int Size;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [DllImport("hid.dll")]
        private static extern void HidD_GetHidGuid(out Guid hidGuid);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern bool HidD_GetAttributes(
            SafeFileHandle hidDeviceObject, ref HidAttributes attributes);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(
            ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, uint flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInterfaces(
            IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid,
            uint memberIndex, ref SpDeviceInterfaceData deviceInterfaceData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceInterfaceDetail(
            IntPtr deviceInfoSet, ref SpDeviceInterfaceData deviceInterfaceData,
            IntPtr deviceInterfaceDetailData, uint deviceInterfaceDetailDataSize,
            out uint requiredSize, IntPtr deviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(
            string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes,
            uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);
    }
}
