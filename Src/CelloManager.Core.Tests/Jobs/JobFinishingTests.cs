// ReSharper disable All

using System.Reactive.Linq;
using CelloManager.Core.Logic.Jobs;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace CelloManager.Core.Tests.Jobs;

/// <summary>The types of finishing in the options and the texts stored with the parts.</summary>
public sealed class JobFinishingTests
{
    private const string Secret = "Geheim";
    private const string LastMigrationBefore = "20270101205653_AddJobs";

    [Fact]
    public async Task ListStartsEmptyAndSurvivesARestart()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Assert.Empty((await ReadList(fixture)).Entries);

        Assert.Null(await fixture.Manager.SaveFinishing(new FinishingList([" Arbeit B ", "Arbeit A"])));
        Assert.Equal(["Arbeit B", "Arbeit A"], (await ReadList(fixture)).Entries);
        await fixture.Restart();

        Assert.Equal(["Arbeit B", "Arbeit A"], (await ReadList(fixture)).Entries);
        Assert.Null(await fixture.Manager.SaveFinishing(FinishingList.Empty));
        await fixture.Restart();
        Assert.Empty((await ReadList(fixture)).Entries);
    }

    [Fact]
    public async Task EveryChangeIsSentOnce()
    {
        await using JobFixture fixture = await JobFixture.Create();
        List<string> received = [];
        using IDisposable subscription = fixture.Manager.Finishing.Subscribe(list => received.Add(string.Join(',', list.Entries)));

        await fixture.Manager.SaveFinishing(new FinishingList(["a"]));
        await fixture.Manager.SaveFinishing(new FinishingList(["a"]));
        await fixture.Manager.SaveFinishing(new FinishingList(["a", "b"]));

        Assert.True(SpinWait.SpinUntil(() => received.Count >= 3, JobFixture.Limit));
        Assert.Equal(["", "a", "a,b"], received);
    }

    [Fact]
    public async Task InvalidListIsRejectedAndTheOldOneStays()
    {
        await using JobFixture fixture = await JobFixture.Create();
        await fixture.Manager.SaveFinishing(new FinishingList(["Arbeit A"]));

        Assert.Equal("Ein Eintrag ist doppelt vorhanden.", (await fixture.Manager.SaveFinishing(new FinishingList(["x", " X"])))?.Message);
        Assert.Equal("Ein Eintrag ist leer.", (await fixture.Manager.SaveFinishing(new FinishingList([" "])))?.Message);
        Assert.NotNull(await fixture.Manager.SaveFinishing(new FinishingList(null!)));

        Assert.Equal(["Arbeit A"], (await ReadList(fixture)).Entries);
    }

    [Fact]
    public async Task TextsOfThePartsAreStoredInTheirOrderAndCanBeChanged()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", With("Arbeit B", "Arbeit A"), JobFixture.NewPart());
        await fixture.Restart();
        Job stored = await fixture.GetOpen(job.Id);
        Assert.Equal(["Arbeit B", "Arbeit A"], stored.Parts[0].Finishing.Entries);
        Assert.Empty(stored.Parts[1].Finishing.Entries);

        Job changed = stored with { Parts = [stored.Parts[0] with { Finishing = new FinishingList(["Arbeit C"]) }, stored.Parts[1] with { Finishing = new FinishingList(["Arbeit A"]) }] };
        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(JobFixture.Edit(changed)));
        await fixture.Restart();

        Assert.Equal([["Arbeit C"], ["Arbeit A"]], (await fixture.GetOpen(job.Id)).Parts.Select(part => part.Finishing.Entries));
    }

    /// <summary>The form is not rejected either, because the version of the job stays the same.</summary>
    [Fact]
    public async Task ChangesOfTheListLeaveStoredPartsAlone()
    {
        await using JobFixture fixture = await JobFixture.Create();
        await fixture.Manager.SaveFinishing(new FinishingList(["Arbeit A", "Arbeit B"]));
        Job open = await fixture.Add("Offen", With("Arbeit A", "Arbeit B"));
        await fixture.AddCompleted("Fertig", fixture.Clock.Now, With("Arbeit A"));

        await fixture.Manager.SaveFinishing(new FinishingList(["Arbeit B", "Neuer Name"]));

        Assert.Equal(["Arbeit A", "Arbeit B"], (await fixture.GetOpen(open.Id)).Parts[0].Finishing.Entries);
        Assert.Equal(["Arbeit A"], Assert.Single((await fixture.Manager.GetCompleted(50)).Jobs).Parts[0].Finishing.Entries);
        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(JobFixture.Edit(open, job => job with { Name = "Geändert" })));
        Assert.Equal(["Arbeit A", "Arbeit B"], (await fixture.GetOpen(open.Id)).Parts[0].Finishing.Entries);
    }

    [Fact]
    public async Task CompletedPartKeepsItsSelectionUntilItIsReopened()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", With("Arbeit A"), JobFixture.NewPart());
        await fixture.Manager.CompletePart(job.Id, job.Parts[0].Id);
        job = await fixture.GetOpen(job.Id);

        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(JobFixture.Edit(job, opened => opened with { Name = "4712" })));
        job = await fixture.GetOpen(job.Id);
        JobResult result = await fixture.Manager.Update(JobFixture.Edit(job, opened => opened with { Parts = opened.Parts.SetItem(0, opened.Parts[0] with { Finishing = FinishingList.Empty }) }));

        Assert.Equal(JobOutcome.Invalid, result.Outcome);
        Assert.Equal(["Arbeit A"], (await fixture.GetOpen(job.Id)).Parts[0].Finishing.Entries);
    }

    [Fact]
    public async Task TooManyEntriesAreRejected()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = JobFixture.NewJob("4711", With([.. Enumerable.Range(1, 11).Select(number => $"Arbeit {number}")]));

        Assert.Equal(JobResult.Invalid("Ein Teil hat höchstens 10 Einträge."), await fixture.Manager.Create(new SaveJobRequest(job, [])));

        Assert.Empty(await fixture.GetOpen());
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Geheim":x}""")]
    [InlineData("""{"Entries":"Geheim"}""")]
    [InlineData("""{"Entries":["Geheim",null]}""")]
    [InlineData("""{"Entries":["Geheim","geheim"]}""")]
    [InlineData("""{"Entries":["Geheim",""]}""")]
    public async Task UnusableListCountsAsEmptyAndIsLoggedWithoutItsContent(string stored)
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", With("Arbeit A"));
        string id = OptionEntry.CreateId(JobFinishingStore.OptionKey).Value.ToString("D");
        await fixture.Execute($"INSERT INTO Options (Id, Value, VerifyData) VALUES ('{id}', '{stored}', '{typeof(FinishingList).FullName}')");
        await fixture.Restart();

        Assert.Empty((await ReadList(fixture)).Entries);
        Assert.Equal(["Arbeit A"], (await fixture.GetOpen(job.Id)).Parts[0].Finishing.Entries);
        Assert.Contains(fixture.Log, entry => entry.StartsWith("Warning", StringComparison.Ordinal) && entry.Contains("types of finishing", StringComparison.Ordinal));
        AssertSecret(fixture);

        Assert.Null(await fixture.Manager.SaveFinishing(new FinishingList(["Arbeit B"])));
        Assert.Equal(["Arbeit B"], (await ReadList(fixture)).Entries);
    }

    [Fact]
    public async Task EntriesAreNeitherLoggedNorReported()
    {
        await using JobFixture fixture = await JobFixture.Create();
        FinishingList secret = new([Secret]);

        await fixture.Manager.SaveFinishing(secret);
        await fixture.Manager.SaveFinishing(new FinishingList([Secret, Secret]));
        Job job = await fixture.Add("4711", With(Secret));
        await fixture.Manager.Update(JobFixture.Edit(job, opened => opened with { Parts = [opened.Parts[0] with { Finishing = new FinishingList([Secret, Secret]) }] }));
        await fixture.Manager.Update(JobFixture.Edit(job, opened => opened with { Parts = [opened.Parts[0] with { Finishing = new FinishingList([Secret, "b"]) }] }));
        await fixture.Execute("DROP TABLE JobParts");
        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Manager.Create(new SaveJobRequest(JobFixture.NewJob("4712", With(Secret)), [])));

        Assert.NotEmpty(fixture.Log);
        await JobManagerTests.WaitFor(() => !fixture.Reported.IsEmpty);
        AssertSecret(fixture);
    }

    [Fact]
    public async Task ExistingJobsStayReadableAndHaveNoSelection()
    {
        SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using (SpoolDataBase context = CreateContext(connection))
        {
            await context.GetService<IMigrator>().MigrateAsync(LastMigrationBefore, TestContext.Current.CancellationToken);
        }

        const string Id = "11111111-1111-1111-1111-111111111111";
        string foil = JobFixture.Matt50.Id.Value.ToString("D");
        await Execute(
            connection,
            $"""
             INSERT INTO Jobs (Id, Version, Name, Customer, DueDate, Urgency) VALUES ('{Id}', '{Id}', '4711', 'Müller', '2027-01-08', 1);
             INSERT INTO JobParts (JobId, Id, Position, Label, SpoolId, Name, Category, Sides, Width, Length, Sheets) VALUES ('{Id}', '{Id}', 0, 'Umschlag', '{foil}', '50', 'Matt', 2, '48.7', '33.0', 2500);
             """);

        await using JobFixture fixture = await JobFixture.Create(connection);

        Job job = Assert.Single(await fixture.GetOpen());
        EntityId id = EntityId.From(Guid.Parse(Id));
        Assert.Equal(("4711", "Müller", new DateOnly(2027, 1, 8), JobUrgency.Rush), (job.Name, job.Customer, job.DueDate, job.Urgency));
        Assert.Equal(new JobPart(id, "Umschlag", JobFixture.Matt50.Name, JobFixture.Matt50.Category, 2, 48.7m, 33m, 2500), Assert.Single(job.Parts));
        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(JobFixture.Edit(job, opened => opened with { Parts = [opened.Parts[0] with { Finishing = new FinishingList(["Arbeit A"]) }] })));
        await fixture.Restart();
        Assert.Equal(["Arbeit A"], Assert.Single((await fixture.GetOpen(id)).Parts).Finishing.Entries);
    }

    /// <summary>After a failed update the previous version runs with the extended database, and it does not know the new column.</summary>
    [Fact]
    public async Task PreviousVersionCanStillAddParts()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711");

        await fixture.Execute(
            $"INSERT INTO JobParts (JobId, Id, Position, SpoolId, Name, Category, Sides, Width, Length, Sheets) SELECT JobId, '{Guid.NewGuid():D}', 1, SpoolId, Name, Category, Sides, Width, Length, Sheets FROM JobParts");
        await fixture.Restart();

        Assert.Equal([[], []], (await fixture.GetOpen(job.Id)).Parts.Select(part => part.Finishing.Entries));
        Assert.Equal(1L, await fixture.Execute("SELECT COUNT(*) FROM pragma_table_info('JobParts') WHERE name = 'Finishing'"));
    }

    private static JobPart With(params string[] entries) => JobFixture.NewPart() with { Finishing = new FinishingList([.. entries]) };

    private static async Task<FinishingList> ReadList(JobFixture fixture) => await fixture.Manager.Finishing.FirstAsync().Timeout(JobFixture.Limit);

    private static void AssertSecret(JobFixture fixture)
        => Assert.DoesNotContain(fixture.Log.Concat(fixture.Reported), entry => entry.Contains(Secret, StringComparison.OrdinalIgnoreCase));

    private static async Task Execute(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static SpoolDataBase CreateContext(SqliteConnection connection) => new(new DbContextOptionsBuilder<SpoolDataBase>().UseSqlite(connection).Options);
}
