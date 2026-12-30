using NotchPeninsula.Plugins;
using SkiaSharp;

namespace NetworkSpeedMonitor;

internal static class GraphicsHelpers
{
    /// <summary>Draws a small filled arrow. Color adapts to the pixels under it via PluginTone.</summary>
    public static void DrawArrow(
        SKCanvas canvas,
        SKPaint fillPaint,
        float centerX,
        float centerY,
        float width,
        float height,
        bool down,
        SKColor preferredColor)
    {
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        var area = new SKRect(centerX - halfW, centerY - halfH, centerX + halfW, centerY + halfH);
        SKColor color = PluginTone.AccentColor(canvas, area, preferredColor);

        using var path = new SKPath();
        if (down)
        {
            path.MoveTo(centerX - halfW, centerY - height * 0.40f);
            path.LineTo(centerX + halfW, centerY - height * 0.40f);
            path.LineTo(centerX, centerY + height * 0.50f);
        }
        else
        {
            path.MoveTo(centerX, centerY - height * 0.50f);
            path.LineTo(centerX + halfW, centerY + height * 0.40f);
            path.LineTo(centerX - halfW, centerY + height * 0.40f);
        }

        path.Close();
        fillPaint.Style = SKPaintStyle.Fill;
        fillPaint.Color = color;
        canvas.DrawPath(path, fillPaint);
    }

    /// <summary>Truncates text with an ellipsis using the exact paint that will draw it.</summary>
    public static string Ellipsize(SKPaint paint, string? text, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 0f) return string.Empty;
        if (paint.MeasureText(text) <= maxWidth) return text;

        const string ellipsis = "…";
        if (paint.MeasureText(ellipsis) > maxWidth) return string.Empty;

        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int mid = (low + high + 1) / 2;
            string candidate = text.Substring(0, mid);
            if (paint.MeasureText(candidate) + paint.MeasureText(ellipsis) <= maxWidth)
                low = mid;
            else
                high = mid - 1;
        }

        if (low > 0 && char.IsHighSurrogate(text[low - 1])) low--;
        string prefix = low > 0 ? text.Substring(0, low).TrimEnd() : string.Empty;
        return prefix + ellipsis;
    }
}
