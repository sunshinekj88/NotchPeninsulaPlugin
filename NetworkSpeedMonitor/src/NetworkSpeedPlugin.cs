using NotchPeninsula.Plugins;

namespace NetworkSpeedMonitor;

/// <summary>
/// Entry point discovered by NotchPeninsula. A background refresh runs every second:
/// the counter baseline is captured immediately, then each tick publishes a new snapshot.
/// Width changes only when the user moves a width slider or edits config.json; speed updates
/// never re-measure layout. The plugin does not use host settings / registry.
/// </summary>
public sealed class NetworkSpeedPlugin : INotchPlugin, IDisposable
{
    private const string PluginVersion = "1.3.0";
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1);

    private readonly NetworkSpeedSampler _monitor =
        new(WindowsNetworkInterfaceSource.Read);
    private readonly WidgetConfigStore? _injectedConfig;
    private WidgetConfigStore? _config;
    private IPluginHost? _host;
    private IDisposable? _refresh;
    private int _disposed;

    public NetworkSpeedPlugin() { }

    /// <summary>Test hook that points config persistence at a temporary file.</summary>
    internal NetworkSpeedPlugin(WidgetConfigStore config)
    {
        _injectedConfig = config ?? throw new ArgumentNullException(nameof(config));
    }

    public string Id => NetworkSpeedInfo.PluginId;

    public string DisplayName => NetworkSpeedInfo.DisplayName;

    public string Version => PluginVersion;

    public string Author => "NPS Community";

    public void Initialize(IPluginHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _config = _injectedConfig ?? new WidgetConfigStore();

        // Establish a counter baseline now so the very first 1-second tick already
        // reports real traffic instead of spending the first interval at zero.
        _monitor.Sample();

        // The self-drawn page owns a slider and persists only to config.json.
        host.RegisterSettingsPage(new NetworkSpeedSettingsPage(_config, NotifyWidthChanged));
        host.RegisterWidget(new NetworkSpeedWidget(_monitor, host, _config));
        _refresh = host.ScheduleRefresh(RefreshInterval, Refresh);
    }

    private void Refresh()
    {
        if (Volatile.Read(ref _disposed) != 0) return;

        // Speed data refreshes every second, but the cached layout is not invalidated:
        // changing numbers must not change the island width.
        _monitor.Sample();

        // Only a manual edit of config.json can change the width here.
        if (_config?.RefreshIfChanged() == true) NotifyWidthChanged();
    }

    private void NotifyWidthChanged()
    {
        try { _host?.InvalidateWidgetLayout(); } catch { }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        try { _refresh?.Dispose(); } catch { }
        _refresh = null;
        _monitor.Dispose();
        _config = null;
        _host = null;
    }
}
