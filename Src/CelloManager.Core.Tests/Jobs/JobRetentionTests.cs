// ReSharper disable All

using System.Reactive.Linq;
using CelloManager.Core.Logic.Jobs;
using ColloManager.Services;
using ColloManager.Services.Logic.Jobs;
using Xunit;

namespace CelloManager.Core.Tests.Jobs;

/// <summary>Which completed jobs are deleted, independent of the time at which the task runs.</summary>
public sealed class JobRetentionTests
{
    [Fact]
    public async Task OnlyExpiredJobsAreDeletedTogetherWithTheirParts()
    {
        await using JobFixture fixture = await JobFixture.Create();
        DateTimeOffset now = fixture.Clock.Now;
        await fixture.AddCompleted("Abgelaufen", now.AddMonths(-24), JobFixture.NewPart(), JobFixture.NewPart());
        await fixture.AddCompleted("Noch nicht abgelaufen", now.AddMonths(-24).AddSeconds(1));
        Job open = await fixture.Add("Offen", JobFixture.NewPart(), JobFixture.NewPart());
        fixture.Clock.Now = now.AddYears(-50);
        await fixture.Manager.CompletePart(open.Id, open.Parts[0].Id);
        fixture.Clock.Now = now;

        await fixture.CleanUp.Run();
        await fixture.Restart();

        Assert.Equal(["Noch nicht abgelaufen"], await fixture.GetCompletedNames());
        Assert.Equal(["Offen"], await fixture.GetOpenNames());
        Assert.Equal(3L, await fixture.Execute("SELECT COUNT(*) FROM JobParts"));
    }

    [Fact]
    public async Task RetentionStoredAtTheTimeOfTheRunCounts()
    {
        await using JobFixture fixture = await JobFixture.Create();
        await fixture.AddCompleted("Alt", fixture.Clock.Now.AddMonths(-3));
        await fixture.CleanUp.Run();
        Assert.Equal(["Alt"], await fixture.GetCompletedNames());

        Assert.Null(await fixture.Manager.SaveRetention(new JobRetention(3)));
        Assert.Equal(["Alt"], await fixture.GetCompletedNames());
        await fixture.Restart();
        Assert.Equal(new JobRetention(3), await fixture.Manager.Retention.FirstAsync());
        await fixture.CleanUp.Run();

        Assert.Empty(await fixture.GetCompletedNames());
    }

    [Fact]
    public async Task ReopenedJobStartsANewPeriod()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Job job = await fixture.AddCompleted("Wieder geöffnet", fixture.Clock.Now.AddMonths(-30), JobFixture.NewPart(), JobFixture.NewPart());
        await fixture.Manager.ReopenPart(job.Id, job.Parts[0].Id);
        await fixture.CleanUp.Run();
        Assert.Equal(["Wieder geöffnet"], await fixture.GetOpenNames());

        await fixture.Manager.CompletePart(job.Id, job.Parts[0].Id);
        await fixture.CleanUp.Run();

        Assert.Equal(["Wieder geöffnet"], await fixture.GetCompletedNames());
    }

    /// <summary>The real value could be longer than the default one.</summary>
    [Theory]
    [InlineData(500)]
    [InlineData(0)]
    public async Task UnusableRetentionDeletesNothingAndIsLogged(int months)
    {
        await using JobFixture fixture = await JobFixture.Create();
        await fixture.AddCompleted("Alt", fixture.Clock.Now.AddMonths(-200));
        await fixture.Options.AddOrUpdate(JobRetentionStore.OptionKey, new JobRetention(months), SerializerContext.Instance.JobRetention);

        await fixture.CleanUp.Run();

        Assert.Equal(["Alt"], await fixture.GetCompletedNames());
        Assert.Equal(JobRetention.Default, await fixture.Manager.Retention.FirstAsync());
        Assert.Contains(fixture.Log, entry => entry.StartsWith("Warning", StringComparison.Ordinal) && entry.Contains("retention time of jobs", StringComparison.Ordinal));

        Assert.Null(await fixture.Manager.SaveRetention(new JobRetention(120)));
        await fixture.CleanUp.Run();
        Assert.Empty(await fixture.GetCompletedNames());
    }

    [Fact]
    public async Task InvalidRetentionIsNotSaved()
    {
        await using JobFixture fixture = await JobFixture.Create();

        Assert.Equal("Der Wert muss zwischen 1 und 120 liegen.", (await fixture.Manager.SaveRetention(new JobRetention(121)))?.Message);

        Assert.Equal(JobRetention.Default, await fixture.Manager.Retention.FirstAsync());
    }

    [Fact]
    public async Task OnlyAdditionallyExpiringJobsAreCounted()
    {
        await using JobFixture fixture = await JobFixture.Create();
        DateTimeOffset now = fixture.Clock.Now;
        await fixture.AddCompleted("Schon abgelaufen", now.AddMonths(-30));
        await fixture.AddCompleted("a", now.AddMonths(-12));
        await fixture.AddCompleted("b", now.AddMonths(-7), JobFixture.NewPart(), JobFixture.NewPart());
        await fixture.Add("Offen");

        Assert.Equal(0, await fixture.Manager.CountExpiring(new JobRetention(24)));
        Assert.Equal(0, await fixture.Manager.CountExpiring(new JobRetention(36)));
        Assert.Equal(1, await fixture.Manager.CountExpiring(new JobRetention(12)));
        Assert.Equal(2, await fixture.Manager.CountExpiring(new JobRetention(6)));
        Assert.Equal(0, await fixture.Manager.CountExpiring(new JobRetention(0)));
    }
}
