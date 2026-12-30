using NotchPeninsula.Plugins;
using SkiaSharp;

namespace NetworkSpeedMonitor;

/// <summary>
/// Self-drawn settings page for the NpsSettingsHub plugin. By using ICustomSettingsPage
/// with no declarative controls, the hub never reads or writes host settings (registry);
/// this page owns its slider and persists only to config.json through WidgetConfigStore.
/// </summary>
internal sealed class NetworkSpeedSettingsPage : ISettingsPage, ICustomSettingsPage
{
    private readonly IWidgetWidthSettings _config;
    private readonly Action _widthChanged;
    private SKRect _lastBounds;
    private bool _hasBounds;
    private bool _dragging;
    private bool _hovering;

    public NetworkSpeedSettingsPage(IWidgetWidthSettings config, Action widthChanged)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _widthChanged = widthChanged ?? throw new ArgumentNullException(nameof(widthChanged));
    }

    public string Title => "实时网速设置";

    // No declarative controls on purpose: all interaction is handled by the self-drawn slider.
    public IReadOnlyList<SettingControl> Controls => Array.Empty<SettingControl>();

    public float MeasureHeight() => WidthSliderView.PreferredHeight;

    public void Draw(SKCanvas canvas, SKRect rect, RenderTheme theme)
    {
        _lastBounds = rect;
        _hasBounds = true;
        WidthSliderView.Draw(canvas, rect, theme, _config.WidgetWidth, _hovering, _dragging);
    }

    public void OnMouseDown(float x, float y)
    {
        if (!_hasBounds) return;
        _hovering = WidthSliderView.HitRect(_lastBounds).Contains(x, y);
        if (!_hovering) return;
        _dragging = true;
        ApplyWidthFromX(x);
    }

    public void OnMouseMove(float x, float y)
    {
        if (!_hasBounds) return;
        _hovering = WidthSliderView.HitRect(_lastBounds).Contains(x, y);
        if (_dragging) ApplyWidthFromX(x);
    }

    public void OnMouseUp(float x, float y)
    {
        if (_dragging)
        {
            ApplyWidthFromX(x);
            _dragging = false;
        }
        _hovering = _hasBounds && WidthSliderView.HitRect(_lastBounds).Contains(x, y);
    }

    private void ApplyWidthFromX(float x)
    {
        float width = WidthSliderView.WidthFromX(x, _lastBounds);
        if (!_config.SetWidth(width)) return;
        try { _widthChanged(); } catch { }
    }
}
