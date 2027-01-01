// ReSharper disable All

using System.Collections.Immutable;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Serialization;
using DynamicData;
using Xunit;

namespace ColloManager.Services.Tests;

/// <summary>The rules for feedback and its way between client and server.</summary>
public sealed class FeedbackContractTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 31, 12, 0, 0, TimeSpan.Zero);

    private static readonly FeedbackContext Context = new(
        "3.2.0", "Bestellungen", "/Orders", "Edge 143 unter Windows", [new FeedbackMessage(Now, true, LogSeverity.Warning, "Quelle: <b>Text</b>")]);

    private static readonly FeedbackSubmission Submission = new(EntityId.CreateNew(), FeedbackKind.Wish, "Zeile 1\n  <b>Zeile 2</b> „ü“ 😀", "Petra", Context);

    private static readonly FeedbackEntry Entry = new(
        EntityId.CreateNew(), FeedbackKind.Problem, "Text", null, Now, Context, FeedbackState.New, null, null);

    [Theory]
    [InlineData(null, "Bitte einen Text eingeben.")]
    [InlineData("", "Bitte einen Text eingeben.")]
    [InlineData(" \n\t ", "Bitte einen Text eingeben.")]
    [InlineData("x", null)]
    public void TextIsRequired(string? text, string? expected) => Assert.Equal(expected, FeedbackRules.CheckText(text));

    [Fact]
    public void LimitsIncludeTheirLastValue()
    {
        Assert.Null(FeedbackRules.CheckText(new string('x', 4000)));
        Assert.Equal("Es sind höchstens 4.000 Zeichen erlaubt.", FeedbackRules.CheckText(new string('x', 4001)));
        Assert.Null(FeedbackRules.CheckName(null));
        Assert.Null(FeedbackRules.CheckName(new string('x', 50)));
        Assert.Equal("Es sind höchstens 50 Zeichen erlaubt.", FeedbackRules.CheckName(new string('x', 51)));
        Assert.Null(FeedbackRules.CheckAnswer(null));
        Assert.Null(FeedbackRules.CheckAnswer(new string('x', 1000)));
        Assert.Equal("Es sind höchstens 1.000 Zeichen erlaubt.", FeedbackRules.CheckAnswer(new string('x', 1001)));
    }

    [Fact]
    public void ShortenedTextKeepsTheLimitAndWholeCharacters()
    {
        Assert.Equal("12345", FeedbackRules.Shorten("12345", 5));
        Assert.Equal("1234…", FeedbackRules.Shorten("123456", 5));
        Assert.Equal("123…", FeedbackRules.Shorten("123😀56", 5));
    }

    [Fact]
    public void SubmissionThatTheFormNeverSendsIsIncomplete()
    {
        Assert.True(Submission.IsComplete());
        FeedbackMessage message = Context.Messages[0];
        FeedbackContext[] unusable =
        [
            Context with { Messages = [.. Enumerable.Repeat(message, 6)] },
            Context with { Messages = [message with { Text = new string('x', 201) }] },
            Context with { Messages = [message with { Severity = (LogSeverity)9 }] },
            Context with { Messages = [null!] },
            Context with { Messages = null! },
            Context with { Address = new string('x', 501) },
            Context with { Browser = new string('x', 101) },
            Context with { PageTitle = null! },
            Context with { Version = null! },
        ];

        Assert.All(unusable, context => Assert.False((Submission with { Context = context }).IsComplete()));
        Assert.False((Submission with { Context = null! }).IsComplete());
        Assert.False((Submission with { Text = null! }).IsComplete());
        Assert.False((Submission with { Kind = (FeedbackKind)9 }).IsComplete());
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public void RetentionHasLimits(int months, bool isValid)
        => Assert.Equal(isValid ? null : "Der Wert muss zwischen 1 und 120 liegen.", new FeedbackRetention(months).FindProblem());

    [Fact]
    public void RetentionIsTwoYearsByDefault() => Assert.Equal(24, FeedbackRetention.Default.Months);

    /// <summary>A month ends on the last day of a shorter month.</summary>
    [Fact]
    public void OnlyClosedFeedbackExpiresAfterTheRetentionTime()
    {
        FeedbackEntry closed = Entry with { State = FeedbackState.Done, Closed = Now };
        DateTimeOffset end = new(2027, 2, 28, 12, 0, 0, TimeSpan.Zero);

        Assert.False(new FeedbackRetention(1).IsExpired(closed, end.AddTicks(-1)));
        Assert.True(new FeedbackRetention(1).IsExpired(closed, end));
        Assert.False(new FeedbackRetention(2).IsExpired(closed, end));
        Assert.False(new FeedbackRetention(1).IsExpired(Entry, Now.AddYears(50)));
        Assert.False(new FeedbackRetention(1).IsExpired(Entry with { State = FeedbackState.Accepted }, Now.AddYears(50)));
    }

    [Fact]
    public void TimeOfClosingChangesOnlyWithClosingAndReopening()
    {
        FeedbackEntry accepted = Entry.Change(FeedbackState.Accepted, "Kommt", Now);
        Assert.Equal((FeedbackState.Accepted, "Kommt", null), (accepted.State, accepted.Answer, accepted.Closed));

        FeedbackEntry done = accepted.Change(FeedbackState.Done, "Fertig", Now.AddDays(1));
        Assert.Equal(Now.AddDays(1), done.Closed);
        Assert.Equal(Now.AddDays(1), done.Change(FeedbackState.Done, "Andere Antwort", Now.AddDays(2)).Closed);
        Assert.Equal(Now.AddDays(1), done.Change(FeedbackState.Rejected, null, Now.AddDays(2)).Closed);

        FeedbackEntry reopened = done.Change(FeedbackState.New, null, Now.AddDays(3));
        Assert.Null(reopened.Closed);
        Assert.Equal(Now.AddDays(4), reopened.Change(FeedbackState.Rejected, null, Now.AddDays(4)).Closed);
    }

    [Fact]
    public void RoundTripsEverythingBetweenClientAndServer()
    {
        FeedbackSubmission submission = RoundTrip(Submission);
        Assert.Equal((Submission.Id, Submission.Kind, Submission.Text, Submission.Name), (submission.Id, submission.Kind, submission.Text, submission.Name));
        AssertSame(Context, submission.Context);

        FeedbackEntry entry = Entry with { State = FeedbackState.Rejected, Answer = "Nein", Closed = Now.AddDays(1) };
        Change<FeedbackEntry, EntityId> change = Assert.Single(RoundTrip(new[] { new Change<FeedbackEntry, EntityId>(ChangeReason.Add, entry.Id, entry) }));
        Assert.Equal(entry with { Context = change.Current.Context }, change.Current);
        AssertSame(Context, change.Current.Context);

        Assert.Equal(new FeedbackRetention(7), RoundTrip(new FeedbackRetention(7)));
        FeedbackUpdateRequest request = new(entry.Id, FeedbackState.Done, null);
        Assert.Equal(request, RoundTrip(request));
        Assert.All(Enum.GetValues<FeedbackAccess>(), access => Assert.Equal(access, RoundTrip(access)));
    }

    [Fact]
    public void MissingPropertiesAreNoticed()
    {
        JsonObject complete = JsonNode.Parse(JsonSerializer.Serialize(Submission, CreateServerOptions()))!.AsObject();
        foreach (string name in complete.Select(property => property.Key).Where(name => name is not "name").ToArray())
        {
            JsonObject incomplete = complete.DeepClone().AsObject();
            Assert.True(incomplete.Remove(name));
            Assert.False(IsAccepted(incomplete), name);
        }

        Assert.Throws<JsonException>(() => Read<FeedbackRetention>("{}"));
        Assert.Throws<JsonException>(() => Read<FeedbackUpdateRequest>($$"""{"id":"{{Entry.Id.Value}}"}"""));
    }

    private static bool IsAccepted(JsonObject json)
    {
        try
        {
            return Read<FeedbackSubmission>(json.ToJsonString()).IsComplete();
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void AssertSame(FeedbackContext expected, FeedbackContext actual)
    {
        Assert.Equal(expected.Messages, actual.Messages);
        Assert.Equal(expected with { Messages = ImmutableList<FeedbackMessage>.Empty }, actual with { Messages = ImmutableList<FeedbackMessage>.Empty });
    }

    private static T RoundTrip<T>(T value)
    {
        T received = Read<T>(JsonSerializer.Serialize(value, CreateServerOptions()));
        return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(received, (JsonTypeInfo<T>)CreateClientOptions().GetTypeInfo(typeof(T))), CreateServerOptions())!;
    }

    private static T Read<T>(string json) => JsonSerializer.Deserialize(json, (JsonTypeInfo<T>)CreateClientOptions().GetTypeInfo(typeof(T)))!;

    // Mirrors ConfigureHttpJsonOptions in the ASP.NET Core host.
    private static JsonSerializerOptions CreateServerOptions()
        => new(JsonSerializerDefaults.Web)
           {
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance, new DefaultJsonTypeInfoResolver()),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };

    // Mirrors the options configured in the WebAssembly client.
    private static JsonSerializerOptions CreateClientOptions()
        => new()
           {
               PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
               Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };
}
