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

/// <summary>The rules for jobs and their way between client and server.</summary>
public sealed class JobContractTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 31, 12, 0, 0, TimeSpan.Zero);

    private static readonly JobPart Part = new(EntityId.CreateNew(), "Umschlag", SpoolName.From("50"), SpoolCategory.From("Matt"), 2, 48.7m, 33m, 2500);

    private static readonly Job Valid = new(EntityId.CreateNew(), EntityId.CreateNew(), "4711", "Müller", new DateOnly(2027, 1, 8), JobUrgency.Rush, [Part]);

    private static readonly SaveJobRequest Request = new(Valid, [EntityId.CreateNew()]);

    [Theory]
    [InlineData(null, "Bitte eine Nummer oder einen Namen eingeben.")]
    [InlineData("", "Bitte eine Nummer oder einen Namen eingeben.")]
    [InlineData(" \t ", "Bitte eine Nummer oder einen Namen eingeben.")]
    [InlineData("4711", null)]
    public void NameIsRequired(string? name, string? expected) => Assert.Equal(expected, JobRules.CheckName(name));

    [Fact]
    public void LimitsOfTextsIncludeTheirLastValueAndIgnoreSurroundingSpaces()
    {
        Assert.Null(JobRules.CheckName($" {new string('x', 50)} "));
        Assert.Equal("Es sind höchstens 50 Zeichen erlaubt.", JobRules.CheckName(new string('x', 51)));
        Assert.Null(JobRules.CheckCustomer(null));
        Assert.Null(JobRules.CheckCustomer(new string('x', 100)));
        Assert.Equal("Es sind höchstens 100 Zeichen erlaubt.", JobRules.CheckCustomer(new string('x', 101)));
        Assert.Null(JobRules.CheckLabel(null));
        Assert.Null(JobRules.CheckLabel(new string('x', 50)));
        Assert.Equal("Es sind höchstens 50 Zeichen erlaubt.", JobRules.CheckLabel(new string('x', 51)));
    }

    [Theory]
    [InlineData("1", null)]
    [InlineData("200", null)]
    [InlineData("48.7", null)]
    [InlineData("70.00", null)]
    [InlineData("0.9", "Der Wert muss zwischen 1 und 200 liegen.")]
    [InlineData("200.1", "Der Wert muss zwischen 1 und 200 liegen.")]
    [InlineData("-70", "Der Wert muss zwischen 1 und 200 liegen.")]
    [InlineData("48.75", "Es ist höchstens eine Nachkommastelle erlaubt.")]
    public void SizeIsInCentimetersWithOneDecimal(string size, string? expected)
        => Assert.Equal(expected, JobRules.CheckSize(decimal.Parse(size, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData(1, true)]
    [InlineData(1_000_000, true)]
    [InlineData(0, false)]
    [InlineData(1_000_001, false)]
    public void NumberOfSheetsIsLimited(int sheets, bool isValid)
        => Assert.Equal(isValid ? null : "Der Wert muss zwischen 1 und 1.000.000 liegen.", JobRules.CheckSheets(sheets));

    [Fact]
    public void JobHasOneToTwentyPartsWithDifferentIds()
    {
        Assert.Null(Valid.FindProblem());
        Assert.Equal("Ein Auftrag hat 1 bis 20 Teile.", (Valid with { Parts = [] }).FindProblem());
        Assert.Null((Valid with { Parts = CreateParts(20) }).FindProblem());
        Assert.Equal("Ein Auftrag hat 1 bis 20 Teile.", (Valid with { Parts = CreateParts(21) }).FindProblem());
        Assert.Equal("Ein Teil ist doppelt vorhanden.", (Valid with { Parts = [Part, Part] }).FindProblem());
    }

    /// <summary>The second part is checked as well, and no reason repeats the input, because it may be logged.</summary>
    [Fact]
    public void EveryFieldIsChecked()
    {
        string secret = new('G', 101);
        Job[] invalid =
        [
            Valid with { Name = secret },
            Valid with { Customer = secret },
            Valid with { Urgency = (JobUrgency)3 },
            WithSecond(part => part with { Label = secret }),
            WithSecond(part => part with { FoilName = SpoolName.Empty }),
            WithSecond(part => part with { FoilCategory = SpoolCategory.Empty }),
            WithSecond(part => part with { Sides = 0 }),
            WithSecond(part => part with { Sides = 3 }),
            WithSecond(part => part with { Width = 0 }),
            WithSecond(part => part with { Length = 201 }),
            WithSecond(part => part with { Sheets = 0 }),
        ];

        Assert.All(
            invalid,
            job =>
            {
                string? problem = job.FindProblem();
                Assert.NotNull(problem);
                Assert.DoesNotContain("GG", problem, StringComparison.Ordinal);
            });
    }

    [Fact]
    public void SurroundingSpacesAreRemovedAndEmptyTextsAreMissing()
    {
        Job job = (Valid with { Name = "  47 11 ", Customer = "  ", Parts = [Part with { Label = " Umschlag " }, Part with { Label = "" }] }).Normalize();

        Assert.Equal(("47 11", null), (job.Name, job.Customer));
        Assert.Equal(["Umschlag", null], job.Parts.Select(part => part.Label));
    }

    [Fact]
    public void RetentionIsTwoYearsByDefaultAndLimited()
    {
        Assert.Equal(24, JobRetention.Default.Months);
        Assert.Null(new JobRetention(1).FindProblem());
        Assert.Null(new JobRetention(120).FindProblem());
        Assert.Equal("Der Wert muss zwischen 1 und 120 liegen.", new JobRetention(0).FindProblem());
        Assert.Equal("Der Wert muss zwischen 1 und 120 liegen.", new JobRetention(121).FindProblem());
    }

    [Fact]
    public void RetentionEndsAfterFullMonths()
    {
        Assert.True(new JobRetention(1).IsExpired(Now.AddMonths(-1), Now));
        Assert.False(new JobRetention(1).IsExpired(Now.AddMonths(-1).AddSeconds(1), Now));
    }

    [Fact]
    public void EverythingSurvivesTheWayBetweenClientAndServer()
    {
        Job completed = Valid with { Customer = null, Parts = [Part with { Label = null, Completed = Now }], Completed = Now };
        JobList list = new([Valid, completed], EntityId.CreateNew());

        Assert.Equal(Describe(list.Open), Describe(Send(list).Open));
        Assert.Equal(list.CompletedVersion, Send(list).CompletedVersion);
        Assert.Equal(Describe([completed]), Describe(Send(new CompletedJobs([completed], true)).Jobs));
        Assert.True(Send(new CompletedJobs([], true)).HasOlder);
        Assert.Equal(Request.BasedOn, Send(Request).BasedOn);
        Assert.Equal(Describe([Valid]), Describe([Send(Request).Job]));
        Assert.Equal(JobResult.Done(true), Send(JobResult.Done(true)));
        Assert.Equal(JobResult.AlreadyCompleted, Send(JobResult.AlreadyCompleted));
        Assert.Equal(new JobRetention(7), Send(new JobRetention(7)));
    }

    /// <summary>The date must not pass a time zone on its way.</summary>
    [Fact]
    public void DueDateAndUrgencyAreReadable()
    {
        JsonNode json = JsonNode.Parse(JsonSerializer.Serialize(Valid, GetTypeInfo<Job>()))!;

        Assert.Equal("2027-01-08", json["dueDate"]!.GetValue<string>());
        Assert.Equal("Rush", json["urgency"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("id")]
    [InlineData("version")]
    [InlineData("name")]
    [InlineData("parts")]
    public void RequestWithoutARequiredPropertyIsIncomplete(string property)
    {
        JsonNode json = JsonNode.Parse(JsonSerializer.Serialize(Request, GetTypeInfo<SaveJobRequest>()))!;
        Assert.True(json.Deserialize(GetTypeInfo<SaveJobRequest>())!.IsComplete());

        Assert.True(json["job"]!.AsObject().Remove(property));

        Assert.False(json.Deserialize(GetTypeInfo<SaveJobRequest>())!.IsComplete());
    }

    private static ImmutableList<JobPart> CreateParts(int count) => [.. Enumerable.Range(0, count).Select(_ => Part with { Id = EntityId.CreateNew() })];

    private static Job WithSecond(Func<JobPart, JobPart> change) => Valid with { Parts = [Part, change(Part with { Id = EntityId.CreateNew() })] };

    // Lists are compared by reference.
    private static string[] Describe(IEnumerable<Job> jobs) => [.. jobs.Select(job => $"{job with { Parts = [] }} {string.Join(';', job.Parts)}")];

    private static T Send<T>(T value) => JsonSerializer.Deserialize(JsonSerializer.Serialize(value, GetTypeInfo<T>()), GetTypeInfo<T>())!;

    // Mirrors the options of host and client.
    private static JsonTypeInfo<T> GetTypeInfo<T>()
    {
        JsonSerializerOptions options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance) };
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
        return (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
    }
}
