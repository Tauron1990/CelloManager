using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Stores the order levels.</summary>
public sealed class OrderLevelManager(OptionsRepository options, ILogger<OrderLevelManager> logger) : IOrderLevelManager
{
    /// <summary>The key of the stored levels; changing it loses them.</summary>
    public const string OptionKey = "OrderLevels";

    public IObservable<OrderLevelSettings> Settings => options.Watch(OptionKey).Select(Read).DistinctUntilChanged();

    public async Task<ErrorMessage?> SaveSettings(OrderLevelSettings settings)
    {
        if(settings.FindProblem() is { } problem)
        {
            logger.LogDebug(new EventId(9001, "OrderLevelsRejected"), "The order levels were rejected because they are invalid");
            return new ErrorMessage("Bestellstufen", problem);
        }

        OrderLevelSettings sorted = new([.. settings.Levels.OrderBy(level => level.MinNeed)]);
        await options.AddOrUpdate(OptionKey, sorted, SerializerContext.Instance.OrderLevelSettings).ConfigureAwait(false);
        logger.LogInformation(new EventId(9000, "OrderLevelsSaved"), "{LevelCount} order levels were saved", sorted.Levels.Count);
        return null;
    }

    // An error must not leave the stream, because it would end the event connection of the browser.
    private OrderLevelSettings Read(Optional<OptionEntry> entry)
    {
        if(!entry.HasValue)
        {
            return OrderLevelSettings.Default;
        }

        try
        {
            if(entry.Value.Deserialize(SerializerContext.Instance.OrderLevelSettings) is { } settings && settings.FindProblem() is null)
            {
                return settings;
            }

            logger.LogWarning(new EventId(9002, "OrderLevelsUnusable"), "The stored order levels are invalid; the default levels are used");
        }
        catch (Exception error)
        {
            logger.LogWarning(new EventId(9002, "OrderLevelsUnusable"), error, "The stored order levels are unreadable; the default levels are used");
        }

        return OrderLevelSettings.Default;
    }
}
