// ReSharper disable All

using System.Reactive.Linq;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using Xunit;

namespace CelloManager.Core.Tests.Jobs;

/// <summary>Jobs follow a renamed foil in the same transaction and survive a deleted one.</summary>
public sealed class JobFoilTests
{
    private static readonly SpoolData Matt50 = JobFixture.Matt50;
    private static readonly SpoolData Glanz30 = JobFixture.Glanz30;

    [Fact]
    public async Task OpenAndCompletedPartsFollowTheNewNameAndCategory()
    {
        await using JobFixture fixture = await CreateWithFoils();
        Job open = await fixture.Add("Offen", JobFixture.NewPart("a"), JobFixture.NewPart("b", Glanz30), JobFixture.NewPart("c"));
        await fixture.Manager.CompletePart(open.Id, open.Parts[0].Id);
        open = await fixture.GetOpen(open.Id);
        Job other = await fixture.Add("Andere Folie", JobFixture.NewPart(foil: Glanz30));
        Job completed = await fixture.AddCompleted("Abgeschlossen", fixture.Clock.Now);
        EntityId before = (await fixture.Manager.Jobs.FirstAsync()).CompletedVersion;

        Assert.True(await fixture.Spools.UpdateSpool(Matt50, "60", "Seidenmatt", 3, 5));

        for (var run = 0; run < 2; run++)
        {
            Job renamed = await fixture.GetOpen(open.Id);
            Assert.Equal(["60 Seidenmatt", "30 Glanz", "60 Seidenmatt"], renamed.Parts.Select(Describe));
            Assert.Equal(open.Parts.Select(part => (part.Id, part.Label, part.Completed)), renamed.Parts.Select(part => (part.Id, part.Label, part.Completed)));
            Assert.Equal(other.Version, (await fixture.GetOpen(other.Id)).Version);
            Job stored = Assert.Single((await fixture.Manager.GetCompleted(50)).Jobs);
            Assert.Equal("60 Seidenmatt", Describe(stored.Parts[0]));
            Assert.Equal(completed.Completed, stored.Completed);
            Assert.NotEqual(before, (await fixture.Manager.Jobs.FirstAsync()).CompletedVersion);
            await fixture.Restart();
        }
    }

    [Fact]
    public async Task RenamingPreventsSavingAnOlderState()
    {
        await using JobFixture fixture = await CreateWithFoils();
        Job opened = await fixture.Add();
        await fixture.Spools.UpdateSpool(Matt50, "60", "Matt", 3, 5);

        Assert.Equal(JobResult.Changed, await fixture.Manager.Update(JobFixture.Edit(opened, job => job with { Name = "4712" })));

        Assert.Equal("60 Matt", Describe((await fixture.GetOpen(opened.Id)).Parts[0]));
    }

    [Fact]
    public async Task ChangedAmountOrAnotherFoilDoesNotPreventSaving()
    {
        await using JobFixture fixture = await CreateWithFoils();
        Job opened = await fixture.Add();
        Assert.True(await fixture.Spools.UpdateSpool(Matt50, "50", "Matt", 7, 5));
        Assert.True(await fixture.Spools.UpdateSpool(Glanz30, "31", "Glanz", 2, 5));

        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(JobFixture.Edit(opened, job => job with { Name = "4712" })));
    }

    /// <summary>Whether the jobs, the orders or the foils fail: all of them keep the old name.</summary>
    [Theory]
    [InlineData("UPDATE ON JobParts")]
    [InlineData("UPDATE ON Jobs")]
    [InlineData("UPDATE ON Orders")]
    [InlineData("INSERT ON Spools")]
    [InlineData("UPDATE ON StockMovements")]
    public async Task FailedRenameChangesNothing(string statement)
    {
        await using JobFixture fixture = await CreateWithFoils();
        Job open = await fixture.Add();
        await fixture.AddCompleted("Abgeschlossen", fixture.Clock.Now);
        PendingOrder order = PendingOrder.New([Matt50], _ => 2);
        await fixture.Repository.AddOrder(order);
        await fixture.Execute($"CREATE TRIGGER Fail BEFORE {statement} BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");

        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Spools.UpdateSpool(Matt50, "60", "Matt", 3, 5));

        for (var run = 0; run < 2; run++)
        {
            Job job = await fixture.GetOpen(open.Id);
            Assert.Equal(("50 Matt", open.Version), (Describe(job.Parts[0]), job.Version));
            Assert.Equal("50 Matt", Describe(Assert.Single((await fixture.Manager.GetCompleted(50)).Jobs).Parts[0]));
            Assert.Equal(["30", "50"], fixture.Repository.SpoolItems.Select(spool => spool.Name.Value).Order(StringComparer.Ordinal));
            Assert.Equal("50", fixture.Repository.LookUpOrder(order.Id).Value.Spools[0].Spools[0].Name.Value);
            await fixture.Restart();
        }

        await fixture.Execute("DROP TRIGGER Fail;");
        Assert.True(await fixture.Spools.UpdateSpool(Matt50, "60", "Matt", 3, 5));
        Assert.Equal("60 Matt", Describe((await fixture.GetOpen(open.Id)).Parts[0]));
    }

    [Fact]
    public async Task DeletedFoilStaysInTheJob()
    {
        await using JobFixture fixture = await CreateWithFoils();
        Job opened = await fixture.Add();

        Assert.True(await fixture.Spools.Delete(Matt50.Id));

        Assert.Equal("50 Matt", Describe((await fixture.GetOpen(opened.Id)).Parts[0]));
        Assert.Equal(JobResult.Done(false), await fixture.Manager.Update(JobFixture.Edit(opened, job => job with { Name = "4712" })));
        Assert.Equal(JobResult.Done(true), await fixture.Manager.CompletePart(opened.Id, opened.Parts[0].Id));
    }

    /// <summary>Renaming and saving run at the same time; no job may keep the old name.</summary>
    [Fact]
    public async Task ConcurrentRenameLeavesNoOldName()
    {
        await using JobFixture fixture = await CreateWithFoils();
        Job[] jobs = [await fixture.Add("a"), await fixture.Add("b"), await fixture.Add("c")];

        Task<bool> rename = Task.Run(() => fixture.Spools.UpdateSpool(Matt50, "60", "Matt", 3, 5));
        JobResult[] results = await Task.WhenAll(jobs.Select(job => Task.Run(() => fixture.Manager.Update(JobFixture.Edit(job, edited => edited with { Customer = "x" })))));

        Assert.True(await rename);
        Assert.All(results, result => Assert.Contains(result.Outcome, new[] { JobOutcome.Done, JobOutcome.Changed }));
        Assert.All(await fixture.GetOpen(), job => Assert.Equal("60 Matt", Describe(job.Parts[0])));
    }

    private static async Task<JobFixture> CreateWithFoils()
    {
        JobFixture fixture = await JobFixture.Create();
        await fixture.Repository.UpdateSpool(Matt50);
        await fixture.Repository.UpdateSpool(Glanz30);
        return fixture;
    }

    private static string Describe(JobPart part) => $"{part.FoilName.Value} {part.FoilCategory.Value}";
}
