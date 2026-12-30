namespace NetworkSpeedMonitor;

/// <summary>
/// Selects the network adapters a user sees in Windows "Network Connections":
/// present + enabled, not loopback / tunnel, and without the filter/extension rows
/// that GetIfTable2 exposes several times for one physical adapter.
/// </summary>
internal static class NetworkAdapterFilter
{
    private const uint IfTypeLoopback = 24;
    private const byte FilterInterfaceFlag = 0x02;
    private const uint OperUp = 1;
    private const uint AdminUp = 1;

    private static readonly string[] HiddenDescriptionFragments =
    {
        "WFP Native MAC Layer",
        "WFP 802.3 MAC Layer",
        "QoS Packet Scheduler",
        "Native WiFi Filter",
        "Virtual WiFi Filter",
        "LightWeight Filter",
        "Virtual Switch Extension Adapter",
        "Kernel Debug",
        "Microsoft ISATAP",
        "Teredo Tunneling",
        "IP-HTTPS Platform",
        "6to4 Adapter",
        "Loopback Adapter",
    };

    public static bool IsVisible(RawInterface adapter)
    {
        if (string.IsNullOrWhiteSpace(adapter.Name)) return false;
        if (adapter.OperStatus != OperUp || adapter.AdminStatus != AdminUp) return false;
        if ((adapter.Flags & FilterInterfaceFlag) != 0) return false;
        if (adapter.Type == IfTypeLoopback || adapter.TunnelType != 0) return false;

        string description = adapter.Description?.Trim() ?? string.Empty;
        if (description.StartsWith("WAN Miniport", StringComparison.OrdinalIgnoreCase)) return false;

        foreach (string fragment in HiddenDescriptionFragments)
        {
            if (description.Contains(fragment, StringComparison.OrdinalIgnoreCase)) return false;
        }

        return true;
    }

    /// <summary>
    /// De-duplicates rows that share a LUID, then returns a stable display order:
    /// hardware interfaces first, virtual ones after, each group sorted by friendly name.
    /// </summary>
    public static List<RawInterface> Prepare(IEnumerable<RawInterface>? rows)
    {
        if (rows == null) return new List<RawInterface>();

        return rows
            .Where(IsVisible)
            .GroupBy(adapter => adapter.Key)
            .Select(group => group.OrderByDescending(adapter => adapter.IsHardware).First())
            .OrderBy(adapter => adapter.IsHardware ? 0 : 1)
            .ThenBy(adapter => adapter.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(adapter => adapter.Description, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
