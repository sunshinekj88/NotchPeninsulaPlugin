using SkiaSharp;

namespace NotchPeninsula;

// Compile-time stand-in for the host renderer so the real PluginTone implementation
// can be compiled into the local reference assembly. Never shipped with the plugin.
internal static class Renderer
{
    public const float PluginToneLightAt = 0.60f;
    public static bool PluginToneReady => false;
    public static float PluginToneAt(SKCanvas canvas, SKRect area) => -1f;
}
