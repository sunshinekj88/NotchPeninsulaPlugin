using NotchPeninsula.Plugins;
using SkiaSharp;

namespace NetworkSpeedMonitor;

/// <summary>Theme-aware colors. Text still goes through PluginTone for per-element contrast.</summary>
internal readonly struct ThemePalette
{
    private ThemePalette(
        bool isLight,
        SKColor down,
        SKColor up,
        SKColor primary,
        SKColor secondary,
        SKColor cardFill,
        SKColor cardFillHover,
        SKColor cardStroke,
        SKColor cardStrokeHover,
        SKColor accentBar,
        SKColor chartFill,
        SKColor chartStroke,
        SKColor chartBaseline)
    {
        IsLight = isLight;
        DownColor = down;
        UpColor = up;
        Primary = primary;
        Secondary = secondary;
        CardFill = cardFill;
        CardFillHover = cardFillHover;
        CardStroke = cardStroke;
        CardStrokeHover = cardStrokeHover;
        AccentBar = accentBar;
        ChartFill = chartFill;
        ChartStroke = chartStroke;
        ChartBaseline = chartBaseline;
    }

    public bool IsLight { get; }
    public SKColor DownColor { get; }
    public SKColor UpColor { get; }
    public SKColor Primary { get; }
    public SKColor Secondary { get; }
    public SKColor CardFill { get; }
    public SKColor CardFillHover { get; }
    public SKColor CardStroke { get; }
    public SKColor CardStrokeHover { get; }
    public SKColor AccentBar { get; }
    public SKColor ChartFill { get; }
    public SKColor ChartStroke { get; }
    public SKColor ChartBaseline { get; }

    public static ThemePalette Create(RenderTheme theme, byte frameAlpha)
    {
        float luminance = (0.2126f * theme.TextColor.Red + 0.7152f * theme.TextColor.Green
                           + 0.0722f * theme.TextColor.Blue) / 255f;
        bool light = luminance < 0.52f;

        static byte A(byte baseAlpha, byte alpha)
            => (byte)Math.Clamp((int)Math.Round(baseAlpha * alpha / 255d), 0, 255);

        SKColor Tint(byte baseAlpha) => new(theme.TextColor.Red, theme.TextColor.Green,
            theme.TextColor.Blue, A(baseAlpha, frameAlpha));

        SKColor down = light ? new SKColor(21, 128, 61) : new SKColor(48, 209, 88);
        SKColor up = light ? new SKColor(3, 105, 161) : new SKColor(90, 200, 250);
        SKColor primary = theme.TextColor.WithAlpha(frameAlpha);
        SKColor secondary = theme.SubTextColor.WithAlpha(frameAlpha);

        SKColor cardFill = Tint((byte)(light ? 9 : 12));
        SKColor cardFillHover = Tint((byte)(light ? 16 : 21));
        SKColor cardStroke = Tint((byte)(light ? 26 : 31));
        SKColor cardStrokeHover = Tint((byte)(light ? 48 : 62));
        SKColor accentBar = up.WithAlpha(A(235, frameAlpha));
        SKColor chartFill = light
            ? new SKColor(255, 255, 255, A(150, frameAlpha))
            : new SKColor(0, 0, 0, A(92, frameAlpha));
        SKColor chartStroke = down.WithAlpha(A(150, frameAlpha));
        SKColor chartBaseline = Tint(32);

        return new ThemePalette(
            light, down.WithAlpha(frameAlpha), up.WithAlpha(frameAlpha),
            primary, secondary, cardFill, cardFillHover, cardStroke, cardStrokeHover,
            accentBar, chartFill, chartStroke, chartBaseline);
    }
}
