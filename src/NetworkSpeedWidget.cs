using NotchPeninsula.Plugins;
using SkiaSharp;

namespace NetworkSpeedMonitor;

/// <summary>
/// Collapsed widget: two live totals in a compact row. Clicking the row asks the host to
/// toggle this widget's detail page, whose list shows every adapter separately.
/// </summary>
internal sealed class NetworkSpeedWidget : IAutoWidthWidget
{
    private const float FontSize = 12.5f;
    private const float ArrowWidth = 7f;
    private const float ArrowHeight = 8f;
    private const float ChevronWidth = 7f;
    private const float ChevronHeight = 3.4f;
    private const float DownUpGap = 8f;
    private const float ChevronGap = 4f;

    private readonly INetworkSnapshotSource _source;
    private readonly IDetailPage _detailPage;
    private IPluginHost? _host;

    public NetworkSpeedWidget(INetworkSnapshotSource source, IPluginHost host)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _host = host;
        _detailPage = new NetworkSpeedDetailPage(source, CloseDetailPage);
    }

    public string Id => NetworkSpeedInfo.WidgetId;

    public string DisplayName => NetworkSpeedInfo.DisplayName;

    public IDetailPage? DetailPage => _detailPage;

    public bool WidthVaries => true;

    public Box? Layout(float availableHeight)
    {
        NetworkSnapshot snapshot = _source.Current;
        string down = SpeedFormatter.Format(snapshot.ReceiveBytesPerSecond);
        string up = SpeedFormatter.Format(snapshot.SendBytesPerSecond);

        return WidgetKit.Row(
            WidgetKit.Icon(ArrowWidth),
            WidgetKit.Gap(3f),
            WidgetKit.Text(down, FontSize, TextWeight.SemiBold),
            WidgetKit.Gap(DownUpGap),
            WidgetKit.Icon(ArrowWidth),
            WidgetKit.Gap(3f),
            WidgetKit.Text(up, FontSize, TextWeight.SemiBold),
            WidgetKit.Gap(ChevronGap),
            WidgetKit.Icon(ChevronWidth));
    }

    public void Draw(SKCanvas canvas, SKRect rect, WidgetFrame frame)
    {
        if (frame.Alpha == 0) return;

        NetworkSnapshot snapshot = _source.Current;
        string down = SpeedFormatter.Format(snapshot.ReceiveBytesPerSecond);
        string up = SpeedFormatter.Format(snapshot.SendBytesPerSecond);
        ThemePalette palette = ThemePalette.Create(frame.Theme, frame.Alpha);

        SKRect content = WidgetKit.ContentRect(rect);
        float centerY = rect.MidY + frame.TextOffsetY;
        float baseline = centerY + 4.4f;
        float x = content.Left;

        using var fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        using var text = new SKPaint
        {
            IsAntialias = true,
            Typeface = WidgetKit.Typeface(TextWeight.SemiBold),
            TextSize = FontSize,
            TextAlign = SKTextAlign.Left,
            Color = palette.Primary,
        };

        GraphicsHelpers.DrawArrow(canvas, fill, x + ArrowWidth * 0.5f, centerY,
            ArrowWidth, ArrowHeight, true, palette.DownColor);
        x += ArrowWidth + 3f;
        PluginTone.DrawText(canvas, frame.Theme, down, x, baseline, text);
        x += text.MeasureText(down) + DownUpGap;

        GraphicsHelpers.DrawArrow(canvas, fill, x + ArrowWidth * 0.5f, centerY,
            ArrowWidth, ArrowHeight, false, palette.UpColor);
        x += ArrowWidth + 3f;
        text.Color = palette.Primary;
        PluginTone.DrawText(canvas, frame.Theme, up, x, baseline, text);
        x += text.MeasureText(up) + ChevronGap;

        using var line = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.35f,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
            Color = PluginTone.ColorFor(
                canvas,
                new SKRect(x, centerY - ChevronHeight, x + ChevronWidth, centerY + ChevronHeight),
                frame.IsHovered ? palette.Primary : palette.Secondary,
                sub: !frame.IsHovered),
        };
        using var chevron = new SKPath();
        chevron.MoveTo(x, centerY - ChevronHeight * 0.42f);
        chevron.LineTo(x + ChevronWidth * 0.5f, centerY + ChevronHeight * 0.48f);
        chevron.LineTo(x + ChevronWidth, centerY - ChevronHeight * 0.42f);
        canvas.DrawPath(chevron, line);
    }

    public WidgetHit HitTest(float x, float y, SKRect rect)
    {
        return x >= 0f && x <= rect.Width && y >= 0f && y <= rect.Height
            ? new WidgetHit("open")
            : WidgetHit.None;
    }

    public void OnLeftClick(string? action, float x, float y)
    {
        if (!string.Equals(action, "open", StringComparison.Ordinal)) return;
        try
        {
            _host?.ToggleDetailPage(Id);
        }
        catch (MissingMethodException)
        {
            // Older hosts without ToggleDetailPage; opening still satisfies "click to expand".
            try { _host?.OpenDetailPage(Id); } catch { }
        }
        catch
        {
            // A failed open attempt must never take down the host's input loop.
        }
    }

    public void OnRightClick() { }

    public void OnActivate(IPluginHost host) => _host = host;

    public void OnDeactivate() => _host = null;

    private void CloseDetailPage()
    {
        try { _host?.CloseDetailPage(); } catch { }
    }
}
