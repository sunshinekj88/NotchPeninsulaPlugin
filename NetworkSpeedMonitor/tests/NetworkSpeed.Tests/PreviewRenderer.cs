using NotchPeninsula.Plugins;
using SkiaSharp;
using NetworkSpeedMonitor;

namespace NetworkSpeed.Tests;

internal static class PreviewRenderer
{
    private const int RenderScale = 2;
    private const float Margin = 18f;

    internal static RenderTheme DarkTheme => new(
        new SKColor(255, 255, 255),
        new SKColor(166, 173, 186),
        new SKColor(10, 11, 14),
        1f,
        18f);

    internal static RenderTheme LightTheme => new(
        new SKColor(24, 26, 31),
        new SKColor(98, 105, 118),
        new SKColor(255, 255, 255),
        1f,
        18f);

    public static void RenderAll(string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);

        NetworkSnapshot demo = BuildDemoSnapshot();
        RenderPanel(demo, DarkTheme, Path.Combine(outputDirectory, "panel-dark.png"), 0);
        RenderPanel(demo, LightTheme, Path.Combine(outputDirectory, "panel-light.png"), 0);
        RenderPanel(demo, DarkTheme, Path.Combine(outputDirectory, "config-page-dark.png"), -1, showConfig: true);
        RenderPanel(demo, LightTheme, Path.Combine(outputDirectory, "config-page-light.png"), -1, showConfig: true);
        RenderWidget(demo, DarkTheme, Path.Combine(outputDirectory, "widget-dark.png"));
        RenderWidget(demo, LightTheme, Path.Combine(outputDirectory, "widget-light.png"));
        RenderWidget(BuildExtremeSnapshot(), DarkTheme, Path.Combine(outputDirectory, "widget-clipped-dark.png"));

        NetworkSnapshot overflow = BuildOverflowSnapshot();
        RenderPanel(overflow, DarkTheme, Path.Combine(outputDirectory, "panel-overflow-dark.png"), 2);
        RenderPanel(overflow, LightTheme, Path.Combine(outputDirectory, "panel-overflow-light.png"), 2);
    }

    internal static NetworkSnapshot BuildDemoSnapshot()
    {
        float[] receive = Pattern(
            0.72f, 0.88f, 1.05f, 0.92f, 1.24f, 1.52f, 1.34f, 1.08f, 0.96f, 1.15f,
            1.42f, 1.72f, 1.55f, 1.28f, 1.02f, 0.84f, 0.93f, 1.10f, 1.36f, 1.61f,
            1.78f, 1.48f, 1.22f, 1.04f, 0.94f, 1.08f, 1.31f, 1.54f, 1.36f, 1.18f,
            1.44f);
        float[] send = Pattern(
            0.10f, 0.12f, 0.18f, 0.16f, 0.22f, 0.31f, 0.27f, 0.20f, 0.15f, 0.19f,
            0.24f, 0.35f, 0.29f, 0.22f, 0.17f, 0.13f, 0.16f, 0.21f, 0.28f, 0.33f,
            0.30f, 0.24f, 0.19f, 0.15f, 0.14f, 0.18f, 0.23f, 0.29f, 0.25f, 0.21f,
            0.26f);
        const float mb = 1024f * 1024f;
        for (int i = 0; i < receive.Length; i++)
        {
            receive[i] *= mb;
            send[i] *= mb;
        }

        var adapters = new[]
        {
            MakeAdapter(0x0001,
                "WLAN 2", "Intel(R) Wi-Fi 6E AX210 160MHz", true, receive, send),
            MakeAdapter(0x0002,
                "以太网 2", "Xbox Wireless Adapter for Windows", true, Zero(), Zero()),
            MakeAdapter(0x0003,
                "vEthernet (Default Switch)", "Hyper-V Virtual Ethernet Adapter", false, Zero(), Zero()),
        };

        return BuildSnapshot(adapters);
    }

    internal static NetworkSnapshot BuildOverflowSnapshot()
    {
        NetworkSnapshot demo = BuildDemoSnapshot();
        float[] smallReceive = Pattern(0.02f, 0.03f, 0.02f, 0.04f, 0.02f);
        float[] smallSend = Pattern(0.006f, 0.004f, 0.007f, 0.005f, 0.008f);
        for (int i = 0; i < smallReceive.Length; i++)
        {
            smallReceive[i] *= 1024f * 1024f;
            smallSend[i] *= 1024f * 1024f;
        }

        var adapters = new List<AdapterSnapshot>(demo.Adapters)
        {
            MakeAdapter(0x0004,
                "以太网", "Intel(R) Ethernet Connection (2) I219-V", true, Zero(), Zero()),
            MakeAdapter(0x0005,
                "蓝牙网络连接 2", "Bluetooth Device (Personal Area Network) #2", true, Zero(), Zero()),
            MakeAdapter(0x0006,
                "nekodrop", "TAP-Windows Adapter V9 #2", true, smallReceive, smallSend),
            MakeAdapter(0x0007,
                "WireGuard Tunnel", "WireGuard Virtual Network Adapter", false, Zero(), Zero()),
        };

        return BuildSnapshot(adapters.ToArray());
    }

    internal static NetworkSnapshot BuildExtremeSnapshot()
    {
        const float extremeRate = 999.9f * 1024f * 1024f;
        var receive = new float[NetworkSnapshot.HistoryLength];
        var send = new float[NetworkSnapshot.HistoryLength];
        Array.Fill(receive, extremeRate);
        Array.Fill(send, extremeRate);
        var adapter = new AdapterSnapshot(
            0xEEEE, "WLAN 2", "Intel(R) Wi-Fi 6E AX210 160MHz", true,
            extremeRate, extremeRate, receive, send);
        return new NetworkSnapshot(new[] { adapter }, extremeRate, extremeRate);
    }

    private static NetworkSnapshot BuildSnapshot(AdapterSnapshot[] adapters)
    {
        double receive = 0d;
        double send = 0d;
        foreach (AdapterSnapshot adapter in adapters)
        {
            receive += adapter.ReceiveBytesPerSecond;
            send += adapter.SendBytesPerSecond;
        }
        return new NetworkSnapshot(adapters, receive, send);
    }

    private static AdapterSnapshot MakeAdapter(
        ulong key, string name, string description, bool hardware, float[] receive, float[] send)
    {
        return new AdapterSnapshot(
            key, name, description, hardware,
            receive.Length > 0 ? receive[^1] : 0f,
            send.Length > 0 ? send[^1] : 0f,
            receive, send);
    }

    private static float[] Zero()
    {
        var values = new float[NetworkSnapshot.HistoryLength];
        return values;
    }

    private static float[] Pattern(params float[] suffix)
    {
        var values = new float[NetworkSnapshot.HistoryLength];
        int start = values.Length - suffix.Length;
        if (start < 0) start = 0;
        for (int i = 0; i < suffix.Length && start + i < values.Length; i++)
            values[start + i] = suffix[i];
        return values;
    }

    private static void RenderPanel(
        NetworkSnapshot snapshot, RenderTheme theme, string path, int hoverRow, bool showConfig = false)
    {
        int count = snapshot.Adapters.Length;
        float panelWidth = PanelLayout.Width;
        var source = new TestSource { Current = snapshot };
        var config = new InMemoryWidgetConfig(WidgetConfig.DefaultWidgetWidth);
        var page = new NetworkSpeedDetailPage(source, () => { }, config, () => { });
        if (showConfig) page.OnAction("config", 0f, 0f);
        float panelHeight = page.MeasureHeight();
        int bitmapWidth = (int)Math.Ceiling((panelWidth + Margin * 2f) * RenderScale);
        int bitmapHeight = (int)Math.Ceiling((panelHeight + Margin * 2f) * RenderScale);

        using var bitmap = new SKBitmap(bitmapWidth, bitmapHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        bool dark = IsDark(theme);
        canvas.Clear(dark ? new SKColor(15, 17, 22) : new SKColor(228, 231, 237));

        if (!showConfig && hoverRow >= 0)
        {
            float y = PanelLayout.ListTop
                      + (hoverRow - page.ScrollRow) * (PanelLayout.RowHeight + PanelLayout.RowGap)
                      + PanelLayout.RowHeight * 0.5f;
            page.OnMouseMove(PanelLayout.RowSidePad + 30f, y);
        }

        canvas.Save();
        try
        {
            canvas.Scale(RenderScale);
            canvas.Translate(Margin, Margin);
            using (var backdrop = new SKPaint { IsAntialias = true })
            {
                backdrop.Shader = SKShader.CreateLinearGradient(
                    new SKPoint(0f, 0f),
                    new SKPoint(panelWidth, panelHeight),
                    dark ? new[] { new SKColor(27, 30, 38), new SKColor(13, 15, 19) }
                         : new[] { new SKColor(255, 255, 255), new SKColor(235, 238, 244) },
                    null,
                    SKShaderTileMode.Clamp);
                canvas.DrawRoundRect(new SKRect(0f, 0f, panelWidth, panelHeight), 24f, 24f, backdrop);

                backdrop.Shader = null;
                backdrop.Style = SKPaintStyle.Stroke;
                backdrop.StrokeWidth = 1f;
                backdrop.Color = dark ? new SKColor(255, 255, 255, 22) : new SKColor(0, 0, 0, 28);
                canvas.DrawRoundRect(new SKRect(0.5f, 0.5f, panelWidth - 0.5f, panelHeight - 0.5f), 24f, 24f, backdrop);
            }

            var frame = new WidgetFrame(theme, 255, 0f, null, false);
            page.Draw(canvas, new SKRect(0f, 0f, panelWidth, panelHeight), frame);
        }
        finally
        {
            canvas.Restore();
        }

        SavePng(bitmap, path);
        Console.WriteLine("  preview: " + path);
    }

    private static void RenderWidget(NetworkSnapshot snapshot, RenderTheme theme, string path)
    {
        var source = new TestSource { Current = snapshot };
        var host = new PreviewHost();
        var widget = new NetworkSpeedWidget(source, host, new InMemoryWidgetConfig(WidgetConfig.DefaultWidgetWidth));
        Box? layout = widget.Layout(34f);
        float slotWidth = WidgetKit.Measure(layout, WidgetKit.AutoPadX);
        float pillWidth = slotWidth + 32f;
        const float pillHeight = 36f;
        int bitmapWidth = (int)Math.Ceiling((pillWidth + Margin * 2f) * RenderScale);
        int bitmapHeight = (int)Math.Ceiling((pillHeight + Margin * 2f) * RenderScale);

        using var bitmap = new SKBitmap(bitmapWidth, bitmapHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        bool dark = IsDark(theme);
        canvas.Clear(dark ? new SKColor(15, 17, 22) : new SKColor(228, 231, 237));

        canvas.Save();
        try
        {
            canvas.Scale(RenderScale);
            canvas.Translate(Margin, Margin);
            using var backdrop = new SKPaint { IsAntialias = true };
            backdrop.Shader = SKShader.CreateLinearGradient(
                new SKPoint(0f, 0f),
                new SKPoint(pillWidth, 0f),
                dark ? new[] { new SKColor(28, 31, 40), new SKColor(9, 10, 13) }
                     : new[] { new SKColor(255, 255, 255), new SKColor(236, 239, 245) },
                null,
                SKShaderTileMode.Clamp);
            canvas.DrawRoundRect(new SKRect(0f, 0f, pillWidth, pillHeight), pillHeight * 0.5f, pillHeight * 0.5f, backdrop);
            backdrop.Shader = null;
            backdrop.Style = SKPaintStyle.Stroke;
            backdrop.StrokeWidth = 1f;
            backdrop.Color = dark ? new SKColor(255, 255, 255, 24) : new SKColor(0, 0, 0, 30);
            canvas.DrawRoundRect(new SKRect(0.5f, 0.5f, pillWidth - 0.5f, pillHeight - 0.5f),
                pillHeight * 0.5f, pillHeight * 0.5f, backdrop);

            var widgetRect = new SKRect(16f, 1f, 16f + slotWidth, 35f);
            widget.Draw(canvas, widgetRect, new WidgetFrame(theme, 255, 0f, null, false));
        }
        finally
        {
            canvas.Restore();
        }

        SavePng(bitmap, path);
        Console.WriteLine("  preview: " + path);
    }

    private static void SavePng(SKBitmap bitmap, string path)
    {
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("Could not encode preview " + path);
        using FileStream stream = File.Create(path);
        data.SaveTo(stream);
    }

    private static bool IsDark(RenderTheme theme)
    {
        float luminance = (0.2126f * theme.TextColor.Red + 0.7152f * theme.TextColor.Green
                           + 0.0722f * theme.TextColor.Blue) / 255f;
        return luminance >= 0.5f;
    }
}
