using NotchPeninsula.Plugins;
using SkiaSharp;

namespace NetworkSpeedMonitor;

/// <summary>
/// Expanded adapter list. Layout is calculated against the target size and scaled into the
/// host's animated rect, so text does not reflow during expand / collapse animations.
/// </summary>
internal sealed class NetworkSpeedDetailPage : IDetailPage
{
    private const string CloseAction = "close";
    private const string ConfigAction = "config";
    private const string BackAction = "back";
    private const float HeaderTitleSize = 14f;
    private const float HeaderTotalSize = 12f;
    private const float FooterSize = 10.5f;
    private const float RowNameSize = 14f;
    private const float RowDescriptionSize = 11f;
    private const float RowSpeedSize = 11.5f;
    private const float SpeedArrowWidth = 6.5f;
    private const float SpeedArrowHeight = 7.5f;

    private readonly INetworkSnapshotSource _source;
    private readonly Action _close;
    private readonly IWidgetWidthSettings _config;
    private readonly Action _widthChanged;
    private int _scrollRow;
    private int _hoverRow = -1;
    private volatile bool _hoverClose;
    private volatile bool _hoverConfig;
    private volatile bool _hoverBack;
    private bool _showConfig;
    private volatile bool _hoverSlider;
    private volatile bool _draggingSlider;

    public NetworkSpeedDetailPage(
        INetworkSnapshotSource source,
        Action close,
        IWidgetWidthSettings config,
        Action widthChanged)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _close = close ?? throw new ArgumentNullException(nameof(close));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _widthChanged = widthChanged ?? throw new ArgumentNullException(nameof(widthChanged));
    }

    public float MeasureWidth() => PanelLayout.Width;

    public float MeasureHeight() => CurrentLayoutHeight(_source.Current.Adapters.Length);

    private float CurrentLayoutHeight(int adapterCount)
        => Volatile.Read(ref _showConfig)
            ? PanelLayout.ConfigHeight
            : PanelLayout.DesiredHeight(adapterCount);

    public bool ResizeWithContent => true;

    // Give the reader time to move the pointer away, while still auto-collapsing like
    // other host panels. Right-click and the visible close button close it immediately.
    public TimeSpan AutoCollapseDelay => TimeSpan.FromSeconds(10);

    public bool WantsWheel => true;

    internal int ScrollRow => Volatile.Read(ref _scrollRow);

    internal int HoverRow => Volatile.Read(ref _hoverRow);

    internal bool ShowConfig => Volatile.Read(ref _showConfig);

    public WidgetHit HitTest(float x, float y, SKRect rect)
    {
        if (!TryToLayout(x, y, rect, out float lx, out float ly)) return WidgetHit.None;
        if (PanelLayout.CloseButtonRect().Contains(lx, ly))
            return new WidgetHit(CloseAction);
        if (Volatile.Read(ref _showConfig))
            return PanelLayout.BackButtonRect().Contains(lx, ly)
                ? new WidgetHit(BackAction)
                : WidgetHit.None;
        return PanelLayout.ConfigButtonRect().Contains(lx, ly)
            ? new WidgetHit(ConfigAction)
            : WidgetHit.None;
    }

    public void OnAction(string? action, float x, float y)
    {
        if (string.Equals(action, CloseAction, StringComparison.Ordinal))
        {
            try { _close(); } catch { }
            return;
        }

        if (string.Equals(action, ConfigAction, StringComparison.Ordinal))
        {
            Volatile.Write(ref _showConfig, true);
            ResetPointerState();
            return;
        }

        if (string.Equals(action, BackAction, StringComparison.Ordinal))
        {
            Volatile.Write(ref _showConfig, false);
            ResetPointerState();
        }
    }

    public void OnMouseMove(float x, float y)
    {
        NetworkSnapshot snapshot = _source.Current;
        int count = snapshot.Adapters.Length;
        _hoverClose = PanelLayout.CloseButtonRect().Contains(x, y);

        if (Volatile.Read(ref _showConfig))
        {
            _hoverBack = PanelLayout.BackButtonRect().Contains(x, y);
            _hoverConfig = false;
            Volatile.Write(ref _hoverRow, -1);
            _hoverSlider = WidthSliderView.HitRect(PanelLayout.ConfigCardRect()).Contains(x, y);
            if (_draggingSlider) ApplySliderFromX(x);
            return;
        }

        _hoverBack = false;
        _hoverSlider = false;
        _draggingSlider = false;

        float panelHeight = CurrentLayoutHeight(count);
        int scroll = ClampScroll(Volatile.Read(ref _scrollRow), count, panelHeight);
        _scrollRow = scroll;

        _hoverConfig = PanelLayout.ConfigButtonRect().Contains(x, y);
        int hover = -1;
        float listHeight = PanelLayout.VisibleListHeight(count, panelHeight);
        if (count > 0
            && x >= PanelLayout.RowSidePad
            && x <= PanelLayout.RowSidePad + PanelLayout.RowWidth
            && y >= PanelLayout.ListTop
            && y <= PanelLayout.ListTop + listHeight)
        {
            const float step = PanelLayout.RowHeight + PanelLayout.RowGap;
            float localY = y - PanelLayout.ListTop;
            int visual = (int)Math.Floor(localY / step);
            float within = localY - visual * step;
            int index = scroll + visual;
            if (within <= PanelLayout.RowHeight && index >= 0 && index < count) hover = index;
        }

        Volatile.Write(ref _hoverRow, hover);
    }

    public void OnMouseDown(float x, float y)
    {
        if (!Volatile.Read(ref _showConfig)) return;
        if (!WidthSliderView.HitRect(PanelLayout.ConfigCardRect()).Contains(x, y)) return;
        _draggingSlider = true;
        _hoverSlider = true;
        ApplySliderFromX(x);
    }

    public void OnMouseUp(float x, float y)
    {
        if (!_draggingSlider) return;
        ApplySliderFromX(x);
        _draggingSlider = false;
    }

    public void OnMouseLeave()
    {
        ResetPointerState();
    }

    public void OnWheel(int delta, float x, float y)
    {
        if (delta == 0 || Volatile.Read(ref _showConfig)) return;
        NetworkSnapshot snapshot = _source.Current;
        int count = snapshot.Adapters.Length;
        float panelHeight = CurrentLayoutHeight(count);
        int maxScroll = PanelLayout.MaxScrollRow(count, panelHeight);
        int step = delta > 0 ? -1 : 1;
        int next = Math.Clamp(Volatile.Read(ref _scrollRow) + step, 0, maxScroll);
        Volatile.Write(ref _scrollRow, next);
    }

    private void ResetPointerState()
    {
        Volatile.Write(ref _hoverRow, -1);
        _hoverClose = false;
        _hoverConfig = false;
        _hoverBack = false;
        _hoverSlider = false;
        _draggingSlider = false;
    }

    private void ApplySliderFromX(float x)
    {
        float width = WidthSliderView.WidthFromX(x, PanelLayout.ConfigCardRect());
        if (!_config.SetWidth(width)) return;
        try { _widthChanged(); } catch { }
    }

    public void Draw(SKCanvas canvas, SKRect rect, WidgetFrame frame)
    {
        if (frame.Alpha == 0 || rect.Width <= 0f || rect.Height <= 0f) return;

        NetworkSnapshot snapshot = _source.Current;
        bool showConfig = Volatile.Read(ref _showConfig);
        float layoutWidth = PanelLayout.Width;
        float layoutHeight = showConfig
            ? PanelLayout.ConfigHeight
            : PanelLayout.DesiredHeight(snapshot.Adapters.Length);
        float scale = Math.Min(1f, Math.Min(rect.Width / layoutWidth, rect.Height / layoutHeight));
        if (!(scale > 0f)) return;

        int scroll = 0;
        if (!showConfig)
        {
            scroll = ClampScroll(Volatile.Read(ref _scrollRow), snapshot.Adapters.Length, layoutHeight);
            if (scroll != Volatile.Read(ref _scrollRow)) Volatile.Write(ref _scrollRow, scroll);
        }
        int hoverRow = showConfig ? -1 : Volatile.Read(ref _hoverRow);
        bool hoverClose = _hoverClose;
        bool hoverConfig = _hoverConfig;
        bool hoverBack = _hoverBack;
        bool hoverSlider = _hoverSlider;
        bool draggingSlider = _draggingSlider;

        canvas.Save();
        try
        {
            canvas.Translate(rect.MidX, rect.MidY);
            canvas.Scale(scale);
            canvas.Translate(-layoutWidth * 0.5f, -layoutHeight * 0.5f);
            if (showConfig)
                DrawConfigPanel(canvas, hoverBack, hoverClose, hoverSlider, draggingSlider, frame);
            else
                DrawPanel(canvas, layoutHeight, snapshot, scroll, hoverRow, hoverClose, hoverConfig, frame);
        }
        finally
        {
            canvas.Restore();
        }
    }

    private bool TryToLayout(float x, float y, SKRect rect, out float layoutX, out float layoutY)
    {
        float layoutWidth = PanelLayout.Width;
        float layoutHeight = CurrentLayoutHeight(_source.Current.Adapters.Length);
        layoutX = layoutY = 0f;
        if (rect.Width <= 0f || rect.Height <= 0f) return false;

        float scale = Math.Min(1f, Math.Min(rect.Width / layoutWidth, rect.Height / layoutHeight));
        if (!(scale > 0f)) return false;

        layoutX = (x - rect.Width * 0.5f) / scale + layoutWidth * 0.5f;
        layoutY = (y - rect.Height * 0.5f) / scale + layoutHeight * 0.5f;
        return true;
    }

    private static int ClampScroll(int scroll, int count, float panelHeight)
        => Math.Clamp(scroll, 0, PanelLayout.MaxScrollRow(count, panelHeight));

    private static void DrawPanel(
        SKCanvas canvas,
        float panelHeight,
        NetworkSnapshot snapshot,
        int scrollRow,
        int hoverRow,
        bool hoverClose,
        bool hoverConfig,
        WidgetFrame frame)
    {
        ThemePalette palette = ThemePalette.Create(frame.Theme, frame.Alpha);
        int count = snapshot.Adapters.Length;

        using var fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        using var line = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
        };
        using var text = new SKPaint
        {
            IsAntialias = true,
            Typeface = WidgetKit.Typeface(TextWeight.Normal),
            TextSize = RowDescriptionSize,
            TextAlign = SKTextAlign.Left,
        };

        DrawHeader(canvas, fill, text, palette, snapshot, hoverClose, hoverConfig, frame);

        if (count == 0)
        {
            DrawEmptyState(canvas, fill, text, palette, frame);
        }
        else
        {
            DrawRows(canvas, fill, line, text, palette, snapshot, panelHeight, scrollRow, hoverRow, frame);
        }

        DrawFooter(canvas, text, palette, count, PanelLayout.MaxScrollRow(count, panelHeight), panelHeight, frame);
        DrawScrollbar(canvas, fill, palette, count, panelHeight, scrollRow, frame.Alpha);
    }

    private static void DrawHeader(
        SKCanvas canvas,
        SKPaint fill,
        SKPaint text,
        ThemePalette palette,
        NetworkSnapshot snapshot,
        bool hoverClose,
        bool hoverConfig,
        WidgetFrame frame)
    {
        float centerY = PanelLayout.TopPad + PanelLayout.HeaderHeight * 0.5f;
        float baseline = centerY + 4.9f;

        fill.Style = SKPaintStyle.Fill;
        fill.Color = palette.DownColor;
        canvas.DrawCircle(PanelLayout.RowSidePad + 4f, centerY, 2.6f, fill);

        text.TextAlign = SKTextAlign.Left;
        text.Typeface = WidgetKit.Typeface(TextWeight.SemiBold);
        text.TextSize = HeaderTitleSize;
        text.Color = palette.Primary;
        PluginTone.DrawText(canvas, frame.Theme, "网络适配器", PanelLayout.RowSidePad + 12.5f, baseline, text);

        string down = SpeedFormatter.Format(snapshot.ReceiveBytesPerSecond);
        string up = SpeedFormatter.Format(snapshot.SendBytesPerSecond);

        text.Typeface = WidgetKit.Typeface(TextWeight.SemiBold);
        text.TextSize = HeaderTotalSize;
        float downWidth = text.MeasureText(down);
        float upWidth = text.MeasureText(up);

        const float arrowWidth = 6.5f;
        const float arrowHeight = 7.5f;
        const float arrowGap = 3.5f;
        const float pairGap = 14f;
        SKRect configRect = PanelLayout.ConfigButtonRect();
        SKRect closeRect = PanelLayout.CloseButtonRect();
        float totalWidth = arrowWidth + arrowGap + downWidth + pairGap + arrowWidth + arrowGap + upWidth;
        float x = configRect.Left - 10f - totalWidth;
        float totalBaseline = centerY + 4.3f;

        GraphicsHelpers.DrawArrow(canvas, fill, x + arrowWidth * 0.5f, centerY,
            arrowWidth, arrowHeight, true, palette.DownColor);
        x += arrowWidth + arrowGap;
        text.TextAlign = SKTextAlign.Left;
        text.Color = palette.Primary;
        PluginTone.DrawText(canvas, frame.Theme, down, x, totalBaseline, text);
        x += downWidth + pairGap;

        GraphicsHelpers.DrawArrow(canvas, fill, x + arrowWidth * 0.5f, centerY,
            arrowWidth, arrowHeight, false, palette.UpColor);
        x += arrowWidth + arrowGap;
        text.Color = palette.Primary;
        PluginTone.DrawText(canvas, frame.Theme, up, x, totalBaseline, text);

        // Settings button: opens the built-in width configuration sub-page.
        if (hoverConfig)
        {
            fill.Style = SKPaintStyle.Fill;
            fill.Color = palette.CardFillHover;
            canvas.DrawRoundRect(configRect, 8f, 8f, fill);
        }
        DrawConfigIcon(canvas, palette, configRect, hoverConfig);

        // Close button: a clear, visible exit so the panel can be dismissed without
        // relying on right-click or on the auto-collapse timer.
        if (hoverClose)
        {
            fill.Style = SKPaintStyle.Fill;
            fill.Color = palette.CardFillHover;
            canvas.DrawRoundRect(closeRect, 8f, 8f, fill);
        }

        float crossRadius = 4.4f;
        DrawCloseCross(canvas, palette, closeRect, hoverClose, crossRadius);
    }

    private static void DrawCloseCross(
        SKCanvas canvas, ThemePalette palette, SKRect rect, bool hover, float radius)
    {
        using var line = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.6f,
            StrokeCap = SKStrokeCap.Round,
            Color = PluginTone.ColorFor(canvas, rect, hover ? palette.Primary : palette.Secondary, sub: !hover),
        };
        float cx = rect.MidX;
        float cy = rect.MidY;
        canvas.DrawLine(cx - radius, cy - radius, cx + radius, cy + radius, line);
        canvas.DrawLine(cx + radius, cy - radius, cx - radius, cy + radius, line);
    }

    private static void DrawConfigIcon(SKCanvas canvas, ThemePalette palette, SKRect rect, bool hover)
    {
        using var line = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.45f,
            StrokeCap = SKStrokeCap.Round,
            Color = PluginTone.ColorFor(canvas, rect, hover ? palette.Primary : palette.Secondary, sub: !hover),
        };
        using var knob = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
            Color = line.Color,
        };
        float cx = rect.MidX;
        float cy = rect.MidY;
        float[] ys = { cy - 4.8f, cy, cy + 4.8f };
        float[] knobs = { cx - 2.4f, cx + 2.6f, cx - 0.6f };
        for (int i = 0; i < ys.Length; i++)
        {
            canvas.DrawLine(cx - 6f, ys[i], cx + 6f, ys[i], line);
            canvas.DrawCircle(knobs[i], ys[i], 1.9f, knob);
        }
    }

    private static void DrawBackIcon(SKCanvas canvas, ThemePalette palette, SKRect rect, bool hover)
    {
        using var line = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.7f,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
            Color = PluginTone.ColorFor(canvas, rect, hover ? palette.Primary : palette.Secondary, sub: !hover),
        };
        float cx = rect.MidX;
        float cy = rect.MidY;
        canvas.DrawLine(cx + 2.2f, cy - 5f, cx - 2.8f, cy, line);
        canvas.DrawLine(cx - 2.8f, cy, cx + 2.2f, cy + 5f, line);
    }

    private static void DrawConfigHeader(
        SKCanvas canvas,
        SKPaint fill,
        SKPaint text,
        ThemePalette palette,
        bool hoverBack,
        bool hoverClose,
        WidgetFrame frame)
    {
        float centerY = PanelLayout.TopPad + PanelLayout.HeaderHeight * 0.5f;
        float baseline = centerY + 4.9f;

        SKRect backRect = PanelLayout.BackButtonRect();
        if (hoverBack)
        {
            fill.Style = SKPaintStyle.Fill;
            fill.Color = palette.CardFillHover;
            canvas.DrawRoundRect(backRect, 8f, 8f, fill);
        }
        DrawBackIcon(canvas, palette, backRect, hoverBack);

        text.TextAlign = SKTextAlign.Left;
        text.Typeface = WidgetKit.Typeface(TextWeight.SemiBold);
        text.TextSize = HeaderTitleSize;
        text.Color = palette.Primary;
        PluginTone.DrawText(canvas, frame.Theme, "实时网速设置", backRect.Right + 8f, baseline, text);

        SKRect closeRect = PanelLayout.CloseButtonRect();
        if (hoverClose)
        {
            fill.Style = SKPaintStyle.Fill;
            fill.Color = palette.CardFillHover;
            canvas.DrawRoundRect(closeRect, 8f, 8f, fill);
        }
        DrawCloseCross(canvas, palette, closeRect, hoverClose, 4.4f);
    }

    private void DrawConfigPanel(
        SKCanvas canvas,
        bool hoverBack,
        bool hoverClose,
        bool hoverSlider,
        bool draggingSlider,
        WidgetFrame frame)
    {
        ThemePalette palette = ThemePalette.Create(frame.Theme, frame.Alpha);
        using var fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        using var border = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
        };
        using var text = new SKPaint
        {
            IsAntialias = true,
            Typeface = WidgetKit.Typeface(TextWeight.Normal),
            TextSize = RowDescriptionSize,
            TextAlign = SKTextAlign.Left,
        };

        DrawConfigHeader(canvas, fill, text, palette, hoverBack, hoverClose, frame);

        SKRect card = PanelLayout.ConfigCardRect();
        fill.Color = palette.CardFill;
        canvas.DrawRoundRect(card, 10f, 10f, fill);
        border.Color = palette.CardStroke;
        canvas.DrawRoundRect(card, 10f, 10f, border);

        RenderTheme sliderTheme = frame.Theme with
        {
            TextColor = frame.Theme.TextColor.WithAlpha(frame.Alpha),
            SubTextColor = frame.Theme.SubTextColor.WithAlpha(frame.Alpha),
        };
        WidthSliderView.Draw(canvas, card, sliderTheme, _config.WidgetWidth, hoverSlider, draggingSlider);
    }

    private static void DrawEmptyState(
        SKCanvas canvas, SKPaint fill, SKPaint text, ThemePalette palette, WidgetFrame frame)
    {
        var card = new SKRect(
            PanelLayout.RowSidePad,
            PanelLayout.ListTop,
            PanelLayout.RowSidePad + PanelLayout.RowWidth,
            PanelLayout.ListTop + PanelLayout.EmptyListHeight);

        fill.Style = SKPaintStyle.Fill;
        fill.Color = palette.CardFill;
        canvas.DrawRoundRect(card, 10f, 10f, fill);

        using var border = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            Color = palette.CardStroke,
        };
        canvas.DrawRoundRect(card, 10f, 10f, border);

        text.TextAlign = SKTextAlign.Center;
        text.Typeface = WidgetKit.Typeface(TextWeight.SemiBold);
        text.TextSize = 13f;
        text.Color = palette.Primary;
        PluginTone.DrawText(canvas, frame.Theme, "未找到可用的网络适配器", card.MidX, card.Top + 32f, text);

        text.Typeface = WidgetKit.Typeface(TextWeight.Normal);
        text.TextSize = 11f;
        text.Color = palette.Secondary;
        PluginTone.DrawText(canvas, frame.Theme, "请检查网络连接后重试", card.MidX, card.Top + 51f, text, sub: true);
        text.TextAlign = SKTextAlign.Left;
    }

    private static void DrawRows(
        SKCanvas canvas,
        SKPaint fill,
        SKPaint line,
        SKPaint text,
        ThemePalette palette,
        NetworkSnapshot snapshot,
        float panelHeight,
        int scrollRow,
        int hoverRow,
        WidgetFrame frame)
    {
        int count = snapshot.Adapters.Length;
        int visible = PanelLayout.VisibleRowCount(panelHeight);
        float listHeight = PanelLayout.VisibleListHeight(count, panelHeight);
        if (visible <= 0 || listHeight <= 0f) return;

        canvas.Save();
        try
        {
            canvas.ClipRect(new SKRect(0f, PanelLayout.ListTop, PanelLayout.Width, PanelLayout.ListTop + listHeight));

            int last = Math.Min(count - 1, scrollRow + visible - 1);
            for (int i = scrollRow; i <= last; i++)
            {
                DrawRow(canvas, fill, line, text, palette, snapshot.Adapters[i], i,
                    i == hoverRow, scrollRow, frame);
            }
        }
        finally
        {
            canvas.Restore();
        }
    }

    private static void DrawRow(
        SKCanvas canvas,
        SKPaint fill,
        SKPaint line,
        SKPaint text,
        ThemePalette palette,
        AdapterSnapshot adapter,
        int index,
        bool hovered,
        int scrollRow,
        WidgetFrame frame)
    {
        SKRect row = PanelLayout.RowRect(index, scrollRow);
        const float radius = 10f;

        fill.Style = SKPaintStyle.Fill;
        fill.Color = hovered ? palette.CardFillHover : palette.CardFill;
        canvas.DrawRoundRect(row, radius, radius, fill);

        line.Style = SKPaintStyle.Stroke;
        line.StrokeWidth = 1f;
        line.Color = hovered ? palette.CardStrokeHover : palette.CardStroke;
        canvas.DrawRoundRect(row, radius, radius, line);

        if (hovered)
        {
            fill.Style = SKPaintStyle.Fill;
            fill.Color = palette.AccentBar;
            canvas.DrawRoundRect(
                new SKRect(row.Left, row.Top + 17f, row.Left + 3.5f, row.Bottom - 17f),
                1.75f, 1.75f, fill);
        }

        float chartLeft = row.Right - PanelLayout.RowInnerPadX - PanelLayout.ChartWidth;
        var chartRect = new SKRect(
            chartLeft,
            row.Top + (PanelLayout.RowHeight - PanelLayout.ChartHeight) * 0.5f,
            chartLeft + PanelLayout.ChartWidth,
            row.Top + (PanelLayout.RowHeight + PanelLayout.ChartHeight) * 0.5f);
        DrawSparkline(canvas, fill, line, chartRect, adapter, palette, frame.Alpha);

        float textLeft = row.Left + PanelLayout.RowInnerPadX;
        float textMaxWidth = chartLeft - PanelLayout.RowTextToChartGap - textLeft;

        text.TextAlign = SKTextAlign.Left;
        text.Typeface = WidgetKit.Typeface(TextWeight.SemiBold);
        text.TextSize = RowNameSize;
        text.Color = palette.Primary;
        string name = GraphicsHelpers.Ellipsize(text, adapter.Name, textMaxWidth);
        PluginTone.DrawText(canvas, frame.Theme, name, textLeft, row.Top + 23f, text);

        text.Typeface = WidgetKit.Typeface(TextWeight.Normal);
        text.TextSize = RowDescriptionSize;
        text.Color = palette.Secondary;
        string description = GraphicsHelpers.Ellipsize(text, adapter.Description, textMaxWidth);
        if (description.Length > 0)
        {
            PluginTone.DrawText(canvas, frame.Theme, description, textLeft, row.Top + 40.5f, text, sub: true);
        }

        float speedBaseline = row.Top + 60f;
        float speedCenterY = row.Top + 56f;
        float x = textLeft;

        GraphicsHelpers.DrawArrow(canvas, fill, x + SpeedArrowWidth * 0.5f, speedCenterY,
            SpeedArrowWidth, SpeedArrowHeight, true, palette.DownColor);
        x += SpeedArrowWidth + 2.5f;

        text.Typeface = WidgetKit.Typeface(TextWeight.Normal);
        text.TextSize = RowSpeedSize;
        text.Color = palette.Secondary;
        PluginTone.DrawText(canvas, frame.Theme, "收", x, speedBaseline, text, sub: true);
        x += text.MeasureText("收") + 3f;

        string receive = SpeedFormatter.Format(adapter.ReceiveBytesPerSecond);
        text.Typeface = WidgetKit.Typeface(TextWeight.SemiBold);
        text.Color = palette.Primary;
        PluginTone.DrawText(canvas, frame.Theme, receive, x, speedBaseline, text);
        x += text.MeasureText(receive) + 11f;

        GraphicsHelpers.DrawArrow(canvas, fill, x + SpeedArrowWidth * 0.5f, speedCenterY,
            SpeedArrowWidth, SpeedArrowHeight, false, palette.UpColor);
        x += SpeedArrowWidth + 2.5f;

        text.Typeface = WidgetKit.Typeface(TextWeight.Normal);
        text.Color = palette.Secondary;
        PluginTone.DrawText(canvas, frame.Theme, "发", x, speedBaseline, text, sub: true);
        x += text.MeasureText("发") + 3f;

        string send = SpeedFormatter.Format(adapter.SendBytesPerSecond);
        text.Typeface = WidgetKit.Typeface(TextWeight.SemiBold);
        text.Color = palette.Primary;
        PluginTone.DrawText(canvas, frame.Theme, send, x, speedBaseline, text);
    }

    private static void DrawSparkline(
        SKCanvas canvas,
        SKPaint fill,
        SKPaint line,
        SKRect box,
        AdapterSnapshot adapter,
        ThemePalette palette,
        byte frameAlpha)
    {
        fill.Style = SKPaintStyle.Fill;
        fill.Color = palette.ChartFill;
        canvas.DrawRoundRect(box, 7f, 7f, fill);

        line.Style = SKPaintStyle.Stroke;
        line.StrokeWidth = 1f;
        line.Color = palette.ChartStroke;
        canvas.DrawRoundRect(box, 7f, 7f, line);

        var plot = new SKRect(
            box.Left + PanelLayout.ChartInnerPad,
            box.Top + PanelLayout.ChartInnerPad,
            box.Right - PanelLayout.ChartInnerPad,
            box.Bottom - PanelLayout.ChartInnerPad);
        if (plot.Width <= 0f || plot.Height <= 0f) return;

        float max = 0f;
        for (int i = 0; i < NetworkSnapshot.HistoryLength; i++)
        {
            if (i < adapter.ReceiveHistory.Length) max = Math.Max(max, adapter.ReceiveHistory[i]);
            if (i < adapter.SendHistory.Length) max = Math.Max(max, adapter.SendHistory[i]);
        }

        line.StrokeWidth = 1f;
        line.Color = palette.ChartBaseline;
        canvas.DrawLine(plot.Left, plot.Bottom, plot.Right, plot.Bottom, line);

        if (max < 0.5f) return;

        using (SKPath? area = BuildSeriesPath(plot, adapter.ReceiveHistory, max, closeToBaseline: true))
        {
            if (area != null)
            {
                fill.Style = SKPaintStyle.Fill;
                fill.Color = new SKColor(
                    palette.DownColor.Red,
                    palette.DownColor.Green,
                    palette.DownColor.Blue,
                    (byte)Math.Clamp((int)Math.Round(frameAlpha * 0.11d), 0, 255));
                canvas.DrawPath(area, fill);
            }
        }

        DrawSeries(canvas, line, plot, adapter.ReceiveHistory, max, palette.DownColor);
        DrawSeries(canvas, line, plot, adapter.SendHistory, max, palette.UpColor);
    }

    private static void DrawSeries(
        SKCanvas canvas, SKPaint line, SKRect plot, float[] history, float max, SKColor color)
    {
        using SKPath? path = BuildSeriesPath(plot, history, max, closeToBaseline: false);
        if (path == null) return;

        line.Style = SKPaintStyle.Stroke;
        line.StrokeWidth = 1.6f;
        line.StrokeCap = SKStrokeCap.Round;
        line.StrokeJoin = SKStrokeJoin.Round;
        line.Color = color;
        canvas.DrawPath(path, line);
    }

    private static SKPath? BuildSeriesPath(SKRect plot, float[] history, float max, bool closeToBaseline)
    {
        const int length = NetworkSnapshot.HistoryLength;
        if (history.Length == 0 || max <= 0f) return null;

        var path = new SKPath();
        float step = plot.Width / (length - 1);
        float plotHeight = plot.Height;

        float ValueAt(int i)
        {
            if (i >= history.Length) return 0f;
            float normalized = Math.Clamp(history[i] / max, 0f, 1f);
            return plot.Bottom - normalized * plotHeight;
        }

        if (closeToBaseline) path.MoveTo(plot.Left, plot.Bottom);

        for (int i = 0; i < length; i++)
        {
            float x = plot.Left + step * i;
            float y = ValueAt(i);
            if (i == 0 && !closeToBaseline) path.MoveTo(x, y);
            else path.LineTo(x, y);
        }

        if (closeToBaseline)
        {
            path.LineTo(plot.Right, plot.Bottom);
            path.Close();
        }

        return path;
    }

    private static void DrawFooter(
        SKCanvas canvas,
        SKPaint text,
        ThemePalette palette,
        int count,
        int maxScroll,
        float panelHeight,
        WidgetFrame frame)
    {
        float baseline = PanelLayout.FooterTop(panelHeight) + 12.5f;
        string left = maxScroll > 0
            ? $"每秒自动刷新 · 共 {count} 个 · 滚轮查看更多"
            : $"每秒自动刷新 · 共 {count} 个适配器";

        text.Typeface = WidgetKit.Typeface(TextWeight.Normal);
        text.TextSize = FooterSize;
        text.Color = palette.Secondary;

        text.TextAlign = SKTextAlign.Left;
        PluginTone.DrawText(canvas, frame.Theme, left, PanelLayout.RowSidePad, baseline, text, sub: true);

        text.TextAlign = SKTextAlign.Right;
        PluginTone.DrawText(canvas, frame.Theme, "趋势 · 最近 30 秒", PanelLayout.Width - PanelLayout.RowSidePad,
            baseline, text, sub: true);
        text.TextAlign = SKTextAlign.Left;
    }

    private static void DrawScrollbar(
        SKCanvas canvas,
        SKPaint fill,
        ThemePalette palette,
        int count,
        float panelHeight,
        int scrollRow,
        byte frameAlpha)
    {
        int maxScroll = PanelLayout.MaxScrollRow(count, panelHeight);
        if (maxScroll <= 0) return;

        float listHeight = PanelLayout.VisibleListHeight(count, panelHeight);
        float totalListHeight = PanelLayout.ListHeight(count);
        if (listHeight <= 0f || totalListHeight <= listHeight) return;

        float x = PanelLayout.Width - 7f;
        float trackTop = PanelLayout.ListTop;
        fill.Style = SKPaintStyle.Fill;
        fill.Color = palette.Primary.WithAlpha((byte)Math.Clamp((int)Math.Round(frameAlpha * 0.10d), 0, 255));
        canvas.DrawRoundRect(
            new SKRect(x, trackTop, x + PanelLayout.ScrollbarWidth, trackTop + listHeight),
            PanelLayout.ScrollbarWidth * 0.5f, PanelLayout.ScrollbarWidth * 0.5f, fill);

        float thumbHeight = Math.Max(24f, listHeight * listHeight / totalListHeight);
        float travel = Math.Max(1f, listHeight - thumbHeight);
        float progress = Math.Clamp(scrollRow / (float)maxScroll, 0f, 1f);
        float thumbTop = trackTop + travel * progress;

        fill.Color = palette.Secondary.WithAlpha((byte)Math.Clamp((int)Math.Round(frameAlpha * 0.55d), 0, 255));
        canvas.DrawRoundRect(
            new SKRect(x, thumbTop, x + PanelLayout.ScrollbarWidth, thumbTop + thumbHeight),
            PanelLayout.ScrollbarWidth * 0.5f, PanelLayout.ScrollbarWidth * 0.5f, fill);
    }
}
