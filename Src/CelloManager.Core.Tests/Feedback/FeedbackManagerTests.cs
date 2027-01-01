// ReSharper disable All

using System.Reactive.Linq;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Logging;
using DynamicData;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Core.Tests.Feedback;

public sealed class FeedbackManagerTests
{
    [Fact]
    public async Task SubmittedFeedbackIsNewAndSurvivesARestartUnchanged()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        const string text = "  Zeile 1\r\n\tZeile 2 <script>alert('x')</script> „ü“ 😀  ";
        FeedbackMessage message = new(fixture.Clock.Now.AddMinutes(-2), true, LogSeverity.Warning, "Quelle: Text");
        FeedbackSubmission submission = FeedbackFixture.NewSubmission(text, "Petra") with
                                        {
                                            Kind = FeedbackKind.Wish, Context = FeedbackFixture.Context with { Messages = [message] },
                                        };

        Assert.Null(await fixture.Manager.Submit(submission));
        await fixture.Restart();

        FeedbackEntry stored = Assert.Single(fixture.Repository.GetAll());
        Assert.Equal(
            (submission.Id, FeedbackKind.Wish, text, "Petra", fixture.Clock.Now, FeedbackState.New),
            (stored.Id, stored.Kind, stored.Text, stored.Name, stored.Time, stored.State));
        Assert.Null(stored.Answer);
        Assert.Null(stored.Closed);
        Assert.Equal([message], stored.Context.Messages);
        Assert.Equal(("3.2.0", "Bestellungen", "/Orders", "Edge 143 unter Windows"), (stored.Context.Version, stored.Context.PageTitle, stored.Context.Address, stored.Context.Browser));
    }

    [Fact]
    public async Task InvalidFeedbackIsRejectedAndNotStored()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();

        Assert.Equal("Bitte einen Text eingeben.", (await fixture.Manager.Submit(FeedbackFixture.NewSubmission(" ")))?.Message);
        Assert.NotNull(await fixture.Manager.Submit(FeedbackFixture.NewSubmission(new string('x', 4001))));
        Assert.NotNull(await fixture.Manager.Submit(FeedbackFixture.NewSubmission("x", new string('x', 51))));
        Assert.NotNull(await fixture.Manager.Submit(FeedbackFixture.NewSubmission() with { Context = null! }));

        Assert.Empty(fixture.Repository.GetAll());
    }

    [Fact]
    public async Task RepeatedSubmissionIsStoredOnlyOnce()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        FeedbackSubmission submission = FeedbackFixture.NewSubmission("Erster Text");

        await Task.WhenAll(fixture.Manager.Submit(submission), fixture.Manager.Submit(submission));
        Assert.Single(fixture.Repository.GetAll());

        // Changed after an answer that was lost: nothing may be lost and nothing may be overwritten.
        Assert.Null(await fixture.Manager.Submit(submission with { Text = "Geänderter Text" }));
        Assert.Equal(["Erster Text", "Geänderter Text"], fixture.GetTexts());
    }

    [Fact]
    public async Task EveryStateCanBeChangedToEveryOtherAndTheAnswerCanBeRemoved()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        FeedbackEntry entry = await fixture.Add();
        foreach (FeedbackState from in Enum.GetValues<FeedbackState>())
        {
            foreach (FeedbackState to in Enum.GetValues<FeedbackState>())
            {
                Assert.Equal(FeedbackResult.Done, await fixture.Manager.Update(entry.Id, from, "Antwort"));
                Assert.Equal(FeedbackResult.Done, await fixture.Manager.Update(entry.Id, to, $"Zu {to}"));
                Assert.Equal((to, $"Zu {to}"), (fixture.Get(entry.Id)!.State, fixture.Get(entry.Id)!.Answer));
            }
        }

        Assert.Equal(FeedbackResult.Done, await fixture.Manager.Update(entry.Id, FeedbackState.Accepted, " "));
        await fixture.Restart();

        FeedbackEntry stored = fixture.Get(entry.Id)!;
        Assert.Null(stored.Answer);
        Assert.Equal((entry.Kind, entry.Text, entry.Name, entry.Time), (stored.Kind, stored.Text, stored.Name, stored.Time));
    }

    [Fact]
    public async Task InvalidChangesAreRejected()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        FeedbackEntry entry = await fixture.Add();

        FeedbackResult tooLong = await fixture.Manager.Update(entry.Id, FeedbackState.Done, new string('x', 1001));

        Assert.Equal(FeedbackResult.Invalid("Es sind höchstens 1.000 Zeichen erlaubt."), tooLong);
        Assert.Equal(FeedbackOutcome.Invalid, (await fixture.Manager.Update(entry.Id, (FeedbackState)9, null)).Outcome);
        Assert.Equal(FeedbackOutcome.Invalid, (await fixture.Manager.SaveRetention(new FeedbackRetention(0))).Outcome);
        Assert.Equal(FeedbackState.New, fixture.Get(entry.Id)!.State);
        Assert.Equal(FeedbackRetention.Default, await fixture.Manager.Retention.FirstAsync());
    }

    [Fact]
    public async Task DeletedFeedbackDoesNotReturnWithALateChange()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        FeedbackEntry entry = await fixture.Add("Gelöscht");
        await fixture.Add("Bleibt");

        Assert.Equal(FeedbackResult.Done, await fixture.Manager.Delete(entry.Id));

        Assert.Equal(FeedbackResult.NotFound, await fixture.Manager.Update(entry.Id, FeedbackState.Done, null));
        Assert.Equal(FeedbackResult.NotFound, await fixture.Manager.Delete(entry.Id));
        await fixture.Restart();
        Assert.Equal(["Bleibt"], fixture.GetTexts());
    }

    [Theory]
    [InlineData(FeedbackAccess.ReadOnly)]
    [InlineData(FeedbackAccess.Proxy)]
    [InlineData(FeedbackAccess.Container)]
    public async Task OnlyThePcOfTheServerMayChangeSomething(FeedbackAccess access)
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        FeedbackEntry entry = await fixture.Add("Geheimer Text");
        fixture.Access.Current = access;
        fixture.Logger.Entries.Clear();

        Assert.Equal(access, await fixture.Manager.GetAccess());
        Assert.Equal(FeedbackResult.Forbidden, await fixture.Manager.Update(entry.Id, FeedbackState.Done, "Geheime Antwort"));
        Assert.Equal(FeedbackResult.Forbidden, await fixture.Manager.Delete(entry.Id));
        Assert.Equal(FeedbackResult.Forbidden, await fixture.Manager.SaveRetention(new FeedbackRetention(1)));

        Assert.Equal(3, fixture.Logger.Entries.Count(logged => logged.Level == LogLevel.Warning));
        Assert.DoesNotContain(fixture.Logger.Entries, logged => logged.Text.Contains("Geheim", StringComparison.Ordinal));
        Assert.Equal(entry, Assert.Single(fixture.Repository.GetAll()));
        Assert.Equal(FeedbackRetention.Default, await fixture.Manager.Retention.FirstAsync());

        Assert.Null(await fixture.Manager.Submit(FeedbackFixture.NewSubmission("Noch eine")));
        Assert.Equal(2, fixture.Repository.GetAll().Count);
    }

    [Fact]
    public async Task EveryChangeIsPublished()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        using IObservableCache<FeedbackEntry, EntityId> browser = fixture.Manager.Entries.AsObservableCache();

        FeedbackEntry entry = await fixture.Add();
        await WaitFor(() => browser.Lookup(entry.Id).HasValue);
        await fixture.Manager.Update(entry.Id, FeedbackState.Accepted, "Kommt");
        await WaitFor(() => browser.Lookup(entry.Id) is { HasValue: true, Value.Answer: "Kommt" });
        await fixture.Manager.Delete(entry.Id);
        await WaitFor(() => browser.Count == 0);
    }

    /// <summary>A browser must never show what was not stored.</summary>
    [Fact]
    public async Task FailedDatabaseChangesNothing()
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        FeedbackEntry entry = await fixture.Add();
        await fixture.Execute(
            """
            CREATE TRIGGER FailInsert BEFORE INSERT ON Feedback BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;
            CREATE TRIGGER FailUpdate BEFORE UPDATE ON Feedback BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;
            CREATE TRIGGER FailDelete BEFORE DELETE ON Feedback BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;
            """);

        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Manager.Submit(FeedbackFixture.NewSubmission()));
        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Manager.Update(entry.Id, FeedbackState.Done, null));
        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Manager.Delete(entry.Id));

        Assert.Equal(entry, Assert.Single(fixture.Repository.GetAll()));
    }

    /// <summary>Feedback is less important than the stock, so it must never keep the server from starting.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"messages\":5}")]
    public async Task UnreadableDetailsDoNotPreventTheStart(string json)
    {
        await using FeedbackFixture fixture = await FeedbackFixture.Create();
        await fixture.Add("Lesbar");
        await fixture.Execute($"UPDATE Feedback SET Context = '{json}';");

        await fixture.Restart();

        FeedbackEntry stored = Assert.Single(fixture.Repository.GetAll());
        Assert.Equal("Lesbar", stored.Text);
        Assert.True(stored.Context.IsComplete());
    }

    internal static async Task WaitFor(Func<bool> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(FeedbackFixture.Limit);
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }
}
