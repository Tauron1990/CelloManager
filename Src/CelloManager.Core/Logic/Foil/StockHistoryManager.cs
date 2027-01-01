using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Reads the recorded movements and stores how long a booking can be taken back.</summary>
public sealed class StockHistoryManager(SpoolRepository repository, OptionsRepository options, ILogger<StockHistoryManager> logger) : IStockHistoryManager
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "UndoSettings";

    public IObservable<IChangeSet<StockHistoryFoil, EntityId>> Foils => repository.Ledger.Foils;

    public IObservable<UndoSettings> Settings => options.Watch(OptionKey).Select(Read).DistinctUntilChanged();

    public Task<StockMovementPage> GetMovements(StockMovementQuery query) => repository.Ledger.GetMovements(query);

    public async Task<ErrorMessage?> SaveSettings(UndoSettings settings)
    {
        if(settings.FindProblem() is { } problem)
        {
            logger.LogDebug(new EventId(11001, "UndoSettingsRejected"), "The time for taking bookings back was rejected because it is invalid");
            return new ErrorMessage("Rücknahme von Buchungen", problem);
        }

        await options.AddOrUpdate(OptionKey, settings, SerializerContext.Instance.UndoSettings).ConfigureAwait(false);
        logger.LogInformation(new EventId(11000, "UndoSettingsSaved"), "Bookings can be taken back for {Minutes} minutes", settings.Minutes);
        return null;
    }

    // An error must not leave the stream, because it would end the event connection of the browser.
    private UndoSettings Read(Optional<OptionEntry> entry)
    {
        if(!entry.HasValue)
        {
            return UndoSettings.Default;
        }

        try
        {
            if(entry.Value.Deserialize(SerializerContext.Instance.UndoSettings) is { } settings && settings.FindProblem() is null)
            {
                return settings;
            }

            logger.LogWarning(new EventId(11002, "UndoSettingsUnusable"), "The stored time for taking bookings back is invalid; the default is used");
        }
        catch (Exception error)
        {
            logger.LogWarning(new EventId(11002, "UndoSettingsUnusable"), error, "The stored time for taking bookings back is unreadable; the default is used");
        }

        return UndoSettings.Default;
    }
}
