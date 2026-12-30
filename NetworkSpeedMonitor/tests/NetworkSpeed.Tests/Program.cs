using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using NotchPeninsula.Plugins;
using SkiaSharp;
using NetworkSpeedMonitor;

namespace NetworkSpeed.Tests;

internal static class Program
{
    private static int _passed;
    private static int _failed;

    public static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        AssemblyLoadContext.Default.Resolving += ResolveFromOutputDirectory;

        bool runReal = args.Contains("--real", StringComparer.OrdinalIgnoreCase);
        bool render = args.Contains("--render", StringComparer.OrdinalIgnoreCase);

        Run("SpeedFormatter units and boundaries", TestSpeedFormatter);
        Run("NetworkAdapterFilter visibility", TestAdapterFilter);
        Run("NetworkAdapterFilter stable ordering", TestAdapterOrdering);
        Run("Monitor rates, history and totals", TestMonitorRatesAndHistory);
        Run("Monitor elapsed time and counter reset", TestMonitorElapsedAndReset);
        Run("Monitor adapter add/remove and reader failure", TestMonitorMembershipAndErrors);
        Run("Panel layout, hit testing and wheel", TestPanelLayoutAndInteractions);
        Run("Width slider mapping and shared geometry", TestWidthSliderGeometry);
        Run("Widget config defaults, parsing and hot reload", TestWidgetConfig);
        Run("Widget fixed width and clipping invariants", TestFixedWidthWidget);
        Run("Widget layout and drawing smoke", TestWidgetSmoke);
        Run("Plugin entry, timer, settings slider, config page, expand and close", TestPluginIntegration);

        if (runReal) Run("Real Windows interface table and live 1s sample", TestRealWindows);
        if (render) Run("Render PNG previews", TestRenderPreviews);

        Console.WriteLine();
        Console.WriteLine($"Tests: {_passed} passed, {_failed} failed");
        return _failed == 0 ? 0 : 1;
    }

    private static Assembly? ResolveFromOutputDirectory(AssemblyLoadContext context, AssemblyName name)
    {
        string candidate = Path.Combine(AppContext.BaseDirectory, name.Name + ".dll");
        return File.Exists(candidate) ? context.LoadFromAssemblyPath(candidate) : null;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            _passed++;
            Console.WriteLine("[PASS] " + name);
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine("[FAIL] " + name + ": " + ex.Message);
            Console.WriteLine(ex.StackTrace);
        }
    }

    // ---------------------------------------------------------------- formatter

    private static void TestSpeedFormatter()
    {
        AssertEqual("0 B/s", SpeedFormatter.Format(0d));
        AssertEqual("0 B/s", SpeedFormatter.Format(-10d));
        AssertEqual("0 B/s", SpeedFormatter.Format(double.NaN));
        AssertEqual("0 B/s", SpeedFormatter.Format(double.PositiveInfinity));
        AssertEqual("512 B/s", SpeedFormatter.Format(512d));
        AssertEqual("1023 B/s", SpeedFormatter.Format(1023.4d));
        AssertEqual("1 KB/s", SpeedFormatter.Format(1023.5d));
        AssertEqual("1 KB/s", SpeedFormatter.Format(1024d));
        AssertEqual("1.5 KB/s", SpeedFormatter.Format(1536d));
        AssertEqual("1023 KB/s", SpeedFormatter.Format(1023d * 1024d));
        AssertEqual("1 MB/s", SpeedFormatter.Format(1023.96d * 1024d));
        AssertEqual("1 MB/s", SpeedFormatter.Format(1024d * 1024d));
        AssertEqual("23.4 MB/s", SpeedFormatter.Format(23.4d * 1024d * 1024d));
        AssertEqual("1 GB/s", SpeedFormatter.Format(1024d * 1024d * 1024d));
        AssertEqual("1 TB/s", SpeedFormatter.Format(1024d * 1024d * 1024d * 1024d));
        AssertEqual("10 KB/s", SpeedFormatter.Format(10d * 1024d));
    }

    // ---------------------------------------------------------------- filter

    private static RawInterface Raw(
        ulong key,
        string name,
        string description,
        uint type = 6,
        uint tunnel = 0,
        byte flags = 0x05,
        uint oper = 1,
        uint admin = 1,
        ulong inOctets = 1000,
        ulong outOctets = 2000)
        => new(key, (uint)key, name, description, type, tunnel, flags, oper, admin, inOctets, outOctets);

    private static void TestAdapterFilter()
    {
        var rows = new List<RawInterface>
        {
            Raw(1, "WLAN 2", "Intel(R) Wi-Fi 6E AX210 160MHz", type: 71, flags: 0x05),
            Raw(2, "以太网 2", "Xbox Wireless Adapter for Windows", flags: 0x05),
            Raw(3, "vEthernet (Default Switch)", "Hyper-V Virtual Ethernet Adapter", flags: 0x00),
            Raw(4, "vSwitch (Default Switch)", "Hyper-V Virtual Switch Extension Adapter", flags: 0x00),
            Raw(5, "WLAN 2-WFP Native MAC Layer LightWeight Filter-0000",
                "Intel(R) Wi-Fi 6E AX210 160MHz-WFP Native MAC Layer LightWeight Filter-0000", type: 71, flags: 0x02),
            Raw(6, "本地连接* 8", "WAN Miniport (IP)"),
            Raw(7, "以太网", "Intel(R) Ethernet Connection (2) I219-V", oper: 2),
            Raw(8, "Loopback Pseudo-Interface 1", "Software Loopback Interface 1", type: 24),
            Raw(9, "Teredo", "Teredo Tunneling Pseudo-Interface", type: 131, tunnel: 1),
            Raw(10, "以太网(内核调试器)", "Microsoft Kernel Debug Network Adapter"),
            Raw(11, "Npcap Loopback Adapter", "Npcap Loopback Adapter"),
            Raw(12, "隐藏的调度器", "Some QoS Packet Scheduler-0000", flags: 0x00),
            Raw(13, "另一条 WLAN 描述过滤层", "Intel(R) Wi-Fi 6E AX210 160MHz", type: 71, flags: 0x00),
            Raw(14, "", "No friendly name"),
            // A duplicate row with the only hardware entry's key must collapse into one adapter.
            Raw(1, "WLAN 2 WFP duplicate", "Intel(R) Wi-Fi 6E AX210 160MHz-WFP Native MAC Layer", type: 71, flags: 0x02),
        };

        List<RawInterface> visible = NetworkAdapterFilter.Prepare(rows);
        AssertEqual(4, visible.Count, "visible adapter count (hidden + duplicate rows must be removed)");
        AssertEqual("WLAN 2", visible[0].Name);
        AssertEqual("以太网 2", visible[1].Name);
        AssertEqual("vEthernet (Default Switch)", visible[2].Name);
        AssertEqual("另一条 WLAN 描述过滤层", visible[3].Name);

        AssertTrue(!NetworkAdapterFilter.IsVisible(Raw(20, "WAN", "WAN Miniport (PPPOE)", type: 23)));
        AssertTrue(NetworkAdapterFilter.IsVisible(Raw(21, "PPP", "Broadband PPPoE", type: 23, tunnel: 0)),
            "a real point-to-point WAN adapter is not confused with a WAN Miniport");
        AssertTrue(NetworkAdapterFilter.IsVisible(Raw(22, "TAP", "TAP-Windows Adapter V9 #2", type: 53, flags: 0x00)));
    }

    private static void TestAdapterOrdering()
    {
        var rows = new[]
        {
            Raw(30, "AAA Virtual", "virtual", flags: 0x00),
            Raw(31, "Zeta", "physical z", flags: 0x01),
            Raw(32, "Beta", "physical b", flags: 0x01),
            Raw(33, "vEthernet (Default Switch)", "virtual e", flags: 0x00),
        };

        List<RawInterface> visible = NetworkAdapterFilter.Prepare(rows);
        AssertEqual("Beta,Zeta,AAA Virtual,vEthernet (Default Switch)",
            string.Join(",", visible.Select(r => r.Name)));
    }

    // ---------------------------------------------------------------- monitor

    private static void TestMonitorRatesAndHistory()
    {
        long hz = Stopwatch.Frequency;
        long clock = 100 * hz;
        var rows = new List<RawInterface>
        {
            Raw(1, "A", "Alpha", inOctets: 1000, outOctets: 2000),
            Raw(2, "B", "Bravo", inOctets: 500, outOctets: 0),
            Raw(3, "Hidden", "WAN Miniport (IP)", flags: 0x00, inOctets: 999_999, outOctets: 999_999),
        };
        var monitor = new NetworkSpeedSampler(() => rows, () => clock);

        NetworkSnapshot baseline = monitor.Sample();
        AssertEqual(2, baseline.Adapters.Length);
        AssertClose(0d, baseline.ReceiveBytesPerSecond, 0.001);
        AssertClose(0d, baseline.SendBytesPerSecond, 0.001);
        AssertEqual("A", baseline.Adapters[0].Name);
        AssertEqual("B", baseline.Adapters[1].Name);
        AssertClose(0d, baseline.Adapters[0].ReceiveHistory[^1], 0.001);
        AssertEqual(NetworkSnapshot.HistoryLength, baseline.Adapters[0].ReceiveHistory.Length);

        clock += hz;
        rows[0] = rows[0] with { InOctets = 1000 + 2048, OutOctets = 2000 + 1024 };
        rows[1] = rows[1] with { OutOctets = 512 };
        NetworkSnapshot first = monitor.Sample();

        AssertClose(2048d, first.Adapters[0].ReceiveBytesPerSecond, 0.01);
        AssertClose(1024d, first.Adapters[0].SendBytesPerSecond, 0.01);
        AssertClose(0d, first.Adapters[1].ReceiveBytesPerSecond, 0.01);
        AssertClose(512d, first.Adapters[1].SendBytesPerSecond, 0.01);
        AssertClose(2048d, first.ReceiveBytesPerSecond, 0.01, "lower rows must not leak into total");
        AssertClose(1536d, first.SendBytesPerSecond, 0.01);
        AssertClose(2048f, first.Adapters[0].ReceiveHistory[^1], 0.1f);
        AssertClose(0f, first.Adapters[0].ReceiveHistory[^2], 0.1f);
        AssertClose(512f, first.Adapters[1].SendHistory[^1], 0.1f);
        AssertClose(0f, first.Adapters[1].SendHistory[^2], 0.1f);

        clock += 2 * hz;
        rows[0] = rows[0] with { InOctets = 1000 + 2048 + 4096 };
        NetworkSnapshot delayed = monitor.Sample();
        AssertClose(2048d, delayed.Adapters[0].ReceiveBytesPerSecond, 0.01, "elapsed-time division");
        AssertClose(0d, delayed.Adapters[0].SendBytesPerSecond, 0.01);
        AssertClose(0d, delayed.Adapters[1].ReceiveBytesPerSecond, 0.01);
        AssertClose(0d, delayed.Adapters[1].SendBytesPerSecond, 0.01);
        AssertClose(2048f, delayed.Adapters[0].ReceiveHistory[^2], 0.1f, "history shifts by one sample");
        AssertClose(2048f, delayed.Adapters[0].ReceiveHistory[^1], 0.1f);

        AssertEqual(2, delayed.Adapters.Length, "hidden adapters never appear");
    }

    private static void TestMonitorElapsedAndReset()
    {
        long hz = Stopwatch.Frequency;
        long clock = 500 * hz;
        var rows = new List<RawInterface>
        {
            Raw(1, "A", "Alpha", inOctets: 10_000, outOctets: 20_000),
        };
        var monitor = new NetworkSpeedSampler(() => rows, () => clock);
        NetworkSnapshot baseline = monitor.Sample();

        clock += hz / 100;
        NetworkSnapshot tooSoon = monitor.Sample();
        AssertTrue(ReferenceEquals(tooSoon, baseline), "a <50ms tick must not publish a new snapshot");

        clock += hz; // 1.01s since baseline
        rows[0] = rows[0] with { InOctets = 10_000 + 1010 };
        NetworkSnapshot measured = monitor.Sample();
        AssertClose(1010d / 1.01d, measured.Adapters[0].ReceiveBytesPerSecond, 0.5d, "actual elapsed time is used");

        // 32-bit style counter wrap/reset: treat the sample as zero instead of a huge spike.
        clock += hz;
        rows[0] = rows[0] with { InOctets = 50 };
        NetworkSnapshot wrapped = monitor.Sample();
        AssertClose(0d, wrapped.Adapters[0].ReceiveBytesPerSecond, 0.001, "counter reset");
        AssertClose(0d, wrapped.Adapters[0].SendBytesPerSecond, 0.001);

        clock += hz;
        rows[0] = rows[0] with { InOctets = 150, OutOctets = 20_000 + 2048 };
        NetworkSnapshot recovered = monitor.Sample();
        AssertClose(100d, recovered.Adapters[0].ReceiveBytesPerSecond, 0.01, "rates recover after reset");
        AssertClose(2048d, recovered.Adapters[0].SendBytesPerSecond, 0.01);

        clock += hz;
        var unchanged = rows[0];
        rows[0] = unchanged with { InOctets = 250, OutOctets = unchanged.OutOctets + 1024 };
        NetworkSnapshot third = monitor.Sample();
        AssertClose(100d, third.Adapters[0].ReceiveBytesPerSecond, 0.01);
        AssertClose(1024d, third.Adapters[0].SendBytesPerSecond, 0.01);
    }

    private static void TestMonitorMembershipAndErrors()
    {
        long hz = Stopwatch.Frequency;
        long clock = 1 * hz;
        bool fail = false;
        var rows = new List<RawInterface>
        {
            Raw(1, "A", "Alpha", inOctets: 0, outOctets: 0),
        };
        var monitor = new NetworkSpeedSampler(() =>
        {
            if (fail) throw new InvalidOperationException("simulated failure");
            return rows;
        }, () => clock);

        monitor.Sample();
        clock += hz;
        rows[0] = rows[0] with { InOctets = 1024 };
        NetworkSnapshot running = monitor.Sample();
        AssertClose(1024d, running.ReceiveBytesPerSecond, 0.01);

        // A reader failure keeps the last good snapshot and baseline; the next good
        // sample measures across the full skipped interval.
        fail = true;
        clock += hz;
        NetworkSnapshot failed = monitor.Sample();
        AssertTrue(ReferenceEquals(failed, running), "reader failure returns last good snapshot");
        fail = false;
        clock += hz;
        rows[0] = rows[0] with { InOctets = 1024 + 4096 };
        NetworkSnapshot recovered = monitor.Sample();
        AssertClose(2048d, recovered.ReceiveBytesPerSecond, 0.01, "two-second interval after failure");

        // A new adapter first appears with zero rate and a fresh history, then gets rates.
        clock += hz;
        rows.Add(Raw(2, "D", "Delta", inOctets: 777, outOctets: 333));
        NetworkSnapshot appeared = monitor.Sample();
        AssertEqual(2, appeared.Adapters.Length);
        AssertEqual("D", appeared.Adapters[1].Name);
        AssertClose(0d, appeared.Adapters[1].ReceiveBytesPerSecond, 0.001);
        AssertClose(0d, appeared.Totals(), 0.001);

        clock += hz;
        rows[1] = rows[1] with { InOctets = 777 + 100, OutOctets = 333 + 200 };
        NetworkSnapshot second = monitor.Sample();
        AssertClose(100d, second.Adapters[1].ReceiveBytesPerSecond, 0.01);
        AssertClose(200d, second.Adapters[1].SendBytesPerSecond, 0.01);
        AssertClose(100d, second.ReceiveBytesPerSecond, 0.01);
        AssertClose(200d, second.SendBytesPerSecond, 0.01);

        // Removal and re-appearance resets that adapter's baseline.
        clock += hz;
        rows.RemoveAt(1);
        NetworkSnapshot removed = monitor.Sample();
        AssertEqual(1, removed.Adapters.Length);
        AssertClose(0d, removed.ReceiveBytesPerSecond, 0.001);

        clock += hz;
        rows.Add(Raw(2, "D", "Delta", inOctets: 9999, outOctets: 8888));
        NetworkSnapshot reappeared = monitor.Sample();
        AssertEqual(2, reappeared.Adapters.Length);
        AssertClose(0d, reappeared.Adapters[1].ReceiveBytesPerSecond, 0.001, "baseline resets on re-appearance");
        AssertClose(0f, reappeared.Adapters[1].ReceiveHistory[^1], 0.001f);

        monitor.Dispose();
        NetworkSnapshot afterDispose = monitor.Sample();
        AssertTrue(ReferenceEquals(afterDispose, reappeared), "disposed monitor is inert");
    }

    // ---------------------------------------------------------------- UI

    private static void TestPanelLayoutAndInteractions()
    {
        AssertClose(156f, PanelLayout.DesiredHeight(0), 0.001f);
        AssertClose(312f, PanelLayout.DesiredHeight(3), 0.001f);
        AssertClose(470f, PanelLayout.DesiredHeight(5), 0.001f);
        AssertClose(480f, PanelLayout.DesiredHeight(6), 0.001f);
        AssertClose(480f, PanelLayout.DesiredHeight(20), 0.001f);
        AssertEqual(3, PanelLayout.VisibleRowCount(312f));
        AssertEqual(5, PanelLayout.VisibleRowCount(480f));
        AssertClose(230f, PanelLayout.VisibleListHeight(3, 312f), 0.001f);
        AssertClose(388f, PanelLayout.VisibleListHeight(7, 480f), 0.001f);
        AssertEqual(1, PanelLayout.MaxScrollRow(6, 480f));
        AssertEqual(2, PanelLayout.MaxScrollRow(7, 480f));

        var source = new TestSource { Current = PreviewRenderer.BuildOverflowSnapshot() };
        int closed = 0;
        var config = new InMemoryWidgetConfig(160f);
        int widthChanges = 0;
        var page = new NetworkSpeedDetailPage(source, () => closed++, config, () => widthChanges++);
        var rect = new SKRect(0f, 0f, PanelLayout.Width, PanelLayout.DesiredHeight(source.Current.Adapters.Length));
        SKRect close = PanelLayout.CloseButtonRect();

        WidgetHit closeHit = page.HitTest(close.MidX, close.MidY, rect);
        AssertTrue(closeHit.IsHit && closeHit.Action == "close", "close button hit");
        WidgetHit configHit = page.HitTest(PanelLayout.ConfigButtonRect().MidX, PanelLayout.ConfigButtonRect().MidY, rect);
        AssertTrue(configHit.IsHit && configHit.Action == "config", "settings button hit");
        AssertTrue(!page.HitTest(30f, PanelLayout.ListTop + 20f, rect).IsHit, "rows are not action buttons");

        // Settings button switches to the built-in configuration sub-page; Back returns to the list.
        page.OnAction("config", 0f, 0f);
        AssertTrue(page.ShowConfig, "config action opens the config sub-page");
        AssertClose(PanelLayout.ConfigHeight, page.MeasureHeight(), 0.001d);
        var configRect = new SKRect(0f, 0f, PanelLayout.Width, PanelLayout.ConfigHeight);
        WidgetHit backHit = page.HitTest(PanelLayout.BackButtonRect().MidX, PanelLayout.BackButtonRect().MidY, configRect);
        AssertTrue(backHit.IsHit && backHit.Action == "back", "back button hit");
        AssertEqual(0, widthChanges, "opening config does not change the width");
        page.OnAction("back", 0f, 0f);
        AssertTrue(!page.ShowConfig, "back action returns to the adapter list");
        AssertClose(PanelLayout.DesiredHeight(source.Current.Adapters.Length), page.MeasureHeight(), 0.001d);

        page.OnAction("close", close.MidX, close.MidY);
        AssertEqual(1, closed);
        page.OnAction("unknown", 0f, 0f);
        AssertEqual(1, closed);

        // Animated rect at half size: the same target close center must map through
        // the inverse layout transform (the host passes rect-relative coordinates).
        var half = new SKRect(0f, 0f, rect.Width * 0.5f, rect.Height * 0.5f);
        float mappedX = half.Width * 0.5f + (close.MidX - PanelLayout.Width * 0.5f) * 0.5f;
        float mappedY = half.Height * 0.5f + (close.MidY - rect.Height * 0.5f) * 0.5f;
        WidgetHit animatedHit = page.HitTest(mappedX, mappedY, half);
        AssertTrue(animatedHit.IsHit && animatedHit.Action == "close", "close hit during expand animation");

        page.OnMouseMove(30f, PanelLayout.ListTop + 18f);
        AssertEqual(0, page.HoverRow);
        page.OnMouseMove(close.MidX, close.MidY);
        AssertEqual(-1, page.HoverRow);
        page.OnMouseLeave();
        AssertEqual(-1, page.HoverRow);

        page.OnWheel(-120, 30f, PanelLayout.ListTop + 18f);
        AssertEqual(1, page.ScrollRow);
        page.OnWheel(-120, 30f, PanelLayout.ListTop + 18f);
        AssertEqual(2, page.ScrollRow);
        page.OnWheel(-120, 30f, PanelLayout.ListTop + 18f);
        AssertEqual(2, page.ScrollRow, "wheel clamps at bottom");
        page.OnWheel(120, 30f, PanelLayout.ListTop + 18f);
        AssertEqual(1, page.ScrollRow);

        // A source that loses adapters clamps a stale scroll offset on the next move.
        source.Current = PreviewRenderer.BuildDemoSnapshot();
        page.OnWheel(120, 30f, PanelLayout.ListTop);
        page.OnWheel(120, 30f, PanelLayout.ListTop);
        AssertEqual(0, page.ScrollRow);
    }

    private static void TestWidgetConfig()
    {
        AssertEqual(160f, WidgetConfig.DefaultWidgetWidth);
        AssertEqual(96f, WidgetConfig.MinWidgetWidth);
        AssertEqual(400f, WidgetConfig.MaxWidgetWidth);

        AssertTrue(WidgetConfig.TryParse(WidgetConfig.CreateDefaultJson(), out float width));
        AssertEqual(160f, width);
        AssertTrue(WidgetConfig.TryParse("{ \"widgetWidth\": 200, }", out width), "trailing comma tolerated");
        AssertEqual(200f, width);
        AssertTrue(WidgetConfig.TryParse("{ // comment\n \"widgetWidth\": 10 }", out width), "comment tolerated");
        AssertEqual(96f, width, "lower clamp");
        AssertTrue(WidgetConfig.TryParse("{ \"widgetWidth\": 9999 }", out width), "upper clamp");
        AssertEqual(400f, width);
        AssertTrue(WidgetConfig.TryParse("{ \"widgetWidth\": 157.6 }", out width));
        AssertEqual(158f, width, "width is rounded to whole logical pixels");

        AssertTrue(!WidgetConfig.TryParse("{", out _), "malformed JSON is rejected");
        AssertTrue(!WidgetConfig.TryParse("[]", out _), "non-object JSON is rejected");
        AssertTrue(!WidgetConfig.TryParse("{ \"other\": 1 }", out _), "missing key is rejected");
        AssertTrue(!WidgetConfig.TryParse("{ \"widgetWidth\": \"wide\" }", out _), "non-number is rejected");
        AssertEqual(160f, WidgetConfig.NormalizeWidth(float.NaN));
        AssertEqual(160f, WidgetConfig.NormalizeWidth(float.PositiveInfinity));
        AssertEqual(96f, WidgetConfig.NormalizeWidth(-20f));
        AssertEqual(400f, WidgetConfig.NormalizeWidth(9999f));
        string tempDirectory = Path.Combine(Path.GetTempPath(), "NetworkSpeedMonitor.Tests", Guid.NewGuid().ToString("N"));
        string configPath = Path.Combine(tempDirectory, "config.json");
        try
        {
            var store = new WidgetConfigStore(configPath);
            AssertTrue(File.Exists(configPath), "default config file is auto-created");
            AssertTrue(File.ReadAllText(configPath).Contains("\"widgetWidth\"", StringComparison.Ordinal));
            AssertEqual(160f, store.WidgetWidth);
            AssertTrue(!store.RefreshIfChanged(), "unchanged config does not trigger layout");

            File.WriteAllText(configPath, "{ \"widgetWidth\": 210 }");
            AssertTrue(store.RefreshIfChanged(), "width edit is detected");
            AssertEqual(210f, store.WidgetWidth);
            AssertTrue(!store.RefreshIfChanged(), "same edit is not reported twice");

            File.WriteAllText(configPath, "{ \"widgetWidth\": 210 }");
            AssertTrue(!store.RefreshIfChanged());
            File.WriteAllText(configPath, "{ \"widgetWidth\": 9999 }");
            AssertTrue(store.RefreshIfChanged());
            AssertEqual(400f, store.WidgetWidth, "config store clamps");

            File.WriteAllText(configPath, "this is not json");
            AssertTrue(!store.RefreshIfChanged(), "invalid edit keeps the previous width");
            AssertEqual(400f, store.WidgetWidth);

            File.Delete(configPath);
            AssertTrue(store.RefreshIfChanged(), "deleted config is recreated with the default");
            AssertEqual(160f, store.WidgetWidth);
            AssertTrue(File.Exists(configPath), "default config is recreated");
            AssertTrue(!store.RefreshIfChanged());

            AssertTrue(store.SetWidth(220f), "width set from settings page updates the store");
            AssertEqual(220f, store.WidgetWidth);
            AssertTrue(File.ReadAllText(configPath).Contains("220", StringComparison.Ordinal), "SetWidth rewrites config.json");
            AssertTrue(!store.RefreshIfChanged(), "own file write is not reported as an external change");
            AssertTrue(!store.SetWidth(220f), "same width is not reported twice");
            AssertTrue(store.SetWidth(9999f));
            AssertEqual(400f, store.WidgetWidth);
        }
        finally
        {
            if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, recursive: true);
        }
    }

    private static void TestWidthSliderGeometry()
    {
        // Logical bounds of the slider view inside the 420px panel card (396 x 148).
        var bounds = new SKRect(12f, 60f, 408f, 60f + WidthSliderView.PreferredHeight);
        SKRect track = WidthSliderView.TrackRect(bounds);
        AssertClose(bounds.Left + WidthSliderView.SidePadding, track.Left, 0.001d);
        AssertClose(bounds.Right - WidthSliderView.SidePadding, track.Right, 0.001d);
        AssertClose(WidthSliderView.TrackHeight, track.Height, 0.001d);

        AssertClose(WidgetConfig.MinWidgetWidth, WidthSliderView.WidthFromX(track.Left - 50f, bounds), 0.001d,
            "dragging past the left end clamps to the minimum");
        AssertClose(WidgetConfig.MaxWidgetWidth, WidthSliderView.WidthFromX(track.Right + 50f, bounds), 0.001d,
            "dragging past the right end clamps to the maximum");
        AssertClose(248d, WidthSliderView.WidthFromX(track.MidX, bounds), 0.001d, "midpoint of 96..400");
        AssertClose(160d, WidthSliderView.WidthFromX(WidthSliderView.XForWidth(160f, bounds), bounds), 0.6d,
            "inverse mapping round-trips within one pixel step");
        AssertClose(400d, WidthSliderView.WidthFromX(WidthSliderView.XForWidth(400f, bounds), bounds), 0.6d);
        AssertClose(96d, WidthSliderView.WidthFromX(WidthSliderView.XForWidth(96f, bounds), bounds), 0.6d);

        SKRect hit = WidthSliderView.HitRect(bounds);
        AssertTrue(hit.Contains(track.Left + 10f, track.MidY), "track is inside the hit area");
        AssertTrue(hit.Contains(track.MidX, track.Top - 10f), "knob vertical slack is grabbable");
        AssertTrue(!hit.Contains(track.MidX, bounds.Top + 5f), "header text is outside the slider hit area");
        AssertTrue(WidthSliderView.PreferredHeight >= 140f);
    }

    private static void TestFixedWidthWidget()
    {
        var source = new TestSource { Current = PreviewRenderer.BuildDemoSnapshot() };
        var host = new PreviewHost();
        var widget = new NetworkSpeedWidget(source, host, new InMemoryWidgetConfig(160f));
        AssertTrue(!widget.WidthVaries, "fixed-width widget must not opt into varying-width re-layout");

        float WidthFor(NetworkSnapshot snapshot)
        {
            source.Current = snapshot;
            return WidgetKit.Measure(widget.Layout(34f), WidgetKit.AutoPadX);
        }

        AssertClose(160d, WidthFor(PreviewRenderer.BuildDemoSnapshot()), 0.001d, "default width");
        AssertClose(160d, WidthFor(NetworkSnapshot.Empty), 0.001d, "empty data keeps width");
        AssertClose(160d, WidthFor(PreviewRenderer.BuildExtremeSnapshot()), 0.001d, "extreme speeds keep width");

        var wide = new NetworkSpeedWidget(source, host, new InMemoryWidgetConfig(240f));
        AssertClose(240d, WidgetKit.Measure(wide.Layout(34f), WidgetKit.AutoPadX), 0.001d);
        var narrow = new NetworkSpeedWidget(source, host, new InMemoryWidgetConfig(20f));
        AssertClose(96d, WidgetKit.Measure(narrow.Layout(34f), WidgetKit.AutoPadX), 0.001d, "minimum width");
        var huge = new NetworkSpeedWidget(source, host, new InMemoryWidgetConfig(9999f));
        AssertClose(400d, WidgetKit.Measure(huge.Layout(34f), WidgetKit.AutoPadX), 0.001d, "maximum width");

        // Geometry used by Draw: 158px of content area for the default 160px slot.
        AssertClose(65d, NetworkSpeedWidget.TextColumnWidth(158f), 0.001d);
        AssertClose(65d, NetworkSpeedWidget.TextColumnWidth(159f), 0.001d, "floor leaves sub-pixel remainder hidden");
        AssertClose(0d, NetworkSpeedWidget.TextColumnWidth(10f), 0.001d);

        // Rendering extreme values must stay inside the widget rect. Pixels to the right
        // of the slot (inside the same bitmap) must remain untouched background.
        source.Current = PreviewRenderer.BuildExtremeSnapshot();
        using var bitmap = new SKBitmap(260, 44, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        var background = new SKColor(10, 11, 14);
        canvas.Clear(background);
        var rect = new SKRect(10f, 5f, 170f, 39f);
        widget.Draw(canvas, rect, new WidgetFrame(PreviewRenderer.DarkTheme, 255, 0f, null, false));
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 172; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) != background)
                    throw new InvalidOperationException($"widget drew outside its fixed slot at pixel ({x},{y})");
            }
        }

        // Same fixed slot with a narrow configured width: the widget must still never overdraw.
        var smallWidget = new NetworkSpeedWidget(source, host, new InMemoryWidgetConfig(96f));
        canvas.Clear(background);
        var smallRect = new SKRect(10f, 5f, 106f, 39f);
        smallWidget.Draw(canvas, smallRect, new WidgetFrame(PreviewRenderer.DarkTheme, 255, 0f, null, false));
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 108; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) != background)
                    throw new InvalidOperationException($"narrow widget drew outside its fixed slot at pixel ({x},{y})");
            }
        }
    }

    private static void TestWidgetSmoke()
    {
        var source = new TestSource { Current = PreviewRenderer.BuildDemoSnapshot() };
        var widget = new NetworkSpeedWidget(source, new PreviewHost(), new InMemoryWidgetConfig(160f));
        AssertEqual(NetworkSpeedInfo.WidgetId, widget.Id);
        AssertTrue(widget.DetailPage != null);
        AssertTrue(!widget.WidthVaries);

        Box? layout = widget.Layout(34f);
        float width = WidgetKit.Measure(layout, WidgetKit.AutoPadX);
        AssertClose(160d, width, 0.001d, "default slot width is exactly the configured width");

        using var bitmap = new SKBitmap(320, 44, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(new SKColor(10, 11, 14));
        var rect = new SKRect(8f, 5f, 8f + width, 39f);
        widget.Draw(canvas, rect, new WidgetFrame(PreviewRenderer.DarkTheme, 255, 0f, null, false));
        WidgetHit hit = widget.HitTest(rect.MidX, rect.MidY, rect);
        AssertTrue(hit.IsHit && hit.Action == "open");
        AssertTrue(!widget.HitTest(-1f, 10f, rect).IsHit);

        source.Current = NetworkSnapshot.Empty;
        AssertClose(160d, WidgetKit.Measure(widget.Layout(34f), WidgetKit.AutoPadX), 0.001d,
            "empty snapshot keeps the same fixed width");
    }

    private static void TestRenderPreviews()
    {
        string output = Path.Combine(FindProjectRoot(), "artifacts");
        PreviewRenderer.RenderAll(output);
        string[] expected =
        {
            "panel-dark.png", "panel-light.png", "widget-dark.png", "widget-light.png",
            "widget-clipped-dark.png",
            "config-page-dark.png", "config-page-light.png",
            "panel-overflow-dark.png", "panel-overflow-light.png",
        };
        foreach (string name in expected)
        {
            string path = Path.Combine(output, name);
            AssertTrue(File.Exists(path), "missing preview " + name);
            var info = new FileInfo(path);
            AssertTrue(info.Length > 2000, "preview is suspiciously small: " + name);
        }
    }

    private static void TestPluginIntegration()
    {
        Assembly assembly = typeof(NetworkSpeedPlugin).Assembly;
        Type? entryType = assembly.GetExportedTypes()
            .SingleOrDefault(type => typeof(INotchPlugin).IsAssignableFrom(type)
                                     && !type.IsAbstract
                                     && type.GetConstructor(Type.EmptyTypes) != null);
        AssertTrue(entryType != null, "assembly must expose exactly one public parameterless INotchPlugin");
        AssertTrue(entryType!.GetConstructor(Type.EmptyTypes) != null, "host needs a public parameterless entry constructor");

        string tempDirectory = Path.Combine(Path.GetTempPath(), "NetworkSpeedMonitor.Tests", Guid.NewGuid().ToString("N"));
        string configPath = Path.Combine(tempDirectory, "config.json");
        try
        {
            var config = new WidgetConfigStore(configPath);
            var plugin = new NetworkSpeedPlugin(config);
            AssertEqual(NetworkSpeedInfo.PluginId, plugin.Id);
            AssertEqual("1.3.0", plugin.Version);
            AssertEqual("sunshinekj88", plugin.Author);
            AssertTrue(!string.IsNullOrWhiteSpace(plugin.DisplayName));

            var host = new PreviewHost();
            plugin.Initialize(host);
            AssertTrue(File.Exists(configPath), "Initialize creates the default config file");

            // The settings hub discovers our self-drawn page (no declarative controls, no registry).
            AssertTrue(host.RegisteredSettingsPage != null, "Initialize must register an ISettingsPage");
            AssertEqual("实时网速设置", host.RegisteredSettingsPage!.Title);
            AssertEqual(0, host.RegisteredSettingsPage.Controls.Count, "page is self-drawn, not declarative");
            var customPage = host.RegisteredSettingsPage as ICustomSettingsPage;
            AssertTrue(customPage != null, "page must implement ICustomSettingsPage for the slider");
            AssertTrue(customPage!.MeasureHeight() >= 140f);
            AssertEqual(0, host.SettingsReadCount, "plugin must not read host settings / registry");
            AssertEqual(0, host.SettingsWriteCount, "plugin must not write host settings / registry");

            AssertTrue(host.Widget != null, "Initialize must register a widget");
            AssertTrue(host.Widget is IAutoWidthWidget, "collapsed widget uses AutoWidth");
            AssertEqual(NetworkSpeedInfo.WidgetId, host.Widget!.Id);
            AssertEqual(TimeSpan.FromSeconds(1), host.RefreshInterval!.Value, "refresh interval must be 1 second");
            AssertTrue(host.Widget.DetailPage != null, "widget must expose a detail page");
            AssertEqual(0, host.LayoutInvalidations);

            float WidgetWidth() => WidgetKit.Measure(((IAutoWidthWidget)host.Widget).Layout(34f), WidgetKit.AutoPadX);
            AssertClose(160d, WidgetWidth(), 0.001d, "default fixed width from config");

            Thread.Sleep(1100);
            host.FireRefresh();
            AssertEqual(0, host.LayoutInvalidations, "speed refresh must not request a width re-measure");
            AssertClose(160d, WidgetWidth(), 0.001d);

            // Self-drawn settings page slider: drag to x for 210px -> config.json + widget, no registry.
            var pageRect = new SKRect(0f, 0f, 720f, customPage.MeasureHeight());
            using (var sliderBitmap = new SKBitmap((int)pageRect.Width, (int)pageRect.Height,
                       SKColorType.Rgba8888, SKAlphaType.Premul))
            using (var sliderCanvas = new SKCanvas(sliderBitmap))
            {
                customPage.Draw(sliderCanvas, pageRect, PreviewRenderer.DarkTheme);
            }
            float sliderY = WidthSliderView.TrackRect(pageRect).MidY;
            float sliderStart = WidthSliderView.XForWidth(config.WidgetWidth, pageRect);
            float sliderEnd = WidthSliderView.XForWidth(210f, pageRect);
            customPage.OnMouseDown(sliderStart, sliderY);
            customPage.OnMouseMove(sliderEnd, sliderY);
            customPage.OnMouseUp(sliderEnd, sliderY);
            AssertEqual(1, host.LayoutInvalidations, "settings-page slider invalidates layout once");
            AssertClose(210d, WidgetWidth(), 0.001d, "settings-page slider width");
            AssertTrue(File.ReadAllText(configPath).Contains("210", StringComparison.Ordinal),
                "slider writes the new width to config.json");
            host.FireRefresh();
            AssertEqual(1, host.LayoutInvalidations, "unchanged config must not invalidate again");
            AssertEqual(0, host.SettingsReadCount, "slider never reads registry settings");
            AssertEqual(0, host.SettingsWriteCount, "slider never writes registry settings");

            // Hand-edited config.json path: file -> plugin refresh -> widget.
            File.WriteAllText(configPath, "{ \"widgetWidth\": 230 }");
            host.FireRefresh();
            AssertEqual(2, host.LayoutInvalidations, "JSON edit invalidates layout once");
            AssertClose(230d, WidgetWidth(), 0.001d, "new configured width");
            host.FireRefresh();
            AssertEqual(2, host.LayoutInvalidations, "second refresh without edits does not invalidate");

            // Clicking the collapsed row opens the list through the host's toggle entry point.
            WidgetHit openHit = host.Widget.HitTest(10f, 10f, new SKRect(0f, 0f, 160f, 34f));
            AssertTrue(openHit.IsHit && openHit.Action == "open");
            host.Widget.OnLeftClick(openHit.Action, 10f, 10f);
            AssertEqual(NetworkSpeedInfo.WidgetId, host.ActiveDetailWidgetId);
            AssertTrue(host.ActiveDetailPage != null);
            AssertTrue(ReferenceEquals(host.ActiveDetailPage, host.Widget.DetailPage), "detail page instance is cached");

            // The expanded list can switch to the built-in config sub-page via its settings button.
            IDetailPage detail = host.ActiveDetailPage!;
            float detailWidth = detail.MeasureWidth();
            float listHeight = detail.MeasureHeight();
            AssertTrue(detailWidth >= 180f && detailWidth <= 1000f);
            AssertTrue(listHeight >= 48f && listHeight <= 480f);
            var listRect = new SKRect(0f, 0f, detailWidth, listHeight);
            using (var bitmap = new SKBitmap((int)detailWidth, (int)listHeight, SKColorType.Rgba8888, SKAlphaType.Premul))
            using (var canvas = new SKCanvas(bitmap))
            {
                detail.Draw(canvas, listRect, new WidgetFrame(PreviewRenderer.DarkTheme, 255, 0f, null, true));
            }
            WidgetHit configHit = detail.HitTest(PanelLayout.ConfigButtonRect().MidX,
                PanelLayout.ConfigButtonRect().MidY, listRect);
            AssertTrue(configHit.IsHit && configHit.Action == "config", "expanded panel has a settings button");
            detail.OnAction(configHit.Action, PanelLayout.ConfigButtonRect().MidX, PanelLayout.ConfigButtonRect().MidY);
            float configHeight = detail.MeasureHeight();
            AssertClose(PanelLayout.ConfigHeight, configHeight, 0.001d, "config sub-page uses its own height");
            var configRect = new SKRect(0f, 0f, detailWidth, configHeight);
            using (var bitmap = new SKBitmap((int)detailWidth, (int)configHeight, SKColorType.Rgba8888, SKAlphaType.Premul))
            using (var canvas = new SKCanvas(bitmap))
            {
                detail.Draw(canvas, configRect, new WidgetFrame(PreviewRenderer.DarkTheme, 255, 0f, null, true));
                WidgetHit backHit = detail.HitTest(PanelLayout.BackButtonRect().MidX, PanelLayout.BackButtonRect().MidY, configRect);
                AssertTrue(backHit.IsHit && backHit.Action == "back", "config sub-page has a back button");
            }

            SKRect card = PanelLayout.ConfigCardRect();
            float inPanelSliderY = WidthSliderView.TrackRect(card).MidY;
            float inPanelStart = WidthSliderView.XForWidth(config.WidgetWidth, card);
            float inPanelEnd = WidthSliderView.XForWidth(200f, card);
            detail.OnMouseDown(inPanelStart, inPanelSliderY);
            detail.OnMouseMove(inPanelEnd, inPanelSliderY);
            detail.OnMouseUp(inPanelEnd, inPanelSliderY);
            AssertEqual(3, host.LayoutInvalidations, "in-panel slider invalidates widget layout once");
            AssertClose(200d, WidgetWidth(), 0.001d, "in-panel slider width");
            AssertTrue(File.ReadAllText(configPath).Contains("200", StringComparison.Ordinal),
                "in-panel slider writes config.json");
            host.FireRefresh();
            AssertEqual(3, host.LayoutInvalidations, "refresh after in-panel edit does not invalidate again");

            detail.OnAction("back", 0f, 0f);
            AssertClose(listHeight, detail.MeasureHeight(), 0.001d, "Back returns to the adapter list height");
            WidgetHit closeHit = detail.HitTest(PanelLayout.CloseButtonRect().MidX,
                PanelLayout.CloseButtonRect().MidY, listRect);
            AssertTrue(closeHit.IsHit && closeHit.Action == "close");
            detail.OnAction(closeHit.Action, PanelLayout.CloseButtonRect().MidX, PanelLayout.CloseButtonRect().MidY);
            AssertTrue(host.ActiveDetailPage == null, "close action must close the host detail page");

            // Second click opens again; a second toggle via the widget closes it.
            host.Widget.OnLeftClick(openHit.Action, 10f, 10f);
            AssertTrue(host.ActiveDetailPage != null);
            host.Widget.OnLeftClick(openHit.Action, 10f, 10f);
            AssertTrue(host.ActiveDetailPage == null);

            plugin.Dispose();
            AssertTrue(host.RefreshCallback == null, "Dispose must stop the scheduled refresh");
            AssertEqual(0, host.SettingsReadCount, "plugin never read host settings / registry");
            AssertEqual(0, host.SettingsWriteCount, "plugin never wrote host settings / registry");
            AssertClose(200d, config.WidgetWidth, 0.001d, "config keeps the last slider width after Dispose");
        }
        finally
        {
            if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, recursive: true);
        }
    }

    private static string FindProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "NetworkSpeedMonitor.csproj")))
                return directory.FullName;
            directory = directory.Parent;
        }
        return Directory.GetCurrentDirectory();
    }

    private static void TestRealWindows()
    {
        IReadOnlyList<RawInterface> raw = WindowsNetworkInterfaceSource.Read();
        List<RawInterface> visible = NetworkAdapterFilter.Prepare(raw);
        Console.WriteLine($"  raw rows: {raw.Count}; visible adapters: {visible.Count}");
        foreach (RawInterface adapter in visible)
        {
            Console.WriteLine($"  - {adapter.Name} | {adapter.Description} | in={adapter.InOctets} out={adapter.OutOctets}");
        }

        AssertTrue(raw.Count > 0, "GetIfTable2 should return rows");
        AssertTrue(visible.All(a => a.OperStatus == 1 && a.AdminStatus == 1));

        var monitor = new NetworkSpeedSampler(WindowsNetworkInterfaceSource.Read);
        NetworkSnapshot baseline = monitor.Sample();
        Thread.Sleep(1100);
        NetworkSnapshot live = monitor.Sample();
        Console.WriteLine($"  live totals: down {SpeedFormatter.Format(live.ReceiveBytesPerSecond)}, up {SpeedFormatter.Format(live.SendBytesPerSecond)}");
        foreach (AdapterSnapshot adapter in live.Adapters)
        {
            Console.WriteLine($"  - {adapter.Name}: down {SpeedFormatter.Format(adapter.ReceiveBytesPerSecond)}, up {SpeedFormatter.Format(adapter.SendBytesPerSecond)}");
        }

        AssertTrue(live.Adapters.All(a => a.ReceiveBytesPerSecond >= 0d && a.SendBytesPerSecond >= 0d));
        AssertTrue(live.ReceiveBytesPerSecond >= 0d && live.SendBytesPerSecond >= 0d);
    }

    // ---------------------------------------------------------------- assertions

    private static void AssertEqual<T>(T expected, T actual, string? message = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException((message != null ? message + ": " : "")
                + $"expected [{expected}], got [{actual}]");
    }

    private static void AssertClose(double expected, double actual, double tolerance, string? message = null)
    {
        if (double.IsNaN(actual) || Math.Abs(expected - actual) > tolerance)
            throw new InvalidOperationException((message != null ? message + ": " : "")
                + $"expected {expected} ± {tolerance}, got {actual}");
    }

    private static void AssertTrue(bool condition, string? message = null)
    {
        if (!condition) throw new InvalidOperationException(message ?? "assertion failed");
    }

    private static double Totals(this NetworkSnapshot snapshot) => snapshot.ReceiveBytesPerSecond + snapshot.SendBytesPerSecond;
}
