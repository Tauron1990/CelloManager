// ReSharper disable All

using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

/// <summary>The rules for the types of finishing and their way between client and server.</summary>
public sealed class FinishingContractTests
{
    private const string TooLong = "Es sind höchstens 50 Zeichen erlaubt.";
    private const string Empty = "Ein Eintrag ist leer.";
    private const string Duplicate = "Ein Eintrag ist doppelt vorhanden.";

    private static readonly JobPart Part = new(EntityId.CreateNew(), null, SpoolName.From("50"), SpoolCategory.From("Matt"), 1, 70, 100, 1);

    private static readonly Job Job = new(EntityId.CreateNew(), EntityId.CreateNew(), "4711", null, new DateOnly(2027, 1, 8), JobUrgency.Rush, [Part]);

    [Fact]
    public void ListHasUpToThirtyDifferentEntries()
    {
        Assert.Null(FinishingList.Empty.FindProblem());
        Assert.Null(Create(30).FindProblem());
        Assert.Equal("Die Liste hat höchstens 30 Einträge.", Create(31).FindProblem());
        Assert.Equal(Duplicate, new FinishingList(["Arbeit A", "Arbeit B", "Arbeit A"]).FindProblem());
        Assert.Equal(Duplicate, new FinishingList(["Ärger", "ÄRGER"]).FindProblem());
    }

    [Theory]
    [InlineData("", Empty)]
    [InlineData("  ", Empty)]
    public void EmptyEntriesAreInvalid(string entry, string expected)
    {
        Assert.Equal(expected, new FinishingList(["Arbeit A", entry]).FindProblem());
        Assert.Equal(expected, new FinishingList(["Arbeit A", entry]).FindSelectionProblem());
    }

    [Fact]
    public void LimitOfTheLengthIncludesItsLastValue()
    {
        Assert.Null(new FinishingList([new string('x', 50)]).FindProblem());
        Assert.Equal(TooLong, new FinishingList(["Arbeit A", new string('x', 51)]).FindProblem());
        Assert.Null(new FinishingList([new string('x', 50)]).FindSelectionProblem());
        Assert.Equal(TooLong, new FinishingList(["Arbeit A", new string('x', 51)]).FindSelectionProblem());
    }

    /// <summary>After "Arbeit A" was renamed to "arbeit a", a part can have both: the old text and the new one.</summary>
    [Fact]
    public void PartHasUpToTenEntriesThatMayDifferOnlyInTheirCase()
    {
        Assert.Null(FinishingList.Empty.FindSelectionProblem());
        Assert.Null(Create(10).FindSelectionProblem());
        Assert.Equal("Ein Teil hat höchstens 10 Einträge.", Create(11).FindSelectionProblem());
        Assert.Equal(Duplicate, new FinishingList(["Arbeit A", "Arbeit A"]).FindSelectionProblem());
        Assert.Null(new FinishingList(["Arbeit A", "arbeit a"]).FindSelectionProblem());
    }

    [Fact]
    public void JobIsCheckedTogetherWithTheSelectionOfEveryPart()
    {
        JobPart second = Part with { Id = EntityId.CreateNew() };

        Assert.Null((Job with { Parts = [Part, second with { Finishing = Create(10) }] }).FindProblem());
        Assert.Equal("Ein Teil hat höchstens 10 Einträge.", (Job with { Parts = [Part, second with { Finishing = Create(11) }] }).FindProblem());
        Assert.Equal(TooLong, (Job with { Parts = [Part, second with { Finishing = new FinishingList([new string('x', 51)]) }] }).FindProblem());
    }

    [Fact]
    public void SurroundingSpacesAreRemoved()
    {
        FinishingList list = new([" Arbeit A ", "Arbeit B\t"]);

        Assert.Equal(["Arbeit A", "Arbeit B"], list.Normalize().Entries);
        Assert.Equal(["Arbeit A", "Arbeit B"], (Job with { Parts = [Part with { Finishing = list }] }).Normalize().Parts[0].Finishing.Entries);
    }

    /// <summary>Otherwise every request with a completed part would look like a change of this part.</summary>
    [Fact]
    public void EqualityDependsOnTheTextsAndTheirOrder()
    {
        FinishingList list = new(["Arbeit A", "Arbeit B"]);
        FinishingList same = new([.. new[] { "Arbeit A", "Arbeit B" }]);

        Assert.Equal(list, same);
        Assert.Equal(list.GetHashCode(), same.GetHashCode());
        Assert.Equal(Part with { Finishing = list }, Part with { Finishing = same });
        Assert.NotEqual(list, new FinishingList(["Arbeit B", "Arbeit A"]));
        Assert.NotEqual(list, new FinishingList(["Arbeit A", "arbeit b"]));
        Assert.NotEqual(list, new FinishingList(["Arbeit A"]));
        Assert.NotEqual(list, new FinishingList(null!));
    }

    [Fact]
    public void SelectionSurvivesTheWayToTheServer()
    {
        SaveJobRequest request = new(Job with { Parts = [Part with { Finishing = new FinishingList(["Arbeit B", "Ä & <b>"]) }, Part] }, []);

        SaveJobRequest received = Deserialize<SaveJobRequest>(Serialize(request));

        Assert.True(received.IsComplete());
        Assert.Equal<JobPart>(request.Job.Parts, received.Job.Parts);
        Assert.Equal(["Arbeit B", "Ä & <b>"], received.Job.Parts[0].Finishing.Entries);
    }

    /// <summary>A browser that still runs the previous version does not send the selection.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MissingSelectionIsEmpty(bool isNull)
    {
        JsonNode json = JsonNode.Parse(Serialize(new SaveJobRequest(Job, [])))!;
        JsonObject part = json["job"]!["parts"]![0]!.AsObject();
        Assert.True(part.Remove("finishing"));
        if(isNull)
        {
            part["finishing"] = null;
        }

        SaveJobRequest received = Deserialize<SaveJobRequest>(json.ToJsonString());

        Assert.True(received.IsComplete());
        Assert.Equal(FinishingList.Empty, received.Job.Parts[0].Finishing);
        Assert.Null(received.Job.Normalize().FindProblem());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"entries":null}""")]
    [InlineData("""{"entries":["Arbeit A",null]}""")]
    public void IncompleteListIsRecognized(string incomplete)
    {
        JsonNode json = JsonNode.Parse(Serialize(new SaveJobRequest(Job, [])))!;
        json["job"]!["parts"]![0]!["finishing"] = JsonNode.Parse(incomplete);

        Assert.False(Deserialize<FinishingList>(incomplete).IsComplete());
        Assert.False(Deserialize<SaveJobRequest>(json.ToJsonString()).IsComplete());
        Assert.True(new FinishingList(["Arbeit A"]).IsComplete());
    }

    /// <summary>Objects are written to the log by accident more easily than their texts.</summary>
    [Fact]
    public void TextOfTheObjectsContainsNoEntry()
    {
        FinishingList list = new(["Geheim"]);

        Assert.DoesNotContain("Geheim", list.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("Geheim", (Part with { Finishing = list }).ToString(), StringComparison.Ordinal);
    }

    private static FinishingList Create(int count) => new([.. Enumerable.Range(1, count).Select(number => $"Arbeit {number}")]);

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, (JsonTypeInfo<T>)CreateOptions().GetTypeInfo(typeof(T)));

    private static T Deserialize<T>(string json) => JsonSerializer.Deserialize(json, (JsonTypeInfo<T>)CreateOptions().GetTypeInfo(typeof(T)))!;

    // Mirrors the options of client and server.
    private static JsonSerializerOptions CreateOptions()
        => new()
           {
               PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };
}
