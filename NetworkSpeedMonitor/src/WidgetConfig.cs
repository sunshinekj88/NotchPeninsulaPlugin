using System.Globalization;
using System.Text.Json;

namespace NetworkSpeedMonitor;

internal interface IWidgetConfig
{
    float WidgetWidth { get; }
}

/// <summary>
/// Immutable widget width value. The width is the final slot width on the island,
/// including arrow icons, gaps and both fixed-width speed text columns.
/// </summary>
internal sealed class WidgetConfig : IWidgetConfig
{
    public const float DefaultWidgetWidth = 160f;
    public const float MinWidgetWidth = 96f;
    public const float MaxWidgetWidth = 400f;
    public const string WidthPropertyName = "widgetWidth";

    public static readonly WidgetConfig Default = new(DefaultWidgetWidth);

    public WidgetConfig(float widgetWidth)
    {
        WidgetWidth = NormalizeWidth(widgetWidth);
    }

    public float WidgetWidth { get; }

    public static float NormalizeWidth(float requested)
    {
        if (float.IsNaN(requested) || float.IsInfinity(requested)) return DefaultWidgetWidth;
        float clamped = Math.Clamp(requested, MinWidgetWidth, MaxWidgetWidth);
        return MathF.Round(clamped, MidpointRounding.AwayFromZero);
    }

    public static string CreateDefaultJson()
        => "{\n  \"" + WidthPropertyName + "\": "
           + DefaultWidgetWidth.ToString("0", CultureInfo.InvariantCulture) + "\n}\n";

    /// <summary>Parses {"widgetWidth": number}. Comments and trailing commas are tolerated.</summary>
    public static bool TryParse(string? json, out float widgetWidth)
    {
        widgetWidth = DefaultWidgetWidth;
        if (string.IsNullOrWhiteSpace(json)) return false;

        try
        {
            var options = new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
            };
            using JsonDocument document = JsonDocument.Parse(json, options);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return false;
            if (!document.RootElement.TryGetProperty(WidthPropertyName, out JsonElement value)) return false;
            if (value.ValueKind != JsonValueKind.Number) return false;
            if (!value.TryGetSingle(out float raw) || !float.IsFinite(raw)) return false;
            widgetWidth = NormalizeWidth(raw);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

internal sealed class FixedWidgetConfig : IWidgetConfig
{
    public FixedWidgetConfig(float widgetWidth)
    {
        WidgetWidth = WidgetConfig.NormalizeWidth(widgetWidth);
    }

    public float WidgetWidth { get; }
}

/// <summary>
/// Reads the user-editable width from %LOCALAPPDATA%\NotchPeninsula\NetworkSpeedMonitor\config.json.
/// The file is auto-created with defaults and re-read on every 1-second refresh, so edits apply
/// without restarting the host while rendering code never performs file I/O.
/// </summary>
internal sealed class WidgetConfigStore : IWidgetConfig
{
    public const string AppFolderName = "NotchPeninsula";
    public const string PluginFolderName = "NetworkSpeedMonitor";
    public const string ConfigFileName = "config.json";

    private readonly string _configPath;
    private WidgetConfig _current = WidgetConfig.Default;

    public WidgetConfigStore(string? configPath = null)
    {
        _configPath = string.IsNullOrWhiteSpace(configPath) ? GetDefaultConfigPath() : configPath;
        EnsureConfigFile();
        Reload();
    }

    public string ConfigPath => _configPath;

    public float WidgetWidth => Volatile.Read(ref _current).WidgetWidth;

    public static string GetDefaultConfigPath()
    {
        string baseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(baseDirectory)) baseDirectory = Path.GetTempPath();
        return Path.Combine(baseDirectory, AppFolderName, PluginFolderName, ConfigFileName);
    }

    /// <summary>
    /// Called from the background refresh. Returns true only when the effective width changed.
    /// Invalid or temporarily locked files keep the last valid width.
    /// </summary>
    public bool RefreshIfChanged()
    {
        try
        {
            if (!File.Exists(_configPath)) EnsureConfigFile();
            string json = File.ReadAllText(_configPath);
            if (!WidgetConfig.TryParse(json, out float width)) return false;

            WidgetConfig previous = Volatile.Read(ref _current);
            if (Math.Abs(previous.WidgetWidth - width) < 0.001f) return false;

            Volatile.Write(ref _current, new WidgetConfig(width));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void Reload()
    {
        try
        {
            if (!File.Exists(_configPath)) return;
            string json = File.ReadAllText(_configPath);
            if (WidgetConfig.TryParse(json, out float width))
                Volatile.Write(ref _current, new WidgetConfig(width));
        }
        catch
        {
            // Keep defaults; the refresh loop will retry.
        }
    }

    private void EnsureConfigFile()
    {
        try
        {
            string? directory = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            if (!File.Exists(_configPath))
                File.WriteAllText(_configPath, WidgetConfig.CreateDefaultJson());
        }
        catch
        {
            // A read-only environment still works with the default width.
        }
    }
}
