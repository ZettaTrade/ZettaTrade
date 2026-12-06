namespace ZettaTrade.App.Tests.Views;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;
using ZettaTrade.UI.Resources;

/// <summary>
/// The accessibility source pins (T-110): the views have no headless render
/// harness, so the wiring rides the source-of-truth files exactly like the
/// chrome pins. Together with the live peer facts (the widget peers) this
/// certifies the acceptance — every advertised control is reachable and
/// named without a mouse: the palette's picker and the chat's input are
/// named, the equity curves are named per window, and every accessibility
/// string resolves in BOTH cultures. The shared-themes facts (the title-bar
/// strip buttons' automation names, the focus indicators) moved home to the
/// Livery repo's own suite with the split (T-130).
/// </summary>
public sealed class AccessibilityPinsTests
{
    private static readonly string RepoRoot = FindRepositoryRoot();

    private static string MainWindowXaml =>
        File.ReadAllText(Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views", "MainWindow.axaml"));

    private static string SettingsXaml =>
        File.ReadAllText(Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views", "SettingsWindow.axaml"));

    private static string AssistantPanelXaml =>
        File.ReadAllText(Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views", "Panels", "AssistantPanelView.axaml"));

    [Fact]
    public void ThePalettePicker_AndTheChatInput_CarryTheirNames()
    {
        var source = MainWindowXaml;

        source.Should().Contain(
            "AutomationProperties.Name=\"{loc:Localized Chart.A11ySymbolPicker}\"",
            "the palette's query box is the picker's advertised control");

        // The chat input moved into the detachable assistant panel (T-103);
        // the name rides the panel's own view — the hotkey focus route
        // lands there whatever window hosts the panel.
        AssistantPanelXaml.Should().Contain(
            "AutomationProperties.Name=\"{loc:Localized AI.Chat.InputName}\"",
            "the chat input is named — the hotkey focus route lands there");
    }

    [Fact]
    public void ThePaletteRows_CarryTheirComposedNames()
    {
        MainWindowXaml.Should().Contain(
            "AutomationProperties.Name=\"{Binding AutomationName}\"",
            "the palette's rows read their composed names — a screen reader " +
            "reads a symbol entry, never the record's ToString dump (T-143)");
    }

    [Fact]
    public void BothEquityWindows_NameTheirCurve()
    {
        File.ReadAllText(Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views", "BacktestWindow.axaml"))
            .Should().Contain(
                "AutomationProperties.Name=\"{loc:Localized Backtest.A11yEquity}\"",
                "the backtest equity curve is canvas-drawn and window-named");

        File.ReadAllText(Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views", "TradeStatsWindow.axaml"))
            .Should().Contain(
                "AutomationProperties.Name=\"{loc:Localized Stats.A11yEquity}\"",
                "the trade-stats equity curve is canvas-drawn and window-named");
    }

    [Fact]
    public void TheWatchlistIconControls_CarryTheirNames()
    {
        // The watchlist's list-management toolbar (T-196, moved to the
        // settings workspace in T-268): every icon-only control carries its
        // caption as the automation name — the icon-only controls' names
        // never ride their tooltips.
        foreach (var key in new[]
                 {
                     "Watch.NewList", "Watch.RenameList", "Watch.DeleteList",
                     "Watch.ListEditor.Confirm", "Watch.ListEditor.Cancel",
                 })
        {
            SettingsXaml.Should().Contain(
                $"AutomationProperties.Name=\"{{loc:Localized {key}}}\"",
                "'{0}' names an icon-only watchlist control", key);
        }

        // The row actions stay on the main window's watchlist surface; the
        // reorder/remove pair now rides the row overflow menu (T-268), so
        // their menu headers carry the captions.
        MainWindowXaml.Should().Contain(
            "AutomationProperties.Name=\"{loc:Localized Watch.AddSymbol}\"",
            "'Watch.AddSymbol' names the icon-only add control");
        foreach (var key in new[] { "Watch.MoveRowUp", "Watch.MoveRowDown", "Watch.RemoveRow" })
        {
            MainWindowXaml.Should().Contain(
                $"Header=\"{{loc:Localized {key}}}\"",
                "'{0}' names its menu item through the header", key);
        }
    }

    /// <summary>
    /// Every icon-only button in every view carries an automation name:
    /// the source walk covers the views the per-control pins above do not
    /// name one by one, so a new glyph button cannot ship unnamed (T-269).
    /// </summary>
    [Fact]
    public void EveryIconOnlyButton_CarriesItsAutomationName()
    {
        var viewsRoot = Path.Combine(RepoRoot, "src", "ZettaTrade.App", "Views");
        var offenders = new List<string>();

        foreach (var path in Directory.EnumerateFiles(viewsRoot, "*.axaml", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(path);
            foreach (Match match in Regex.Matches(
                         source,
                         "<(?:Button|ToggleButton)\\b[^>]*Classes=\"[^\"]*\\bicon\\b[^\"]*\"[^>]*>",
                         RegexOptions.Singleline))
            {
                if (match.Value.Contains("AutomationProperties.Name", StringComparison.Ordinal))
                {
                    continue;
                }

                var line = source[..match.Index].Count(static character => character == '\n') + 1;
                offenders.Add($"{Path.GetFileName(path)}:{line}");
            }
        }

        offenders.Should().BeEmpty(
            "every icon-only control carries its automation name — a glyph alone is not a name");
    }

    [Fact]
    public void TheCatalog_CarriesEveryA11yKeyInBothCultures()
    {
        foreach (var key in new[]
                 {
                     "Chart.A11ySymbolPicker", "Chart.A11yNoSeries", "Chart.A11ySeries",
                     "Chart.A11yWithCompare",
                     // The palette rows' composed names (T-143): the
                     // symbol-on-exchange base and the two mark qualifiers.
                     "Chart.A11yPalette.RowFormat", "Chart.A11yPalette.Favorite", "Chart.A11yPalette.Recent",
                     "OrderBook.A11yWithSymbol", "OrderBook.A11yDepthWithSymbol",
                     "Tape.A11yWithSymbol", "Backtest.A11yEquity", "Stats.A11yEquity", "AI.Chat.InputName",
                     "Chart.Indicators.A11ySmaInfo", "Chart.Indicators.A11yEmaInfo", "Chart.Indicators.A11yWmaInfo",
                     "Chart.Indicators.A11yRsiInfo", "Chart.Indicators.A11yMacdInfo", "Chart.Indicators.A11yAtrInfo",
                     "Chart.Indicators.A11yBollInfo",
                     // The icon controls' names (T-160): the three drawing
                     // tools and the export flyout carry their captions as
                     // the automation names — the icon-only controls' names
                     // never ride their tooltips.
                     "Chart.Tool.TrendLine", "Chart.Tool.Level", "Chart.Tool.Fib", "Chart.Export",
                     // The watchlist's icon-only controls (T-196): the list
                     // toolbar, the inline editor and the row toolbar.
                     "Watch.NewList", "Watch.RenameList", "Watch.DeleteList",
                     "Watch.ListEditor.Confirm", "Watch.ListEditor.Cancel",
                     "Watch.AddSymbol", "Watch.MoveRowUp", "Watch.MoveRowDown", "Watch.RemoveRow",
                 })
        {
            Strings.ResourceManager.GetString(key, CultureInfo.InvariantCulture)
                .Should().NotBeNullOrEmpty("'{0}' is a user-facing accessibility string", key);
            Strings.ResourceManager.GetString(key, CultureInfo.GetCultureInfo("ru-RU"))
                .Should().NotBeNullOrEmpty("'{0}' must localize into the ru catalog", key);
        }
    }

    /// <summary>
    /// Walk up from the test's base directory to the folder carrying the
    /// solution marker (the chrome pins' walk: tests, gate runners and IDE
    /// runs all execute inside the repository).
    /// </summary>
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
