using System.Globalization;
using NotchPeninsula.Plugins;

namespace NetworkSpeedMonitor;

/// <summary>
/// Entry point discovered by NotchPeninsula. A background refresh runs every second:
/// the counter baseline is captured immediately, then each tick publishes a new snapshot.
/// Width changes only when the user edits the settings page or config.json; speed updates
/// never re-measure layout.
/// </summary>
public sealed class NetworkSpeedPlugin : INotchPlugin, IDisposable
{
    private const string PluginVersion = "1.2.0";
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

        // Register the declarative settings page (rendered by NpsSettingsHub on this host).
        host.RegisterSettingsPage(new NetworkSpeedSettingsPage());
        host.SettingsChanged += OnSettingsChanged;

        // The JSON file is authoritative at startup; mirror its value into the host setting
        // so the settings hub shows the same width the widget is actually using.
        PushConfigWidthToHost();

        host.RegisterWidget(new NetworkSpeedWidget(_monitor, host, _config));
        _refresh = host.ScheduleRefresh(RefreshInterval, Refresh);
    }

    private void Refresh()
    {
        if (Volatile.Read(ref _disposed) != 0) return;

        // Speed data always refreshes every second, but the cached layout is intentionally
        // not invalidated: changing numbers must not change the island width.
        _monitor.Sample();

        if (_config?.RefreshIfChanged() == true)
        {
            // Hand-edited config.json: mirror into the registry so the settings hub displays it.
            PushConfigWidthToHost();
            try { _host?.InvalidateWidgetLayout(); } catch { }
        }
    }

    /// <summary>Settings hub / registry edit: apply immediately and write config.json.</summary>
    private void OnSettingsChanged()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        IPluginHost? host = _host;
        WidgetConfigStore? config = _config;
        if (host == null || config == null) return;

        try
        {
            string raw = host.GetSetting(WidgetConfig.WidthPropertyName, "");
            if (!WidgetConfig.TryParseScalar(raw, out float width)) return;
            if (!config.SetWidth(width)) return;
            host.InvalidateWidgetLayout();
        }
        catch
        {
            // A settings write must never propagate into the host's event loop.
        }
    }

    private void PushConfigWidthToHost()
    {
        IPluginHost? host = _host;
        WidgetConfigStore? config = _config;
        if (host == null || config == null) return;

        try
        {
            string value = config.WidgetWidth.ToString("0", CultureInfo.InvariantCulture);
            string current = host.GetSetting(WidgetConfig.WidthPropertyName, "");
            if (!string.Equals(current, value, StringComparison.Ordinal))
                host.SetSetting(WidgetConfig.WidthPropertyName, value);
        }
        catch
        {
            // The widget still uses the in-memory config if registry access fails.
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IPluginHost? host = _host;
        if (host != null)
        {
            try { host.SettingsChanged -= OnSettingsChanged; } catch { }
        }

        try { _refresh?.Dispose(); } catch { }
        _refresh = null;
        _monitor.Dispose();
        _config = null;
        _host = null;
    }
}
