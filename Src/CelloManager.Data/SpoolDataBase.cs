using Microsoft.EntityFrameworkCore;

namespace CelloManager.Data;

public sealed class SpoolDataBase(DbContextOptions<SpoolDataBase> options) : DbContext(options)
{
    public DbSet<OptionEntryDb> Options => Set<OptionEntryDb>();

    public DbSet<SpoolDataDb> Spools => Set<SpoolDataDb>();

    public DbSet<PendingOrderDb> Orders => Set<PendingOrderDb>();

    public DbSet<PriceDefinitionDb> Prices => Set<PriceDefinitionDb>();

    public DbSet<StockMovementDb> StockMovements => Set<StockMovementDb>();

    public DbSet<FeedbackDb> Feedback => Set<FeedbackDb>();

    public DbSet<JobDb> Jobs => Set<JobDb>();

    public DbSet<JobPartDb> JobParts => Set<JobPartDb>();
}