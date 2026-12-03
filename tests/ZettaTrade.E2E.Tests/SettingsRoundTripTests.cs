namespace ZettaTrade.E2E.Tests;

using System.IO;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FluentAssertions;
using Xunit;

/// <summary>
/// The settings round-trip over the REAL process (T-176): a flip in the
/// settings dialog, applied through the explicit Save route, survives
/// into the persisted store - asserted on the settings file itself (the
/// store is the round-trip's contract; the sandbox is disposable, so the
/// flip needs no restore).
/// </summary>
[Collection("E2E")]
public sealed class SettingsRoundTripTests
{
    private readonly E2EAppFixture _app;

    public SettingsRoundTripTests(E2EAppFixture app) => _app = app;

    [WindowsFact]
    public void TheSettingsDialog_SavePersistsTheFlippedChoice()
    {
        var window = _app.MainWindow!;
        _app.BringToFront(window);

        Keyboard.TypeSimultaneously(VirtualKeyShort.LCONTROL, VirtualKeyShort.OEM_COMMA);
        var settings = _app.FindTopLevelWindowById("SettingsWindow");
        settings.Should().NotBeNull("the hotkey opens the settings dialog");

        // T-267 moved the default to the rail's first category (General) and
        // put the update check on that page, so the round-trip flips a
        // control of the default page itself. The rail walk across all six
        // categories is the headless rail test's job; this test only proves
        // that the first category is open and that Save persists.
        var generalTab = _app.FindDescendantById(settings!, "GeneralTab");
        generalTab.Should().NotBeNull("the rail's first category renders");
        generalTab!.Patterns.SelectionItem.IsSupported.Should().BeTrue(
            "a rail tab exposes the selection item pattern");
        generalTab.Patterns.SelectionItem.Pattern.IsSelected.Value.Should().BeTrue(
            "the dialog opens on the first category — General, not appearance");

        var updateCheck = _app.FindDescendantById(settings!, "UpdateCheckEnabledCheckBox");
        updateCheck.Should().NotBeNull(
            "the updates card renders on the default page without a rail click");
        updateCheck!.Click();

        var save = _app.FindDescendantById(settings!, "SaveButton");
        save.Should().NotBeNull("the save route is the dialog's only persistence");
        save!.Patterns.Invoke.Pattern.Invoke();
        _app.WaitForTopLevelWindowGone("SettingsWindow")
            .Should().BeTrue("the save applies and leaves the dialog");

        var settingsJson = File.ReadAllText(Path.Combine(_app.SandboxDir, "config", "appsettings.json"));
        settingsJson.Should().Contain(
            "\"UpdateCheck\": false",
            "the flipped update check persisted into the settings store");
    }
}
