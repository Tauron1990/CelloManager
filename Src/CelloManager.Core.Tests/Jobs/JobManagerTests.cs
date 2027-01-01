// ReSharper disable All

using System.Collections.Concurrent;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CelloManager.Core.Tests.Jobs;

/// <summary>Saving, completing and deleting jobs, also by several browsers at the same time.</summary>
public sealed class JobManagerTests
{
    [Fact]
    public async Task SavedJobIsCompleteAfterARestart()
    {
        await using JobFixture fixture = await JobFixture.Create();
        JobPart[] parts = [JobFixture.NewPart("  Umschlag "), JobFixture.NewPart(" ", JobFixture.Glanz30) with { Sides = 2, Width = 200m, Length = 1m, Sheets = 1_000_000 }];
        Job job = JobFixture.NewJob(" 4711 ", parts) with { Customer = " Müller & Söhne ", DueDate = new DateOnly(1999, 12, 31), Urgency = JobUrgency.Urgent };

        Assert.Equal(JobResult.Done(false), await fixture.Manager.Create(new SaveJobRequest(job, [])));
        await fixture.Restart();

        Job stored = Assert.Single(await fixture.GetOpen());
        Assert.Equal(
            (job.Id, job.Version, "4711", "Müller & Söhne", new DateOnly(1999, 12, 31), JobUrgency.Urgent, null),
            (stored.Id, stored.Version, stored.Name, stored.Customer, stored.DueDate, stored.Urgency, stored.Completed));
        Assert.Equal([parts[0] with { Label = "Umschlag" }, parts[1] with { Label = null }], stored.Parts);
    }

    [Fact]
    public async Task SameNumberMayExistTwice()
    {
        await using JobFixture fixture = await JobFixture.Create();
        await fixture.Add("4711");
        await fixture.Add("4711");

        Assert.Equal(["4711", "4711"], await fixture.GetOpenNames());
    }

    [Fact]
    public async Task InvalidJobIsRejectedAndNothingIsStored()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = JobFixture.NewJob();

        Assert.Equal(JobResult.Invalid("Bitte eine Nummer oder einen Namen eingeben."), await fixture.Manager.Create(new SaveJobRequest(job with { Name = " " }, [])));
        Assert.Equal(JobResult.Invalid("Ein Auftrag hat 1 bis 20 Teile."), await fixture.Manager.Create(new SaveJobRequest(job with { Parts = [] }, [])));
        Assert.Equal(JobOutcome.Invalid, (await fixture.Manager.Create(new SaveJobRequest(job with { Parts = [job.Parts[0] with { FoilName = null! }] }, []))).Outcome);
        Assert.Empty(await fixture.GetOpen());

        Job stored = await fixture.Add();
        Assert.Equal(JobOutcome.Invalid, (await fixture.Manager.Update(JobFixture.Edit(stored, edited => edited with { Customer = new string('x', 101) }))).Outcome);
        Assert.Equal(stored.Version, (await fixture.GetOpen(stored.Id)).Version);
    }

    /// <summary>The browser must not be able to complete parts by saving.</summary>
    [Fact]
    public async Task TimesOfCompletionFromTheBrowserAreIgnored()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = JobFixture.NewJob("4711", JobFixture.NewPart() with { Completed = fixture.Clock.Now }) with { Completed = fixture.Clock.Now };

        Assert.Equal(JobResult.Done(false), await fixture.Manager.Create(new SaveJobRequest(job, [])));

        Job stored = await fixture.GetOpen(job.Id);
        Assert.Null(stored.Completed);
        Assert.Null(stored.Parts[0].Completed);
    }

    [Fact]
    public async Task PartsAreAddedRemovedAndChangedInTheOrderOfTheInput()
    {
        await using JobFixture fixture = await JobFixture.Create();
        JobPart first = JobFixture.NewPart("a");
        JobPart second = JobFixture.NewPart("b");
        JobPart third = JobFixture.NewPart("c");
        Job opened = await fixture.Add("4711", first, second);
        JobPart changed = second with { Label = "B", FoilName = JobFixture.Glanz30.Name, FoilCategory = JobFixture.Glanz30.Category, Width = 70m, Sheets = 1 };

        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(JobFixture.Edit(opened, job => job with { Name = "4712", Parts = [third, changed] })));
        await fixture.Restart();

        Job stored = Assert.Single(await fixture.GetOpen());
        Assert.Equal("4712", stored.Name);
        Assert.Equal([third, changed], stored.Parts);
    }

    [Fact]
    public async Task RepeatedRequestsCreateOnlyOneJob()
    {
        await using JobFixture fixture = await JobFixture.Create();
        SaveJobRequest request = new(JobFixture.NewJob(), []);

        JobResult[] results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Task.Run(() => fixture.Manager.Create(request))));

        Assert.All(results, result => Assert.Equal(JobResult.Done(false), result));
        Assert.Equal(["4711"], await fixture.GetOpenNames());
    }

    /// <summary>The answer of the first attempt was lost, and the input was changed before the second one.</summary>
    [Fact]
    public async Task AttemptAfterALostAnswerChangesTheJobThatIsAlreadyStored()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job first = JobFixture.NewJob();
        await fixture.Manager.Create(new SaveJobRequest(first, []));
        Job second = first with { Version = EntityId.CreateNew(), Name = "4712" };

        Assert.Equal(JobResult.Done(false), await fixture.Manager.Create(new SaveJobRequest(second, [first.Version])));

        Assert.Equal(["4712"], await fixture.GetOpenNames());

        SaveJobRequest lost = JobFixture.Edit(await fixture.GetOpen(first.Id), job => job with { Name = "4713" });
        await fixture.Manager.Update(lost);
        Job next = lost.Job with { Version = EntityId.CreateNew(), Name = "4714" };
        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(new SaveJobRequest(next, [.. lost.BasedOn, lost.Job.Version])));
        Assert.Equal(["4714"], await fixture.GetOpenNames());
    }

    [Fact]
    public async Task OnlyOneOfTwoFormsOpenedWithTheSameStateIsSaved()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job opened = await fixture.Add();
        string[] names = ["a", "b", "c", "d"];

        JobResult[] results = await Task.WhenAll(
            names.Select(name => Task.Run(() => fixture.Manager.Update(JobFixture.Edit(opened, job => job with { Name = name, Parts = job.Parts.Add(JobFixture.NewPart(name)) })))));

        int saved = Assert.Single(Enumerable.Range(0, names.Length), index => results[index] == JobResult.Done(false));
        Assert.Equal(3, results.Count(result => result == JobResult.Changed));
        Job stored = await fixture.GetOpen(opened.Id);
        Assert.Equal((names[saved], 2), (stored.Name, stored.Parts.Count));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CompletingOrReopeningAPartPreventsSavingAnOlderState(bool isReopened)
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job opened = await fixture.Add("4711", JobFixture.NewPart("a"), JobFixture.NewPart("b"));
        await fixture.Manager.CompletePart(opened.Id, opened.Parts[0].Id);
        if(isReopened)
        {
            opened = await fixture.GetOpen(opened.Id);
            await fixture.Manager.ReopenPart(opened.Id, opened.Parts[0].Id);
        }

        Assert.Equal(JobResult.Changed, await fixture.Manager.Update(JobFixture.Edit(opened, job => job with { Name = "4712" })));

        Assert.Equal(["4711"], await fixture.GetOpenNames());
    }

    [Fact]
    public async Task DeletedJobIsNotCreatedAgain()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job opened = await fixture.Add();
        Assert.True(await fixture.Manager.Delete(opened.Id));

        Assert.Equal(JobResult.NotFound, await fixture.Manager.Update(JobFixture.Edit(opened)));
        Assert.Equal(JobResult.NotFound, await fixture.Manager.CompletePart(opened.Id, opened.Parts[0].Id));
        Assert.Equal(JobResult.NotFound, await fixture.Manager.ReopenPart(opened.Id, opened.Parts[0].Id));
        Assert.False(await fixture.Manager.Delete(opened.Id));

        Assert.Empty(await fixture.GetOpen());
        Assert.Equal(0L, await fixture.Execute("SELECT (SELECT COUNT(*) FROM Jobs) + (SELECT COUNT(*) FROM JobParts)"));
    }

    [Fact]
    public async Task CompletedJobCannotBeChanged()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job opened = await fixture.Add();
        await fixture.Manager.CompletePart(opened.Id, opened.Parts[0].Id);

        Assert.Equal(JobResult.AlreadyCompleted, await fixture.Manager.Update(JobFixture.Edit(opened, job => job with { Name = "4712" })));

        Job completed = Assert.Single((await fixture.Manager.GetCompleted(50)).Jobs);
        Assert.Equal("4711", completed.Name);
        Assert.Equal(JobResult.AlreadyCompleted, await fixture.Manager.Update(JobFixture.Edit(completed)));
    }

    [Fact]
    public async Task CompletedPartsMustStayAsTheyAre()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", JobFixture.NewPart("a"), JobFixture.NewPart("b"));
        await fixture.Manager.CompletePart(job.Id, job.Parts[0].Id);
        Job opened = await fixture.GetOpen(job.Id);
        JobPart done = opened.Parts[0];
        Func<JobPart, JobPart>[] changes =
        [
            part => part with { Label = "x" }, part => part with { FoilName = JobFixture.Glanz30.Name }, part => part with { FoilCategory = JobFixture.Glanz30.Category },
            part => part with { Sides = 2 }, part => part with { Width = 1m }, part => part with { Length = 1m }, part => part with { Sheets = 1 },
        ];

        foreach (Func<JobPart, JobPart> change in changes)
        {
            Assert.Equal(JobOutcome.Invalid, (await fixture.Manager.Update(JobFixture.Edit(opened, edited => edited with { Parts = [change(done), opened.Parts[1]] }))).Outcome);
        }

        Assert.Equal(JobOutcome.Invalid, (await fixture.Manager.Update(JobFixture.Edit(opened, edited => edited with { Parts = [opened.Parts[1]] }))).Outcome);
        Assert.Equal(opened.Parts, (await fixture.GetOpen(job.Id)).Parts);

        // A missing time, as the form may send it, and another order are no changes.
        JobPart added = JobFixture.NewPart("c");
        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(JobFixture.Edit(opened, edited => edited with { Parts = [added, done with { Completed = null }] })));
        Assert.Equal([added, done], (await fixture.GetOpen(job.Id)).Parts);
    }

    [Fact]
    public async Task RemovingTheLastOpenPartCompletesTheJob()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", JobFixture.NewPart("a"), JobFixture.NewPart("b"));
        await fixture.Manager.CompletePart(job.Id, job.Parts[0].Id);
        DateTimeOffset partCompleted = fixture.Clock.Now;
        Job opened = await fixture.GetOpen(job.Id);
        fixture.Clock.Now += TimeSpan.FromDays(3);

        Assert.Equal(JobResult.Done(true), await fixture.Manager.Update(JobFixture.Edit(opened, edited => edited with { Parts = [edited.Parts[0]] })));

        Assert.Empty(await fixture.GetOpen());
        Job completed = Assert.Single((await fixture.Manager.GetCompleted(50)).Jobs);
        Assert.Equal((fixture.Clock.Now, partCompleted), (completed.Completed, completed.Parts[0].Completed));
    }

    [Fact]
    public async Task JobIsCompletedWithItsLastPartAndReturnsWithTheFirstReopenedOne()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", JobFixture.NewPart("a"), JobFixture.NewPart("b"));
        DateTimeOffset first = fixture.Clock.Now;

        Assert.Equal(JobResult.Done(false), await fixture.Manager.CompletePart(job.Id, job.Parts[1].Id));
        Assert.Equal([null, first], (await fixture.GetOpen(job.Id)).Parts.Select(part => part.Completed));

        fixture.Clock.Now += TimeSpan.FromHours(1);
        Assert.Equal(JobResult.Done(true), await fixture.Manager.CompletePart(job.Id, job.Parts[0].Id));
        Assert.Empty(await fixture.GetOpen());
        await fixture.Restart();
        Job completed = Assert.Single((await fixture.Manager.GetCompleted(50)).Jobs);
        Assert.Equal(fixture.Clock.Now, completed.Completed);
        Assert.Equal([fixture.Clock.Now, first], completed.Parts.Select(part => part.Completed));

        Assert.Equal(JobResult.Done(false), await fixture.Manager.ReopenPart(job.Id, job.Parts[0].Id));
        Assert.Empty(await fixture.GetCompletedNames());
        Job open = await fixture.GetOpen(job.Id);
        Assert.Null(open.Completed);
        Assert.Equal([null, first], open.Parts.Select(part => part.Completed));
    }

    [Fact]
    public async Task FirstTimeCountsIfTwoBrowsersCompleteTheSamePart()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", JobFixture.NewPart(), JobFixture.NewPart());
        EntityId part = job.Parts[0].Id;
        DateTimeOffset first = fixture.Clock.Now;
        await fixture.Manager.CompletePart(job.Id, part);
        fixture.Clock.Now += TimeSpan.FromMinutes(5);

        Assert.Equal(JobResult.Done(false), await fixture.Manager.CompletePart(job.Id, part));
        Assert.Equal(first, (await fixture.GetOpen(job.Id)).Parts[0].Completed);

        Assert.Equal(JobResult.Done(false), await fixture.Manager.ReopenPart(job.Id, part));
        Assert.Equal(JobResult.Done(false), await fixture.Manager.ReopenPart(job.Id, part));
        Assert.Equal(JobResult.NotFound, await fixture.Manager.CompletePart(job.Id, EntityId.CreateNew()));
    }

    [Fact]
    public async Task AllPartsCompletedAtTheSameTimeCompleteTheJob()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", [.. Enumerable.Range(0, 20).Select(_ => JobFixture.NewPart())]);

        JobResult[] results = await Task.WhenAll(job.Parts.Select(part => Task.Run(() => fixture.Manager.CompletePart(job.Id, part.Id))));

        Assert.Single(results, result => result == JobResult.Done(true));
        Assert.Empty(await fixture.GetOpen());
        Assert.Equal(["4711"], await fixture.GetCompletedNames());
    }

    [Fact]
    public async Task CompletedJobsAreReadPageByPageWithTheNewestFirst()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Assert.False((await fixture.Manager.GetCompleted(50)).HasOlder);
        int[] days = [3, 1, 5, 2, 4];
        foreach (int day in days)
        {
            await fixture.AddCompleted($"Tag {day}", fixture.Clock.Now.AddDays(day), JobFixture.NewPart("a"), JobFixture.NewPart("b"));
        }

        await fixture.Add("Offen");

        CompletedJobs page = await fixture.Manager.GetCompleted(3);
        Assert.Equal(["Tag 5", "Tag 4", "Tag 3"], page.Jobs.Select(job => job.Name));
        Assert.True(page.HasOlder);
        Assert.All(page.Jobs, job => Assert.Equal(["a", "b"], job.Parts.Select(part => part.Label)));
        CompletedJobs all = await fixture.Manager.GetCompleted(5);
        Assert.Equal(5, all.Jobs.Count);
        Assert.False(all.HasOlder);
    }

    /// <summary>Browsers load the completed jobs again exactly when the version has changed.</summary>
    [Fact]
    public async Task VersionOfTheCompletedJobsChangesWithThem()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", JobFixture.NewPart(), JobFixture.NewPart());
        EntityId before = await GetVersion();
        await fixture.Manager.CompletePart(job.Id, job.Parts[0].Id);
        Assert.Equal(before, await GetVersion());

        List<EntityId> versions = [before];
        await fixture.Manager.CompletePart(job.Id, job.Parts[1].Id);
        versions.Add(await GetVersion());
        await fixture.Manager.ReopenPart(job.Id, job.Parts[1].Id);
        versions.Add(await GetVersion());
        await fixture.Manager.CompletePart(job.Id, job.Parts[1].Id);
        versions.Add(await GetVersion());
        await fixture.Manager.Delete(job.Id);
        versions.Add(await GetVersion());

        Assert.Equal(versions.Count, versions.Distinct().Count());

        async Task<EntityId> GetVersion() => (await fixture.Manager.Jobs.FirstAsync().Timeout(JobFixture.Limit)).CompletedVersion;
    }

    [Fact]
    public async Task EveryChangeIsPublishedInOrder()
    {
        await using JobFixture fixture = await JobFixture.Create();
        ConcurrentQueue<JobList> received = new();
        using IDisposable subscription = fixture.Manager.Jobs.Subscribe(received.Enqueue);

        Job job = await fixture.Add("a");
        await fixture.Manager.Update(JobFixture.Edit(job, edited => edited with { Name = "b" }));
        await fixture.Add("c");
        await fixture.Manager.Delete(job.Id);

        await WaitFor(() => received.Count == 5);
        Assert.Equal(["", "a", "b", "b,c", "c"], received.Select(list => string.Join(',', list.Open.Select(open => open.Name).Order(StringComparer.Ordinal))));
    }

    [Fact]
    public async Task FailedDatabaseKeepsTheOldStateAndAllowsANewAttempt()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.Add("4711", JobFixture.NewPart(), JobFixture.NewPart());
        await fixture.Execute("CREATE TRIGGER FailUpdate BEFORE UPDATE ON JobParts BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");
        await fixture.Execute("CREATE TRIGGER FailDelete BEFORE DELETE ON Jobs BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");
        SaveJobRequest request = JobFixture.Edit(job, edited => edited with { Name = "4712", Parts = [edited.Parts[0] with { Sheets = 7 }, edited.Parts[1]] });

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Manager.Update(request));
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Manager.CompletePart(job.Id, job.Parts[0].Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Manager.Delete(job.Id));
        Job unchanged = await fixture.GetOpen(job.Id);
        Assert.Equal((job.Version, "4711"), (unchanged.Version, unchanged.Name));
        Assert.Equal(job.Parts, unchanged.Parts);

        await fixture.Execute("DROP TRIGGER FailUpdate; DROP TRIGGER FailDelete;");
        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(request));
        Assert.Equal(["4712"], await fixture.GetOpenNames());
    }

    [Fact]
    public async Task JobsDoNotChangeTheStock()
    {
        await using JobFixture fixture = await JobFixture.Create();
        await fixture.Repository.UpdateSpool(JobFixture.Matt50);
        object? movements = await fixture.Execute("SELECT COUNT(*) FROM StockMovements");

        Job job = await fixture.Add();
        await fixture.Manager.CompletePart(job.Id, job.Parts[0].Id);
        await fixture.Manager.Delete(job.Id);

        Assert.Equal([JobFixture.Matt50], fixture.Repository.SpoolItems);
        Assert.Equal(movements, await fixture.Execute("SELECT COUNT(*) FROM StockMovements"));
    }

    /// <summary>Warnings and errors are collected and go along with feedback, and the log can be read by everybody.</summary>
    [Fact]
    public async Task InputNeverAppearsInLogsAndErrors()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = JobFixture.NewJob("Geheimname", JobFixture.NewPart("Geheimteil"), JobFixture.NewPart("Geheimteil")) with { Customer = "Geheimkunde" };
        await fixture.Manager.Create(new SaveJobRequest(job, []));
        await fixture.Manager.Create(new SaveJobRequest(job with { Customer = $"Geheimkunde{new string('x', 100)}" }, []));
        await fixture.Manager.Update(JobFixture.Edit(job, edited => edited with { Name = "Geheimname 2" }));
        await fixture.Manager.Update(JobFixture.Edit(job));
        await fixture.Execute("CREATE TRIGGER FailUpdate BEFORE UPDATE ON JobParts BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.Manager.CompletePart(job.Id, job.Parts[0].Id));
        await fixture.Execute("DROP TRIGGER FailUpdate;");
        await fixture.Manager.CompletePart(job.Id, job.Parts[0].Id);
        await fixture.Manager.ReopenPart(job.Id, job.Parts[0].Id);
        await fixture.Manager.Delete(job.Id);

        await WaitFor(() => !fixture.Reported.IsEmpty);
        Assert.Contains(fixture.Log, entry => entry.Contains(job.Id.Value.ToString(), StringComparison.Ordinal));
        Assert.DoesNotContain(fixture.Log, entry => entry.Contains("Geheim", StringComparison.Ordinal));
        Assert.DoesNotContain(fixture.Reported, entry => entry.Contains("Geheim", StringComparison.Ordinal));
    }

    internal static async Task WaitFor(Func<bool> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(JobFixture.Limit);
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }
}
