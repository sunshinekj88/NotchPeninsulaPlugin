using NotchPeninsula.Plugins;

namespace NetworkSpeedMonitor;

/// <summary>
/// Entry point discovered by NotchPeninsula. A background refresh runs every second:
/// the counter baseline is captured immediately, then each tick publishes a new snapshot.
/// </summary>
public sealed class NetworkSpeedPlugin : INotchPlugin, IDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1);

    private readonly NetworkSpeedSampler _monitor =
        new(WindowsNetworkInterfaceSource.Read);
    private IPluginHost? _host;
    private IDisposable? _refresh;
    private int _disposed;
    private string _lastDown = "0 B/s";
    private string _lastUp = "0 B/s";

    public string Id => NetworkSpeedInfo.PluginId;

    public string DisplayName => NetworkSpeedInfo.DisplayName;

    public string Version => "1.0.0";

    public string Author => "NPS Community";

    public void Initialize(IPluginHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));

        // Establish a counter baseline now so the very first 1-second tick already
        // reports real traffic instead of spending the first interval at zero.
        NetworkSnapshot initial = _monitor.Sample();
        _lastDown = SpeedFormatter.Format(initial.ReceiveBytesPerSecond);
        _lastUp = SpeedFormatter.Format(initial.SendBytesPerSecond);

        host.RegisterWidget(new NetworkSpeedWidget(_monitor, host));

        _refresh = host.ScheduleRefresh(RefreshInterval, Refresh);
    }

    private void Refresh()
    {
        if (Volatile.Read(ref _disposed) != 0) return;

        NetworkSnapshot snapshot = _monitor.Sample();
        string down = SpeedFormatter.Format(snapshot.ReceiveBytesPerSecond);
        string up = SpeedFormatter.Format(snapshot.SendBytesPerSecond);
        if (string.Equals(down, _lastDown, StringComparison.Ordinal)
            && string.Equals(up, _lastUp, StringComparison.Ordinal))
        {
            return;
        }

        _lastDown = down;
        _lastUp = up;
        try { _host?.InvalidateWidgetLayout(); } catch { }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        try { _refresh?.Dispose(); } catch { }
        _refresh = null;
        _monitor.Dispose();
        _host = null;
    }
}
