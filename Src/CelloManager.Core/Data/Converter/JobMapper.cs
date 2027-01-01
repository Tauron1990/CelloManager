using System.Collections.Immutable;
using System.Globalization;
using CelloManager.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;

namespace CelloManager.Core.Data.Converter;

public static class JobMapper
{
    public static Job FromDatabase(this JobDb job)
        => new(
            ToId(job.Id),
            ToId(job.Version),
            job.Name,
            job.Customer,
            job.DueDate,
            (JobUrgency)job.Urgency,
            [.. job.Parts.OrderBy(part => part.Position).Select(FromDatabase)],
            job.Completed is { } ticks ? new DateTimeOffset(ticks, TimeSpan.Zero) : null);

    public static JobDb ToDatabase(this Job job)
        => new()
           {
               Id = ToText(job.Id),
               Version = ToText(job.Version),
               Name = job.Name,
               Customer = job.Customer,
               DueDate = job.DueDate,
               Urgency = (int)job.Urgency,
               Completed = job.Completed?.UtcTicks,
               Parts = [.. job.Parts.Select((part, position) => ToDatabase(part, job.Id, position))],
           };

    private static JobPart FromDatabase(JobPartDb part)
        => new(
            ToId(part.Id),
            part.Label,
            SpoolName.From(part.Name),
            SpoolCategory.From(part.Category),
            part.Sides,
            part.Width,
            part.Length,
            part.Sheets,
            part.Completed)
           {
               Finishing = new FinishingList([.. part.Finishing]),
           };

    private static JobPartDb ToDatabase(JobPart part, EntityId job, int position)
        => new()
           {
               JobId = ToText(job),
               Id = ToText(part.Id),
               Position = position,
               Label = part.Label,
               SpoolId = ToText(part.FoilId),
               Name = part.FoilName.Value,
               Category = part.FoilCategory.Value,
               Sides = part.Sides,
               Width = part.Width,
               Length = part.Length,
               Sheets = part.Sheets,
               Finishing = [.. part.Finishing.Entries],
               Completed = part.Completed,
           };

    private static EntityId ToId(string id) => EntityId.Parse(id, CultureInfo.InvariantCulture);

    private static string ToText(EntityId id) => id.Value.ToString("D", CultureInfo.InvariantCulture);
}
