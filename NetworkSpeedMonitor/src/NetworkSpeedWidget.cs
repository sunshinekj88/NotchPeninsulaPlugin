using NotchPeninsula.Plugins;
using SkiaSharp;

namespace NetworkSpeedMonitor;

/// <summary>
/// Collapsed widget: two live totals in a fixed-width row. Down and up each own a fixed
/// text column; content that is wider than its column is clipped. Speed refresh never
/// changes the layout width, so the host island keeps a constant width.
/// </summary>
internal sealed class NetworkSpeedWidget : IAutoWidthWidget
{
    private const float FontSize = 12.5f;
    private const float ArrowWidth = 7f;
    private const float ArrowHeight = 8f;
    private const float ArrowGap = 3f;
    private const float ColumnGap = 8f;
    private const float WidthOverhead = 4f; // WidgetKit adds 2px safety + 2 * AutoPadX.
    private const float TextBaselineOffset = 4.4f;

    private readonly INetworkSnapshotSource _source;
    private readonly IWidgetWidthSettings _config;
    private readonly IDetailPage _detailPage;
    private IPluginHost? _host;

    public NetworkSpeedWidget(INetworkSnapshotSource source, IPluginHost host, IWidgetWidthSettings config)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _host = host;
        _detailPage = new NetworkSpeedDetailPage(source, CloseDetailPage, config, NotifyWidthChanged);
    }

    public string Id => NetworkSpeedInfo.WidgetId;

    public string DisplayName => NetworkSpeedInfo.DisplayName;

    public IDetailPage? DetailPage => _detailPage;

    // The configured width changes only when the config file changes and the plugin
    // explicitly invalidates layout; it must not be quantized / animated by text updates.
    public bool WidthVaries => false;

    public Box? Layout(float availableHeight)
    {
        // WidgetKit.Measure(Icon(w)) == ceil(w) + 2 (safety) + 2 * AutoPadX.
        // Subtracting that fixed overhead makes the host slot exactly _config.WidgetWidth.
        float innerWidth = Math.Max(1f, _config.WidgetWidth - WidthOverhead);
        return WidgetKit.Icon(innerWidth);
    }

    public void Draw(SKCanvas canvas, SKRect rect, WidgetFrame frame)
    {
        if (frame.Alpha == 0 || rect.Width <= 0f || rect.Height <= 0f) return;

        NetworkSnapshot snapshot = _source.Current;
        string down = SpeedFormatter.Format(snapshot.ReceiveBytesPerSecond);
        string up = SpeedFormatter.Format(snapshot.SendBytesPerSecond);
        ThemePalette palette = ThemePalette.Create(frame.Theme, frame.Alpha);

        SKRect content = WidgetKit.ContentRect(rect);
        float centerY = rect.MidY + frame.TextOffsetY;
        float baseline = centerY + TextBaselineOffset;
        float textColumnWidth = TextColumnWidth(content.Width);

        using var fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        using var text = new SKPaint
        {
            IsAntialias = true,
            Typeface = WidgetKit.Typeface(TextWeight.SemiBold),
            TextSize = FontSize,
            TextAlign = SKTextAlign.Left,
            Color = palette.Primary,
        };

        canvas.Save();
        try
        {
            // Hard guarantee: nothing drawn by this widget can leave its slot.
            canvas.ClipRect(new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom));

            float x = content.Left;
            DrawColumn(canvas, fill, text, frame, palette, down: true, down,
                x, centerY, baseline, textColumnWidth, rect.Top, rect.Bottom);
            x += ArrowWidth + ArrowGap + textColumnWidth + ColumnGap;
            DrawColumn(canvas, fill, text, frame, palette, down: false, up,
                x, centerY, baseline, textColumnWidth, rect.Top, rect.Bottom);
        }
        finally
        {
            canvas.Restore();
        }
    }

    internal static float TextColumnWidth(float contentWidth)
    {
        float available = contentWidth - 2f * (ArrowWidth + ArrowGap) - ColumnGap;
        return available > 0f ? MathF.Floor(available * 0.5f) : 0f;
    }

    private static void DrawColumn(
        SKCanvas canvas,
        SKPaint fill,
        SKPaint text,
        WidgetFrame frame,
        ThemePalette palette,
        bool down,
        string value,
        float columnLeft,
        float centerY,
        float baseline,
        float textColumnWidth,
        float clipTop,
        float clipBottom)
    {
        SKColor color = down ? palette.DownColor : palette.UpColor;
        GraphicsHelpers.DrawArrow(canvas, fill, columnLeft + ArrowWidth * 0.5f, centerY,
            ArrowWidth, ArrowHeight, down, color);

        if (textColumnWidth <= 0f) return;

        float textLeft = columnLeft + ArrowWidth + ArrowGap;
        canvas.Save();
        try
        {
            // Fixed text width; a long value is simply cut at the column edge (no ellipsis,
            // no push of the following column, no change to the island width).
            canvas.ClipRect(new SKRect(textLeft, clipTop, textLeft + textColumnWidth, clipBottom));
            text.Color = palette.Primary;
            PluginTone.DrawText(canvas, frame.Theme, value, textLeft, baseline, text);
        }
        finally
        {
            canvas.Restore();
        }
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

    private void NotifyWidthChanged()
    {
        try { _host?.InvalidateWidgetLayout(); } catch { }
    }
}
