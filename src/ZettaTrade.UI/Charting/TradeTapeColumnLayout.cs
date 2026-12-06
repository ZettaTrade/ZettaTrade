namespace ZettaTrade.UI.Charting;

/// <summary>
/// The horizontal plan of one trade-tape page: which of the three columns
/// fit at the current width and where the right-aligned price and size
/// anchors sit. The time column is the degree of freedom — the full clock
/// first, the compact hours/minutes when the price would otherwise touch
/// it, and no clock at all when even that does not fit — so the price and
/// size always keep a real gutter between them (T-271).
/// </summary>
public static class TradeTapeColumnLayout
{
    /// <summary>Horizontal padding at the tape's edges.</summary>
    public const float PaddingPx = 8;

    /// <summary>The gutter between two neighbouring columns.</summary>
    public const float GapPx = 10;

    /// <summary>The length of the compact clock ("HH:mm").</summary>
    public const int CompactTimeLength = 5;

    /// <summary>
    /// Plan the columns for <paramref name="width"/>. The measured widths
    /// come from the render face; the price and size anchors keep a full
    /// <see cref="GapPx"/> gutter, and the time only draws while its own
    /// text still clears that gutter.
    /// </summary>
    public static TradeTapeColumns Plan(
        float width,
        float timeWidth,
        float compactTimeWidth,
        float priceWidth,
        float sizeWidth)
    {
        var sizeRight = width - PaddingPx;
        var priceRight = sizeRight - sizeWidth - GapPx;
        var priceLeft = priceRight - priceWidth;

        if (PaddingPx + timeWidth + GapPx <= priceLeft)
        {
            return new TradeTapeColumns(TradeTapeColumnsMode.FullTime, priceRight, sizeRight);
        }

        if (PaddingPx + compactTimeWidth + GapPx <= priceLeft)
        {
            return new TradeTapeColumns(TradeTapeColumnsMode.CompactTime, priceRight, sizeRight);
        }

        return new TradeTapeColumns(TradeTapeColumnsMode.PriceAndSize, priceRight, sizeRight);
    }

    /// <summary>Trim a full "HH:mm:ss" clock to the compact "HH:mm".</summary>
    public static string CompactClock(string clock) =>
        clock.Length > CompactTimeLength ? clock[..CompactTimeLength] : clock;
}

/// <summary>Which clock the time column shows at the current width.</summary>
public enum TradeTapeColumnsMode
{
    /// <summary>The full "HH:mm:ss" clock fits beside the price.</summary>
    FullTime,

    /// <summary>Only the "HH:mm" clock fits beside the price.</summary>
    CompactTime,

    /// <summary>The clock does not fit; the tape shows price and size only.</summary>
    PriceAndSize,
}

/// <summary>
/// The planned anchors: the price and size are right-aligned at their
/// anchors, the time always starts at <see cref="TradeTapeColumnLayout.PaddingPx"/>.
/// </summary>
public readonly record struct TradeTapeColumns(
    TradeTapeColumnsMode Mode,
    float PriceRight,
    float SizeRight)
{
    /// <summary>Whether the time column draws at all.</summary>
    public bool ShowsTime => Mode != TradeTapeColumnsMode.PriceAndSize;

    /// <summary>Whether the time column carries the compact clock.</summary>
    public bool UsesCompactTime => Mode == TradeTapeColumnsMode.CompactTime;
}
