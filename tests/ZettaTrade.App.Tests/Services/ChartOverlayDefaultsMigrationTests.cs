namespace ZettaTrade.App.Tests.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using ZettaTrade.App;
using ZettaTrade.App.Services;
using ZettaTrade.Core.Interfaces;

/// <summary>
/// The quiet-defaults migration matrix (T-268): a stored value that still
/// equals the old default flips off exactly once, an explicit false and an
/// absent key stay untouched, and the applied revision stops every later
/// pass from rewriting a choice made after the upgrade.
/// </summary>
public sealed class ChartOverlayDefaultsMigrationTests
{
    /// <summary>The four overlay keys the migration owns (VWAP stays on).</summary>
    private static readonly string[] QuietedKeys =
    [
        UiSettingsKeys.ChartShowVolumeProfile,
        UiSettingsKeys.ChartShowSessionOpens,
        UiSettingsKeys.ChartShowSessionRange,
        UiSettingsKeys.ChartShowSessionShading,
    ];

    [Fact]
    public void TheShippedOverlayDefaults_AreCandlesAndVwapAlone()
    {
        UiSettingsKeys.DefaultChartShowVwap.Should().BeTrue("VWAP is the one overlay a fresh profile keeps");
        QuietedKeys.Should().OnlyContain(
            key => key.Length > 0,
            "the quieted keys are named");
        UiSettingsKeys.DefaultChartShowVolumeProfile.Should().BeFalse();
        UiSettingsKeys.DefaultChartShowSessionOpens.Should().BeFalse();
        UiSettingsKeys.DefaultChartShowSessionRange.Should().BeFalse();
        UiSettingsKeys.DefaultChartShowSessionShading.Should().BeFalse();
    }

    [Fact]
    public async Task TheOldDefaults_FlipOffOnceAndMarkTheRevision()
    {
        var settings = new MemorySettings();
        settings.Seed(UiSettingsKeys.UiDefaultsRevision, 0);
        foreach (var key in QuietedKeys)
        {
            settings.Seed(key, true);
        }

        var migration = CreateMigration(settings);
        await migration.InitializeAsync();

        settings.Writes.Should().Contain(
            (UiSettingsKeys.Section, UiSettingsKeys.UiDefaultsRevision, UiSettingsKeys.CurrentUiDefaultsRevision, typeof(int)),
            "the pass marks the revision it applied");
        foreach (var key in QuietedKeys)
        {
            settings.Writes.Should().Contain(
                (UiSettingsKeys.Section, key, false, typeof(bool)),
                "the stored old default on {0} flips off", key);
        }

        settings.Writes.Count(write => write.Key == UiSettingsKeys.UiDefaultsRevision)
            .Should().Be(1, "the revision is written once");
    }

    [Fact]
    public async Task AnExplicitOffAndAnAbsentKey_AreNotRewritten()
    {
        var settings = new MemorySettings();
        settings.Seed(UiSettingsKeys.UiDefaultsRevision, 0);
        settings.Seed(UiSettingsKeys.ChartShowVolumeProfile, false);
        // The session opens key stays absent: a fresh-install shape.
        settings.Seed(UiSettingsKeys.ChartShowSessionRange, true);
        settings.Seed(UiSettingsKeys.ChartShowSessionShading, true);

        var migration = CreateMigration(settings);
        await migration.InitializeAsync();

        var overlayWrites = settings.Writes
            .Where(write => write.Key != UiSettingsKeys.UiDefaultsRevision)
            .ToList();

        overlayWrites.Should().OnlyContain(write => Equals(write.Value, false));
        overlayWrites.Select(write => write.Key).Should().BeEquivalentTo(
            new[] { UiSettingsKeys.ChartShowSessionRange, UiSettingsKeys.ChartShowSessionShading },
            "only the stored old defaults flip; the explicit false and the absent key stay");
    }

    [Fact]
    public async Task AMarkedRevision_SkipsTheWholePass()
    {
        var settings = new MemorySettings();
        settings.Seed(UiSettingsKeys.UiDefaultsRevision, UiSettingsKeys.CurrentUiDefaultsRevision);
        settings.Seed(UiSettingsKeys.ChartShowVolumeProfile, true);

        var migration = CreateMigration(settings);
        await migration.InitializeAsync();

        settings.Writes.Should().BeEmpty("an applied revision owns no rewrite");
    }

    [Fact]
    public async Task AQuietProfile_OnlyMarksTheRevision()
    {
        var settings = new MemorySettings();

        var migration = CreateMigration(settings);
        await migration.InitializeAsync();

        settings.Writes.Should().ContainSingle()
            .Which.Should().Be((UiSettingsKeys.Section, UiSettingsKeys.UiDefaultsRevision, UiSettingsKeys.CurrentUiDefaultsRevision, typeof(int)));
    }

    private static ChartOverlayDefaultsMigration CreateMigration(MemorySettings settings) =>
        new(settings, NullLogger<ChartOverlayDefaultsMigration>.Instance);

    /// <summary>
    /// The in-memory settings store the matrix drives: typed reads over the
    /// seeded values and a write receipt (key, value, the value's type) the
    /// facts inspect.
    /// </summary>
    private sealed class MemorySettings : ISettingsService
    {
        private readonly Dictionary<(string Section, string Key), object?> _values = [];

        public List<(string Section, string Key, object? Value, Type ValueType)> Writes { get; } = [];

        public IObservable<SettingsChange> Changes => Observable.Empty<SettingsChange>();

        public void Seed(string key, object? value) =>
            _values[(UiSettingsKeys.Section, key)] = value;

        public Task<T> GetAsync<T>(string section, string key, T defaultValue = default!)
        {
            if (!_values.TryGetValue((section, key), out var value) || value is null)
            {
                return Task.FromResult(defaultValue);
            }

            try
            {
                return Task.FromResult((T)value);
            }
            catch (InvalidCastException)
            {
                return Task.FromResult(defaultValue);
            }
        }

        public Task SetAsync<T>(string section, string key, T value)
        {
            _values[(section, key)] = value;
            Writes.Add((section, key, value, typeof(T)));
            return Task.CompletedTask;
        }

        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task ReloadAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
