namespace ZettaTrade.App.Tests.Views;

using System;
using System.IO;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

/// <summary>
/// The compact chart header pins (T-268): the old wrapped band is gone —
/// the header is a two-row composition whose six visible controls carry
/// the workspace read (symbol, price, time frame) and fold every rare
/// action into flyouts (the chart menu, the overlays summary, the overflow
/// and the drawing tools). The panel heads keep riding the Livery scaffold
/// (T-160) and every icon-only control keeps its automation name.
/// </summary>
public sealed class ChartToolbarPinsTests
{
    private static readonly string RepoRoot = FindRepositoryRoot();

    /// <summary>The chart panel source, normalized to LF.</summary>
    private static string ChartPanelXaml =>
        File.ReadAllText(Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views", "Panels", "ChartPanelView.axaml"))
            .Replace("\r\n", "\n");

    /// <summary>The main window source, normalized to LF.</summary>
    private static string MainWindowXaml =>
        File.ReadAllText(Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views", "MainWindow.axaml"))
            .Replace("\r\n", "\n");

    /// <summary>The order book panel source, normalized to LF.</summary>
    private static string BookPanelXaml =>
        File.ReadAllText(Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views", "Panels", "OrderBookPanelView.axaml"))
            .Replace("\r\n", "\n");

    [Fact]
    public void TheCompactHeader_KeepsSixVisibleControls_InTwoRows()
    {
        var source = ChartPanelXaml;
        var header = HeaderBlock(source);

        header.Should().Contain(
            "RowDefinitions=\"Auto,Auto\"",
            "the header folds onto at most two rows — no third row may return");
        header.Should().NotContain(
            "WrapPanel",
            "the old wrap band is gone: the header is a fixed two-row composition");

        // The six controls the header spends its width on: the symbol chip,
        // the time frame picker, the chart menu, the overlays summary, the
        // overflow and the drawing tools. The price read is text, not a
        // control. Everything else lives inside the flyouts.
        foreach (var name in new[]
                 {
                     "SymbolChipButton", "TimeFramePicker", "ChartMenuButton",
                     "OverlaysButton", "ChartOverflowButton", "DrawingToolsButton",
                 })
        {
            header.Should().Contain(
                $"x:Name=\"{name}\"",
                "the compact header keeps the {0} control on its surface", name);
        }

        Regex.Matches(header, "x:Name=\"(SymbolChipButton|TimeFramePicker|ChartMenuButton|OverlaysButton|ChartOverflowButton|DrawingToolsButton)\"")
            .Should().HaveCount(6, "the acceptance allows at most eight visible header controls");
    }

    [Fact]
    public void TheDrawingTools_FoldUnderOneArmedFlyout()
    {
        var source = ChartPanelXaml;

        // Two icon buttons carry the header's folded actions: the overflow
        // and the drawing tools. The overlay toggles stay text rows inside
        // their flyout.
        Regex.Matches(source, "Classes=\"icon\"")
            .Should().HaveCount(2, "the overflow and the drawing tools are the header's icon family");

        var block = IconBlock(source, "Chart.Tools");
        block.Should().Contain(
            "Classes.on=\"{Binding IsAnyDrawingToolActive}\"",
            "the tools button arms through the shared .on class while a placement tool stands");
        block.Should().Contain(
            "<Button.Flyout>",
            "the six tools fold under the button's own flyout");
        block.Should().Contain(
            "<MenuFlyout>",
            "the tools ride a menu flyout");
        block.Should().Contain(
            "StrokeThickness=\"1.5\"",
            "the tools glyph keeps the strip's stroke weight");
        source.Should().Contain(
            "<Style Selector=\"Button#DrawingToolsButton Path\">",
            "the tools glyph draws like the strip's: an explicit palette stroke, no inheritance chain");
        source.Should().Contain(
            "<Style Selector=\"Button#DrawingToolsButton.on Path\">",
            "the armed tools glyph answers in the accent ink");

        foreach (var (tool, parameter) in new[]
                 {
                     ("Chart.Tool.TrendLine", "TrendLine"),
                     ("Chart.Tool.Level", "HorizontalLevel"),
                     ("Chart.Tool.Fib", "FibRetracement"),
                     ("Chart.Tool.Zone", "Zone"),
                     ("Chart.Tool.Text", "Text"),
                     ("Chart.Tool.Measure", "Measure"),
                 })
        {
            block.Should().Contain(
                $"Header=\"{{loc:Localized {tool}}}\"",
                "the {0} item keeps its caption as the menu header", tool);
            block.Should().Contain(
                $"CommandParameter=\"{{x:Static tools:ChartDrawingTool.{parameter}}}\"",
                "the {0} item names its placement tool", tool);
        }

        block.Should().Contain(
            "Header=\"{loc:Localized Chart.Drawing.Delete}\"",
            "the selected drawing's removal rides the tools flyout");
        block.Should().Contain(
            "Command=\"{Binding DeleteSelectedDrawingCommand}\"",
            "the delete item rides the same removal route the Delete key names");

        // The text copies are gone: the tools' captions print nowhere —
        // the menu headers + the button name carry them now.
        foreach (var tool in new[]
                 {
                     "Chart.Tool.TrendLine", "Chart.Tool.Level", "Chart.Tool.Fib",
                     "Chart.Tool.Zone", "Chart.Tool.Text", "Chart.Tool.Measure",
                 })
        {
            source.Should().NotContain(
                $"Content=\"{{loc:Localized {tool}}}\"",
                "the {0} caption is a menu header now, never a printed label", tool);
        }
    }

    [Fact]
    public void TheExportsAndTemplates_GatherUnderTheOverflowFlyout()
    {
        var source = ChartPanelXaml;

        // Two flyouts gather the header's multi-action affordances: the
        // overflow (exports, templates, compare) and the drawing tools.
        Regex.Matches(source, "<MenuFlyout>")
            .Should().HaveCount(2, "the overflow and the tools each gather under ONE flyout");

        var block = IconBlock(source, "Chart.More");
        block.Should().Contain(
            "<Button.Flyout>",
            "the overflow flyout rides the button itself");

        foreach (var (key, command) in new[]
                 {
                     ("Chart.ExportCandlesCsv", "ExportCandlesCommand"),
                     ("Chart.ExportPng", "ExportPngCommand"),
                     ("Chart.ExportVisibleCsv", "ExportVisibleCandlesCommand"),
                     ("Chart.Compare", "CompareCommand"),
                 })
        {
            block.Should().Contain(
                $"Header=\"{{loc:Localized {key}}}\"",
                "the {0} action keeps its caption as the item's header", key);
            block.Should().Contain(
                $"Command=\"{{Binding {command}}}\"",
                "the {0} action keeps its command — a flyout item that does nothing is a lie", key);
        }

        // The templates (T-202): the static save item and the lazy rows
        // stay primary-only, now inside the overflow.
        block.Should().Contain(
            "Command=\"{Binding Templates.SaveCommand}\"",
            "the static save item rides the manager's save command");
        block.Should().Contain(
            "ItemsSource=\"{Binding Templates.Rows}\"",
            "the rows bind the manager's collection (materialized on the flyout's open, the startup-noise pin stays safe)");
        block.Should().Contain(
            "x:DataType=\"vm:ChartTemplateRow\"",
            "the row template carries its typed root");
        block.Should().Contain(
            "x:DataType=\"vm:ChartTemplateAction\"",
            "the action template carries its typed root");
        block.Should().Contain(
            "Header=\"{Binding Header}\"",
            "the per-row action binds its header");
        block.Should().Contain(
            "Command=\"{Binding Command}\"",
            "the per-row action binds its command");

        // The text copies are gone: the header's export row is one icon.
        foreach (var key in new[] { "Chart.ExportCandlesCsv", "Chart.ExportPng", "Chart.ExportVisibleCsv" })
        {
            source.Should().NotContain(
                $"Content=\"{{loc:Localized {key}}}\"",
                "the {0} text button folded into the flyout", key);
        }
    }

    [Fact]
    public void ThePanelHeads_RideTheSharedScaffold()
    {
        // The tape head: the scaffold owns the grammar — the head is the
        // scaffold DockPanel with the right-docked Clear action and the
        // bare title TextBlock (the treatment lives in the kit).
        MainWindowXaml.Should().Contain(
            "<DockPanel Grid.Row=\"0\" Classes=\"panel-header\">",
            "the tape head rides the kit scaffold");
        MainWindowXaml.Should().Contain(
            "<TextBlock Text=\"{loc:Localized Tape.Title}\"",
            "the tape title carries no hand-typed treatment — the scaffold's descendant rule owns it");
        MainWindowXaml.Should().Contain(
            "TextTrimming=\"CharacterEllipsis\"",
            "the title ellipsizes at the 160 px minimum column instead of painting over the header actions");
        MainWindowXaml.Should().NotContain(
            "Margin=\"8,0,4,4\"",
            "the tape head's hand margin is gone — the scaffold's padding grammar owns the inset");
        Regex.Matches(MainWindowXaml, "Classes=\"panel-header\"")
            .Should().HaveCount(1, "the tape head is the window's only scaffold host (the tabs ride the title class)");

        // The tab captions ride the title treatment alone: the tab chrome
        // keeps its own geometry.
        MainWindowXaml.Should().Contain(
            "<TextBlock Classes=\"panel-title\"\n                                               Text=\"{loc:Localized Watch.Title}\" />",
            "the watch tab caption rides the shared title treatment");
        MainWindowXaml.Should().Contain(
            "<TextBlock Classes=\"panel-title\"\n                                               Text=\"{loc:Localized Heatmap.Title}\" />",
            "the heat tab caption rides the shared title treatment");
        MainWindowXaml.Should().NotContain(
            "Header=\"{loc:Localized Watch.Title}\"",
            "the watch tab's caption is the scaffold's title class now");
        MainWindowXaml.Should().NotContain(
            "Header=\"{loc:Localized Heatmap.Title}\"",
            "the heat tab's caption is the scaffold's title class now");

        // The book panel: the one head rides the scaffold and the ladder /
        // depth tabs ride the title treatment (T-268 folds the depth chart
        // into a tab).
        Regex.Matches(BookPanelXaml, "Classes=\"panel-header\"")
            .Should().HaveCount(1, "the book's head adopts the scaffold");
        BookPanelXaml.Should().Contain(
            "<TextBlock Text=\"{loc:Localized OrderBook.Title}\" />",
            "the book title carries no hand-typed treatment");
        BookPanelXaml.Should().NotContain(
            "Margin=\"8,0,0,4\"",
            "the book captions' hand margins are gone");
        Regex.Matches(BookPanelXaml, "Classes=\"panel-title\"")
            .Should().HaveCount(2, "the ladder and depth tab captions ride the title treatment");

        // The signal rail head: the scaffold over the host Border's own
        // planar padding (which stays the rows' inset). The head's text is
        // the collapse summary (T-268), never a hand-typed title.
        Regex.Matches(ChartPanelXaml, "Classes=\"panel-header\"")
            .Should().HaveCount(1, "the rail head adopts the scaffold");
        ChartPanelXaml.Should().NotContain(
            "Margin=\"4,2,0,6\"",
            "the rail head's hand margin is gone");
        ChartPanelXaml.Should().Contain(
            "<TextBlock Text=\"{Binding HeaderText}\" />",
            "the rail head prints the collapse summary");
    }

    [Fact]
    public void EveryIconControl_CarriesItsName_AndTheItemsCarryTheirHeaders()
    {
        var source = ChartPanelXaml;

        // The icon-only controls: the overflow and the drawing tools, each
        // named exactly once. The symbol chip, the overlays summary and the
        // chart menu are named through their tooltip keys.
        foreach (var key in new[]
                 {
                     "Chart.More", "Chart.Tools",
                     "Chart.SymbolChip.Tip", "Chart.Overlays.Tip", "Chart.Menu",
                 })
        {
            Regex.Matches(source, $"AutomationProperties.Name=\"{{loc:Localized {key}}}\"")
                .Should().HaveCount(
                    1,
                    "the {0} control is named exactly once — the a11y lane's per-control pin",
                    key);
        }

        // The flyout's items carry their header captions (a menu item's
        // header text is what assistive tech reads): the three export
        // items, the templates' static save item and the six tools.
        Regex.Matches(source, "Header=\"{loc:Localized Chart\\.Export")
            .Should().HaveCount(3, "the three items name themselves through their headers");
        Regex.Matches(source, "Header=\"{loc:Localized Chart\\.Templates\\.Save\\}\"")
            .Should().HaveCount(1, "the templates' static save item names itself through its header");
        Regex.Matches(source, "Header=\"{loc:Localized Chart\\.Tool\\.")
            .Should().HaveCount(6, "the six placement tools name themselves through their headers");
    }

    /// <summary>
    /// The named compact header block: from the ChartHeader opening tag to
    /// its close — the surface the acceptance's control budget measures.
    /// </summary>
    private static string HeaderBlock(string source)
    {
        var openIndex = source.IndexOf("x:Name=\"ChartHeader\"", StringComparison.Ordinal);
        openIndex.Should().BePositive("the compact header keeps its named surface");
        var closeIndex = source.IndexOf("<!-- Export failure -->", openIndex, StringComparison.Ordinal);
        closeIndex.Should().BeGreaterThan(openIndex, "the header closes before the export-failure line");
        return source[openIndex..closeIndex];
    }

    /// <summary>
    /// Extract one icon button's element block: from its
    /// <c>AutomationProperties.Name</c> line back to the opening
    /// "Button" tag and forward to the element close — the block the
    /// per-control facts read.
    /// </summary>
    private static string IconBlock(string source, string nameKey)
    {
        var nameMarker = $"AutomationProperties.Name=\"{{loc:Localized {nameKey}}}\"";
        var nameIndex = source.IndexOf(nameMarker, StringComparison.Ordinal);
        nameIndex.Should().BePositive($"the {nameKey} control must be named in the panel");

        var openIndex = source.LastIndexOf("<Button", nameIndex, StringComparison.Ordinal);
        openIndex.Should().BePositive($"the {nameKey} control must open before its name");
        var closeIndex = source.IndexOf("</Button>", nameIndex, StringComparison.Ordinal);
        closeIndex.Should().BeGreaterThan(nameIndex, $"the {nameKey} control must close after its name");

        return source[openIndex..closeIndex];
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ZettaTrade.slnx")))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull("the test must run inside a ZettaTrade repository checkout");
        return directory!.FullName;
    }
}
