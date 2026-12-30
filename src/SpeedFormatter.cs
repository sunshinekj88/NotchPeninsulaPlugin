using System.Globalization;

namespace NetworkSpeedMonitor;

internal static class SpeedFormatter
{
    private static readonly string[] Units = { "B/s", "KB/s", "MB/s", "GB/s", "TB/s" };

    /// <summary>
    /// Formats a byte rate with binary units and at most one decimal, e.g.
    /// 0 B/s, 847 B/s, 1.5 KB/s, 23.4 MB/s, 512 MB/s.
    /// </summary>
    public static string Format(double bytesPerSecond)
    {
        if (double.IsNaN(bytesPerSecond) || double.IsInfinity(bytesPerSecond) || bytesPerSecond <= 0d)
            return "0 B/s";

        if (bytesPerSecond < 1023.5d)
            return Math.Round(bytesPerSecond, MidpointRounding.AwayFromZero)
                .ToString("0", CultureInfo.InvariantCulture) + " B/s";

        double value = bytesPerSecond / 1024d;
        int unit = 1;
        while (value >= 1023.95d && unit < Units.Length - 1)
        {
            value /= 1024d;
            unit++;
        }

        value = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        if (value >= 1024d && unit < Units.Length - 1)
        {
            value = Math.Round(value / 1024d, 1, MidpointRounding.AwayFromZero);
            unit++;
        }

        return value.ToString("0.#", CultureInfo.InvariantCulture) + " " + Units[unit];
    }
}
