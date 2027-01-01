// ReSharper disable All

using System.Reactive.Linq;
using CelloManager.Core.Logic.Feedback;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using DynamicData;
using Xunit;

namespace CelloManager.Core.Tests.Feedback;

/// <summary>Which closed feedback is deleted, independent of the time at which the task runs.</summary>
public sealed class FeedbackRetentionTests
{
    [Fact]
    public async Task OnlyExpiredFeedbackIsDeleted()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        DateTimeOffset now = fixture.Clock.Now;
        await fixture.AddClosed("Abgelaufen", now.AddMonths(-24));
        await fixture.AddClosed("Noch nicht abgelaufen", now.AddMonths(-24).AddSeconds(1));
        await fixture.Add("Offen");
        fixture.Clock.Now = now.AddYears(-50);
        await fixture.Add("Uralt und offen");
        fixture.Clock.Now = now;
        using IObservableCache<FeedbackEntry, EntityId> browser = fixture.Manager.Entries.AsObservableCache();
        await FeedbackManagerTests.WaitFor(() => browser.Count == 4);

        await fixture.CleanUp.Run();

        string[] expected = ["Noch nicht abgelaufen", "Offen", "Uralt und offen"];
        await FeedbackManagerTests.WaitFor(() => browser.Count == 3);
        Assert.Equal(expected, fixture.GetTexts());
        await fixture.Restart();
        Assert.Equal(expected, fixture.GetTexts());
    }

    [Fact]
    public async Task RetentionStoredAtTheTimeOfTheRunCounts()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        await fixture.AddClosed("Alt", fixture.Clock.Now.AddMonths(-3));
        await fixture.CleanUp.Run();
        Assert.Equal(["Alt"], fixture.GetTexts());

        Assert.Equal(FeedbackResult.Done, await fixture.Manager.SaveRetention(new FeedbackRetention(3)));
        Assert.Equal(["Alt"], fixture.GetTexts());
        await fixture.Restart();
        Assert.Equal(new FeedbackRetention(3), await fixture.Manager.Retention.FirstAsync());
        await fixture.CleanUp.Run();

        Assert.Empty(fixture.GetTexts());
    }

    [Fact]
    public async Task ReopenedFeedbackStartsANewPeriod()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        FeedbackEntry entry = await fixture.AddClosed("Wieder geöffnet", fixture.Clock.Now.AddMonths(-30));
        await fixture.Manager.Update(entry.Id, FeedbackState.Accepted, null);
        await fixture.CleanUp.Run();
        Assert.Single(fixture.GetTexts());

        await fixture.Manager.Update(entry.Id, FeedbackState.Rejected, null);
        await fixture.CleanUp.Run();
        Assert.Equal(fixture.Clock.Now, fixture.Get(entry.Id)!.Closed);
    }

    /// <summary>The real value could be longer than the default one.</summary>
    [Fact]
    public async Task UnreadableRetentionDeletesNothing()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        await fixture.AddClosed("Alt", fixture.Clock.Now.AddMonths(-100));
        await fixture.Options.AddOrUpdate(FeedbackRetentionStore.OptionKey, new FeedbackRetention(500), SerializerContext.Instance.FeedbackRetention);

        await fixture.CleanUp.Run();

        Assert.Equal(["Alt"], fixture.GetTexts());
        Assert.Equal(FeedbackRetention.Default, await fixture.Manager.Retention.FirstAsync());
    }

    [Fact]
    public async Task OnlyAdditionallyExpiringFeedbackIsCounted()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        DateTimeOffset now = fixture.Clock.Now;
        await fixture.AddClosed("Schon abgelaufen", now.AddMonths(-30));
        await fixture.AddClosed("a", now.AddMonths(-12));
        await fixture.AddClosed("b", now.AddMonths(-7));
        await fixture.Add("Offen");

        Assert.Equal(0, await fixture.Manager.CountExpiring(new FeedbackRetention(24)));
        Assert.Equal(0, await fixture.Manager.CountExpiring(new FeedbackRetention(36)));
        Assert.Equal(1, await fixture.Manager.CountExpiring(new FeedbackRetention(12)));
        Assert.Equal(2, await fixture.Manager.CountExpiring(new FeedbackRetention(6)));
        Assert.Equal(0, await fixture.Manager.CountExpiring(new FeedbackRetention(0)));
    }
}
