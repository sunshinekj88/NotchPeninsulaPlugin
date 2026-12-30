namespace NetworkSpeedMonitor;

/// <summary>One raw row returned by Windows GetIfTable2. Units: bytes, counters are 64-bit.</summary>
internal sealed record RawInterface(
    ulong Key,
    uint Index,
    string Name,
    string Description,
    uint Type,
    uint TunnelType,
    byte Flags,
    uint OperStatus,
    uint AdminStatus,
    ulong InOctets,
    ulong OutOctets)
{
    public bool IsHardware => (Flags & 0x01) != 0;
}

internal interface INetworkSnapshotSource
{
    NetworkSnapshot Current { get; }
}

/// <summary>Immutable per-adapter sample shown by the widget and the expanded panel.</summary>
internal sealed class AdapterSnapshot
{
    public AdapterSnapshot(
        ulong key,
        string name,
        string description,
        bool isHardware,
        double receiveBytesPerSecond,
        double sendBytesPerSecond,
        float[] receiveHistory,
        float[] sendHistory)
    {
        Key = key;
        Name = name;
        Description = description;
        IsHardware = isHardware;
        ReceiveBytesPerSecond = receiveBytesPerSecond;
        SendBytesPerSecond = sendBytesPerSecond;
        ReceiveHistory = receiveHistory;
        SendHistory = sendHistory;
    }

    public ulong Key { get; }
    public string Name { get; }
    public string Description { get; }
    public bool IsHardware { get; }
    public double ReceiveBytesPerSecond { get; }
    public double SendBytesPerSecond { get; }
    public float[] ReceiveHistory { get; }
    public float[] SendHistory { get; }
}

/// <summary>A consistent snapshot; the reference is swapped atomically once per second.</summary>
internal sealed class NetworkSnapshot
{
    public const int HistoryLength = 30;

    public static readonly NetworkSnapshot Empty =
        new(Array.Empty<AdapterSnapshot>(), 0d, 0d);

    public NetworkSnapshot(AdapterSnapshot[] adapters, double receiveBytesPerSecond, double sendBytesPerSecond)
    {
        Adapters = adapters;
        ReceiveBytesPerSecond = receiveBytesPerSecond;
        SendBytesPerSecond = sendBytesPerSecond;
    }

    public AdapterSnapshot[] Adapters { get; }
    public double ReceiveBytesPerSecond { get; }
    public double SendBytesPerSecond { get; }
}
