using System.Globalization;
using NotchPeninsula.Plugins;
using SkiaSharp;

namespace NetworkSpeedMonitor;

/// <summary>
/// Shared width-slider drawing and mapping. Used by both the self-drawn settings page
/// (NpsSettingsHub) and the configuration sub-page inside the expanded panel.
/// Coordinates are relative to the supplied bounds' top-left corner.
/// </summary>
internal static class WidthSliderView
{
    public const float PreferredHeight = 148f;
    public const float SidePadding = 16f;
    public const float KnobRadius = 7f;
    public const float KnobRadiusHover = 8f;
    public const float KnobRadiusDrag = 9f;
    public const float TrackHeight = 5f;
    public const float TrackTopOffset = 80f;
    public const float HitPaddingX = 12f;
    public const float HitPaddingY = 18f;

    private const float LabelBaseline = 26f;
    private const float DescriptionBaseline = 47f;
    private const float RangeBaseline = 111f;
    private const float HintBaseline = 135f;
    private const float LabelFontSize = 14f;
    private const float DescriptionFontSize = 11.5f;
    private const float SmallFontSize = 10.5f;

    public static SKRect TrackRect(SKRect bounds)
    {
        float left = bounds.Left + SidePadding;
        float right = Math.Max(left, bounds.Right - SidePadding);
        return new SKRect(left, bounds.Top + TrackTopOffset, right, bounds.Top + TrackTopOffset + TrackHeight);
    }

    public static SKRect HitRect(SKRect bounds)
    {
        SKRect track = TrackRect(bounds);
        return new SKRect(
            track.Left - HitPaddingX,
            track.Top - HitPaddingY,
            track.Right + HitPaddingX,
            track.Bottom + HitPaddingY);
    }

    public static float WidthFromX(float x, SKRect bounds)
    {
        SKRect track = TrackRect(bounds);
        if (track.Width <= 0f) return WidgetConfig.DefaultWidgetWidth;
        float t = Math.Clamp((x - track.Left) / track.Width, 0f, 1f);
        float raw = WidgetConfig.MinWidgetWidth + t * (WidgetConfig.MaxWidgetWidth - WidgetConfig.MinWidgetWidth);
        return WidgetConfig.NormalizeWidth(raw);
    }

    public static float XForWidth(float widgetWidth, SKRect bounds)
    {
        SKRect track = TrackRect(bounds);
        float width = WidgetConfig.NormalizeWidth(widgetWidth);
        float t = (width - WidgetConfig.MinWidgetWidth) / (WidgetConfig.MaxWidgetWidth - WidgetConfig.MinWidgetWidth);
        return track.Left + Math.Clamp(t, 0f, 1f) * track.Width;
    }

    public static void Draw(
        SKCanvas canvas,
        SKRect bounds,
        RenderTheme theme,
        float widgetWidth,
        bool hovered,
        bool dragging)
    {
        float width = WidgetConfig.NormalizeWidth(widgetWidth);
        float luminance = (0.2126f * theme.TextColor.Red + 0.7152f * theme.TextColor.Green
                           + 0.0722f * theme.TextColor.Blue) / 255f;
        bool light = luminance < 0.52f;
        SKColor primary = theme.TextColor;
        SKColor secondary = theme.SubTextColor;
        SKColor accent = light ? new SKColor(29, 78, 216) : new SKColor(90, 200, 250);
        SKColor trackColor = primary.WithAlpha((byte)(light ? 40 : 46));
        SKColor knobInner = light ? SKColors.White : new SKColor(18, 20, 26);

        using var text = new SKPaint
        {
            IsAntialias = true,
            Typeface = WidgetKit.Typeface(TextWeight.Normal),
            TextSize = LabelFontSize,
            TextAlign = SKTextAlign.Left,
            Color = primary,
        };
        using var shape = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };

        // Title + current value.
        text.Typeface = WidgetKit.Typeface(TextWeight.SemiBold);
        text.TextSize = LabelFontSize;
        text.TextAlign = SKTextAlign.Left;
        text.Color = primary;
        canvas.DrawText("收起态总宽度", bounds.Left + SidePadding, bounds.Top + LabelBaseline, text);

        text.TextAlign = SKTextAlign.Right;
        text.Color = accent;
        canvas.DrawText(
            width.ToString("0", CultureInfo.InvariantCulture) + " px",
            bounds.Right - SidePadding,
            bounds.Top + LabelBaseline,
            text);

        // Description.
        text.Typeface = WidgetKit.Typeface(TextWeight.Normal);
        text.TextSize = DescriptionFontSize;
        text.TextAlign = SKTextAlign.Left;
        text.Color = secondary;
        canvas.DrawText("拖动滑块调整；数字与单位超出列宽时会被裁剪隐藏。",
            bounds.Left + SidePadding, bounds.Top + DescriptionBaseline, text);

        // Track and filled part.
        SKRect track = TrackRect(bounds);
        float radius = TrackHeight * 0.5f;
        shape.Style = SKPaintStyle.Fill;
        shape.Color = trackColor;
        canvas.DrawRoundRect(track, radius, radius, shape);

        float centerX = Math.Clamp(XForWidth(width, bounds), track.Left, track.Right);
        if (centerX > track.Left)
        {
            shape.Color = accent;
            canvas.DrawRoundRect(
                new SKRect(track.Left, track.Top, centerX, track.Bottom), radius, radius, shape);
        }

        // Knob.
        float knobRadius = dragging ? KnobRadiusDrag : (hovered ? KnobRadiusHover : KnobRadius);
        float centerY = track.MidY;
        shape.Color = accent;
        canvas.DrawCircle(centerX, centerY, knobRadius, shape);
        shape.Color = knobInner;
        canvas.DrawCircle(centerX, centerY, Math.Max(1.5f, knobRadius - 2.8f), shape);

        // Range labels.
        text.Typeface = WidgetKit.Typeface(TextWeight.Normal);
        text.TextSize = SmallFontSize;
        text.TextAlign = SKTextAlign.Left;
        text.Color = secondary;
        canvas.DrawText(
            WidgetConfig.MinWidgetWidth.ToString("0", CultureInfo.InvariantCulture) + " px",
            bounds.Left + SidePadding, bounds.Top + RangeBaseline, text);

        text.TextAlign = SKTextAlign.Right;
        canvas.DrawText(
            WidgetConfig.MaxWidgetWidth.ToString("0", CultureInfo.InvariantCulture) + " px",
            bounds.Right - SidePadding, bounds.Top + RangeBaseline, text);

        // Persistence hint.
        text.TextAlign = SKTextAlign.Left;
        canvas.DrawText("拖动即时保存到 config.json，无需重启",
            bounds.Left + SidePadding, bounds.Top + HintBaseline, text);
    }
}
