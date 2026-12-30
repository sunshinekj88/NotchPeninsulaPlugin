using NotchPeninsula.Plugins;
using NetworkSpeedMonitor;

namespace NetworkSpeed.Tests;

internal sealed class TestSource : INetworkSnapshotSource
{
    public NetworkSnapshot Current { get; set; } = NetworkSnapshot.Empty;
}

/// <summary>Small host test double: mirrors the widget / detail-page / refresh contract.</summary>
internal sealed class PreviewHost : IPluginHost
{
    public IWidget? Widget { get; private set; }
    public IDetailPage? ActiveDetailPage { get; private set; }
    public string? ActiveDetailWidgetId { get; private set; }
    public TimeSpan? RefreshInterval { get; private set; }
    public Action? RefreshCallback { get; private set; }
    public int LayoutInvalidations { get; private set; }
    public ISettingsPage? RegisteredSettingsPage { get; private set; }
    public int SettingsReadCount { get; private set; }
    public int SettingsWriteCount { get; private set; }

    private readonly Dictionary<string, string> _settings = new(StringComparer.Ordinal);
    private Action? _settingsChanged;

    public void RegisterWidget(IWidget widget)
    {
        Widget = widget;
        widget.OnActivate(this);
    }

    public void RegisterSecondaryWidget(ISecondaryWidget widget) { }
    public void RegisterSettingsPage(ISettingsPage page) => RegisteredSettingsPage = page;
    public IDisposable RegisterLiveWindow(ILiveWindow window) => throw new NotSupportedException();
    public RenderTheme CurrentTheme => PreviewRenderer.DarkTheme;
    public void PostReminder(ReminderData reminder) { }
    public string GetSetting(string key, string fallback)
    {
        SettingsReadCount++;
        return _settings.TryGetValue(key, out string? value) ? value : fallback;
    }

    public void SetSetting(string key, string value)
    {
        _settings[key] = value;
        SettingsWriteCount++;
        _settingsChanged?.Invoke();
    }

    public event Action? SettingsChanged
    {
        add => _settingsChanged += value;
        remove => _settingsChanged -= value;
    }

    public IDisposable ScheduleRefresh(TimeSpan interval, Action callback)
    {
        RefreshInterval = interval;
        RefreshCallback = callback;
        return new RefreshStub(this);
    }

    public void FireRefresh() => RefreshCallback?.Invoke();

    public void RequestRedraw() { }

    public void OpenDetailPage(string widgetId)
    {
        if (Widget == null || !string.Equals(Widget.Id, widgetId, StringComparison.OrdinalIgnoreCase)) return;
        if (Widget.DetailPage == null) return;
        ActiveDetailWidgetId = widgetId;
        ActiveDetailPage = Widget.DetailPage;
    }

    public bool TryOpenDetailPage(string widgetId)
    {
        if (ActiveDetailPage != null && string.Equals(ActiveDetailWidgetId, widgetId, StringComparison.OrdinalIgnoreCase))
            return true;
        OpenDetailPage(widgetId);
        return ActiveDetailPage != null;
    }

    public void CloseDetailPage()
    {
        ActiveDetailPage = null;
        ActiveDetailWidgetId = null;
    }

    public bool ToggleDetailPage(string widgetId)
    {
        if (ActiveDetailPage != null && string.Equals(ActiveDetailWidgetId, widgetId, StringComparison.OrdinalIgnoreCase))
        {
            CloseDetailPage();
            return true;
        }
        return TryOpenDetailPage(widgetId);
    }

    public IDisposable RegisterMspTool(string tool, string description, Delegate handler, System.Text.Json.JsonElement? inputSchema = null) => throw new NotSupportedException();
    public IDisposable RegisterMspToolsFrom(object instance) => throw new NotSupportedException();
    public IDisposable DeclareMspSignal(string action, string description) => throw new NotSupportedException();
    public void PublishMspSignal(string path, object? payload) { }
    public void InvalidateWidgetLayout() => LayoutInvalidations++;
    public float GetPluginRowBudget() => 1920f;
    public float GetSlotBudget(string widgetId) => 1920f;
    public IPluginWindow CreateWindow(string title, int width, int height) => throw new NotSupportedException();
    public bool StartFileDrag(IReadOnlyList<string> paths, bool allowMove = false) => false;
    public void RegisterUninstallDirectory(string path) { }
    public void RegisterUninstallAction(Action action) { }

    private sealed class RefreshStub : IDisposable
    {
        private readonly PreviewHost _host;
        public RefreshStub(PreviewHost host) => _host = host;
        public void Dispose()
        {
            _host.RefreshCallback = null;
        }
    }
}
