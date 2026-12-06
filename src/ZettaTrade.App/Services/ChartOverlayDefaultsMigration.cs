namespace ZettaTrade.App.Services;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Livery.Contracts;
using Microsoft.Extensions.Logging;
using ZettaTrade.Core.Interfaces;

/// <summary>
/// The one-time quiet-defaults migration for the chart overlays (T-268):
/// before the change a fresh profile opened candles, VWAP, the volume
/// profile and all three session analytics overlays; the reviewed default
/// is candles + VWAP alone. A stored value that still equals the old
/// default (<c>true</c>) is flipped off; an explicit <c>false</c> and an
/// absent key stay untouched (the shipped default already answers them).
/// The applied revision marks the pass, so a later launch never rewrites a
/// choice the user made after the upgrade.
/// </summary>
public sealed class ChartOverlayDefaultsMigration : IAsyncInitializable
{
    #region Constants

    /// <summary>
    /// The overlay keys whose old default was <c>true</c> and whose new
    /// default is <c>false</c>. VWAP is not here: it stays on by default.
    /// </summary>
    private static readonly IReadOnlyList<string> QuietedOverlayKeys =
    [
        UiSettingsKeys.ChartShowVolumeProfile,
        UiSettingsKeys.ChartShowSessionOpens,
        UiSettingsKeys.ChartShowSessionRange,
        UiSettingsKeys.ChartShowSessionShading,
    ];

    #endregion Constants

    #region Private Fields

    private readonly ISettingsService _settings;
    private readonly ILogger<ChartOverlayDefaultsMigration> _logger;

    #endregion Private Fields

    #region Constructor

    /// <summary>Create the migration over the settings store and its logger.</summary>
    /// <param name="settings">The app settings service the overlay keys live in.</param>
    /// <param name="logger">The migration's logger.</param>
    public ChartOverlayDefaultsMigration(
        ISettingsService settings,
        ILogger<ChartOverlayDefaultsMigration> logger)
    {
        _settings = settings ?? throw new System.ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new System.ArgumentNullException(nameof(logger));
    }

    #endregion Constructor

    #region IAsyncInitializable

    /// <summary>
    /// Apply the quiet overlay defaults once, then mark the revision. The
    /// walk must resolve this service before the chart ViewModel so the
    /// flips are on disk before the overlay restores read them.
    /// </summary>
    /// <param name="ct">The startup walk's cancellation token.</param>
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        var revision = await _settings.GetAsync(
            UiSettingsKeys.Section,
            UiSettingsKeys.UiDefaultsRevision,
            0);

        if (revision >= UiSettingsKeys.CurrentUiDefaultsRevision)
        {
            return;
        }

        if (revision < 1)
        {
            var flipped = 0;
            foreach (var key in QuietedOverlayKeys)
            {
                var stored = await _settings.GetAsync<bool?>(
                    UiSettingsKeys.Section,
                    key,
                    null);

                // Absent: the new default answers it. False: an explicit
                // choice that already matches the new default. Only the old
                // default's true is a value the upgrade owns.
                if (stored is not true)
                {
                    continue;
                }

                await _settings.SetAsync(UiSettingsKeys.Section, key, false);
                flipped++;
            }

            _logger.LogInformation(
                "Quiet chart-overlay defaults applied: {Flipped} stored overlay choices migrated",
                flipped);
        }

        await _settings.SetAsync(
            UiSettingsKeys.Section,
            UiSettingsKeys.UiDefaultsRevision,
            UiSettingsKeys.CurrentUiDefaultsRevision);
    }

    #endregion IAsyncInitializable
}
