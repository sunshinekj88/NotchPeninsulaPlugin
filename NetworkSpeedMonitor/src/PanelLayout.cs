using SkiaSharp;

namespace NetworkSpeedMonitor;

/// <summary>Shared geometry for the expanded panel. Drawing and hit-testing use the same numbers.</summary>
internal static class PanelLayout
{
    public const float Width = 420f;
    public const float TopPad = 10f;
    public const float HeaderHeight = 40f;
    public const float HeaderGap = 2f;
    public const float ListTop = TopPad + HeaderHeight + HeaderGap;
    public const float RowHeight = 72f;
    public const float RowGap = 7f;
    public const float RowSidePad = 12f;
    public const float RowWidth = Width - RowSidePad * 2f;
    public const float FooterGap = 4f;
    public const float FooterHeight = 18f;
    public const float BottomPad = 8f;
    public const float MaxHeight = 480f;
    public const float EmptyListHeight = 74f;
    public const float CloseSize = 24f;
    public const float CloseRightMargin = 12f;
    public const float ChartWidth = 96f;
    public const float ChartHeight = 46f;
    public const float RowInnerPadX = 14f;
    public const float RowTextToChartGap = 12f;
    public const float ChartInnerPad = 7f;
    public const float ScrollbarWidth = 3f;
    public const float ConfigHeight = 216f;
    public const float ConfigCardTop = ListTop + 8f;
    public const float ConfigCardHeight = WidthSliderView.PreferredHeight;

    public static SKRect CloseButtonRect() => CloseButtonRect(Width);

    public static SKRect CloseButtonRect(float panelWidth)
    {
        float top = TopPad + (HeaderHeight - CloseSize) * 0.5f;
        return new SKRect(
            panelWidth - CloseRightMargin - CloseSize,
            top,
            panelWidth - CloseRightMargin,
            top + CloseSize);
    }

    /// <summary>Settings button in the list header, immediately to the left of Close.</summary>
    public static SKRect ConfigButtonRect()
    {
        SKRect close = CloseButtonRect();
        return new SKRect(close.Left - 8f - CloseSize, close.Top, close.Left - 8f, close.Bottom);
    }

    /// <summary>Back button shown in the config sub-page header.</summary>
    public static SKRect BackButtonRect()
    {
        float top = TopPad + (HeaderHeight - CloseSize) * 0.5f;
        return new SKRect(RowSidePad, top, RowSidePad + CloseSize, top + CloseSize);
    }

    public static SKRect ConfigCardRect()
        => new(RowSidePad, ConfigCardTop, RowSidePad + RowWidth, ConfigCardTop + ConfigCardHeight);

    public static float FooterTop(float panelHeight) => panelHeight - BottomPad - FooterHeight;

    public static float ListViewportHeight(float panelHeight)
        => Math.Max(0f, FooterTop(panelHeight) - FooterGap - ListTop);

    public static float ListHeight(int adapterCount)
    {
        if (adapterCount <= 0) return EmptyListHeight;
        return adapterCount * RowHeight + (adapterCount - 1) * RowGap;
    }

    public static float DesiredHeight(int adapterCount)
    {
        float desired = ListTop + ListHeight(adapterCount) + FooterGap + FooterHeight + BottomPad;
        return Math.Min(MaxHeight, desired);
    }

    public static int VisibleRowCount(float panelHeight)
    {
        float viewport = ListViewportHeight(panelHeight);
        if (viewport <= 0f) return 0;
        return Math.Max(0, (int)Math.Floor((viewport + RowGap) / (RowHeight + RowGap)));
    }

    public static int MaxScrollRow(int adapterCount, float panelHeight)
        => Math.Max(0, adapterCount - VisibleRowCount(panelHeight));

    /// <summary>
    /// Height actually occupied by the rows that fit, so the list never clips through
    /// the top few pixels of the next card when more adapters exist than can be shown.
    /// </summary>
    public static float VisibleListHeight(int adapterCount, float panelHeight)
    {
        if (adapterCount <= 0) return EmptyListHeight;
        int visible = VisibleRowCount(panelHeight);
        if (visible <= 0) return 0f;
        float maxListHeight = visible * RowHeight + (visible - 1) * RowGap;
        return Math.Min(ListHeight(adapterCount), maxListHeight);
    }

    public static SKRect RowRect(int dataRow, int scrollRow)
    {
        float top = ListTop + (dataRow - scrollRow) * (RowHeight + RowGap);
        return new SKRect(RowSidePad, top, RowSidePad + RowWidth, top + RowHeight);
    }
}
