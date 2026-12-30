using NotchPeninsula.Plugins;

namespace NetworkSpeedMonitor;

/// <summary>
/// Declarative settings page consumed by the NpsSettingsHub plugin (and any other host-side
/// renderer of ISettingsPage). The host itself registers the page; the settings hub renders it.
/// </summary>
internal sealed class NetworkSpeedSettingsPage : ISettingsPage
{
    private static readonly SettingControl[] PageControls =
    {
        new NumberSetting(
            WidgetConfig.WidthPropertyName,
            "收起态总宽度（px，固定显示、超出裁剪）",
            WidgetConfig.MinWidgetWidth,
            WidgetConfig.MaxWidgetWidth,
            1f,
            WidgetConfig.DefaultWidgetWidth),
    };

    public string Title => "实时网速设置";

    public IReadOnlyList<SettingControl> Controls => PageControls;
}
