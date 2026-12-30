using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NetworkSpeedMonitor;

/// <summary>
/// Reads 64-bit per-interface octet counters with GetIfTable2. The struct layout is
/// documented in netioapi.h: MIB_IF_ROW2 is 1352 bytes and the table rows start at
/// byte offset 8. Field offsets below are fixed and verified against Windows 11.
/// </summary>
internal static class WindowsNetworkInterfaceSource
{
    private const int TableHeaderSize = 8;
    private const int RowSize = 1352;
    private const int OffsetIndex = 8;
    private const int OffsetName = 28;
    private const int OffsetDescription = 542;
    private const int OffsetType = 1128;
    private const int OffsetTunnelType = 1132;
    private const int OffsetFlags = 1152;
    private const int OffsetOperStatus = 1156;
    private const int OffsetAdminStatus = 1160;
    private const int OffsetInOctets = 1208;
    private const int OffsetOutOctets = 1280;
    private const int NameCharCount = 257;

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetIfTable2(out IntPtr table);

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern void FreeMibTable(IntPtr table);

    public static IReadOnlyList<RawInterface> Read()
    {
        IntPtr table = IntPtr.Zero;
        uint result = GetIfTable2(out table);
        if (result != 0 || table == IntPtr.Zero)
        {
            int code = result == 0 ? 5 : unchecked((int)result);
            throw new Win32Exception(code, "GetIfTable2 failed with Win32 error " + code);
        }

        try
        {
            int count = Marshal.ReadInt32(table, 0);
            if (count < 0) count = 0;

            var rows = new List<RawInterface>(count);
            IntPtr firstRow = IntPtr.Add(table, TableHeaderSize);
            for (int i = 0; i < count; i++)
            {
                IntPtr row = IntPtr.Add(firstRow, checked(i * RowSize));
                uint index = unchecked((uint)Marshal.ReadInt32(row, OffsetIndex));
                ulong luid = unchecked((ulong)Marshal.ReadInt64(row, 0));
                // A NET_LUID of 0 is not valid. Keep a distinct fallback key just in case.
                ulong key = luid != 0 ? luid : 0x8000_0000_0000_0000UL | index;

                rows.Add(new RawInterface(
                    key,
                    index,
                    ReadUnicodeString(row, OffsetName),
                    ReadUnicodeString(row, OffsetDescription),
                    unchecked((uint)Marshal.ReadInt32(row, OffsetType)),
                    unchecked((uint)Marshal.ReadInt32(row, OffsetTunnelType)),
                    Marshal.ReadByte(row, OffsetFlags),
                    unchecked((uint)Marshal.ReadInt32(row, OffsetOperStatus)),
                    unchecked((uint)Marshal.ReadInt32(row, OffsetAdminStatus)),
                    unchecked((ulong)Marshal.ReadInt64(row, OffsetInOctets)),
                    unchecked((ulong)Marshal.ReadInt64(row, OffsetOutOctets))));
            }

            return rows;
        }
        finally
        {
            FreeMibTable(table);
        }
    }

    private static string ReadUnicodeString(IntPtr row, int offset)
    {
        IntPtr address = IntPtr.Add(row, offset);
        string value = Marshal.PtrToStringUni(address, NameCharCount) ?? string.Empty;
        int terminator = value.IndexOf('\0');
        if (terminator >= 0) value = value.Substring(0, terminator);
        return value.Trim();
    }
}
