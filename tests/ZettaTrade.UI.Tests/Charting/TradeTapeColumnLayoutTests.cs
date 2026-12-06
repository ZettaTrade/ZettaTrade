namespace ZettaTrade.UI.Tests.Charting;

using FluentAssertions;
using Xunit;
using ZettaTrade.UI.Charting;

/// <summary>
/// The trade-tape column plan (T-271): the price and size anchors always
/// keep a real gutter, and the time column steps down from the full clock
/// to the compact hours/minutes — then out entirely — as the tape narrows,
/// so two columns can never share a pixel.
/// </summary>
public sealed class TradeTapeColumnLayoutTests
{
    #region Test Data

    private const float TimeWidth = 45;
    private const float CompactTimeWidth = 25;
    private const float PriceWidth = 60;
    private const float SizeWidth = 50;

    #endregion

    #region Modes

    [Fact]
    public void Plan_AtTheDefaultWidth_KeepsTheFullClock()
    {
        var columns = TradeTapeColumnLayout.Plan(
            240, TimeWidth, CompactTimeWidth, PriceWidth, SizeWidth);

        columns.Mode.Should().Be(TradeTapeColumnsMode.FullTime);
        columns.ShowsTime.Should().BeTrue();
        columns.UsesCompactTime.Should().BeFalse();
    }

    [Fact]
    public void Plan_WhenTheFullClockDoesNotFit_DropsToTheCompactClock()
    {
        var columns = TradeTapeColumnLayout.Plan(
            175, TimeWidth, CompactTimeWidth, PriceWidth, SizeWidth);

        columns.Mode.Should().Be(TradeTapeColumnsMode.CompactTime);
        columns.ShowsTime.Should().BeTrue();
        columns.UsesCompactTime.Should().BeTrue();
    }

    [Fact]
    public void Plan_WhenEvenTheCompactClockDoesNotFit_ShowsPriceAndSizeOnly()
    {
        var columns = TradeTapeColumnLayout.Plan(
            160, TimeWidth, CompactTimeWidth, PriceWidth, SizeWidth);

        columns.Mode.Should().Be(TradeTapeColumnsMode.PriceAndSize);
        columns.ShowsTime.Should().BeFalse();
    }

    [Fact]
    public void Plan_AtTheMinimumWidthWithTheReportedValues_KeepsAGutter()
    {
        // The user report (T-271): the 160 px minimum with a 1548.00 price
        // and a five-digit size used to print "12:00:241548.00".
        var columns = TradeTapeColumnLayout.Plan(
            160, timeWidth: 47, compactTimeWidth: 27, priceWidth: 43, sizeWidth: 43);

        columns.Mode.Should().Be(TradeTapeColumnsMode.CompactTime);

        var priceLeft = columns.PriceRight - 43;
        var timeRight = TradeTapeColumnLayout.PaddingPx + 27;
        timeRight.Should().BeLessThanOrEqualTo(
            priceLeft - TradeTapeColumnLayout.GapPx,
            "the compact clock still keeps a full gutter before the price");
    }

    #endregion

    #region Invariants

    [Fact]
    public void Plan_AcrossTheWidthRange_NeverLetsTwoColumnsShareAPixel()
    {
        for (var width = 160f; width <= 320f; width += 4f)
        {
            var columns = TradeTapeColumnLayout.Plan(
                width, TimeWidth, CompactTimeWidth, PriceWidth, SizeWidth);

            columns.SizeRight.Should().Be(width - TradeTapeColumnLayout.PaddingPx);
            columns.PriceRight.Should().BeLessThanOrEqualTo(
                columns.SizeRight - SizeWidth - TradeTapeColumnLayout.GapPx,
                "the size anchor must clear the price by the full gutter at {0} px", width);

            if (!columns.ShowsTime)
            {
                continue;
            }

            var timeWidth = columns.UsesCompactTime ? CompactTimeWidth : TimeWidth;
            var priceLeft = columns.PriceRight - PriceWidth;
            var timeRight = TradeTapeColumnLayout.PaddingPx + timeWidth;
            timeRight.Should().BeLessThanOrEqualTo(
                priceLeft - TradeTapeColumnLayout.GapPx,
                "the {0} clock must clear the price by the full gutter at {1} px",
                columns.Mode,
                width);
        }
    }

    #endregion

    #region Compact Clock

    [Theory]
    [InlineData("12:00:24", "12:00")]
    [InlineData("23:59:59", "23:59")]
    [InlineData("12:00", "12:00")]
    public void CompactClock_TrimsOnlyTheSeconds(string clock, string expected)
    {
        TradeTapeColumnLayout.CompactClock(clock).Should().Be(expected);
    }

    #endregion
}
