// ReSharper disable All

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Mails;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class MailTemplateSerializationTests
{
    private static readonly MailTemplate Template = new(
        EntityId.CreateNew(),
        "Büro",
        "a@example.com",
        "Betreff",
        [new MailField("Standort", "standort", MailFieldKind.Choice, true, "Süd", ["Nord", "Süd"])],
        [new MailField("Menge", "menge", MailFieldKind.Number, false, "2.5", [])],
        "{{ menge }}",
        "{{ positionen }}");

    [Fact]
    public void RoundTripsTheTemplates()
    {
        MailTemplateList read = RoundTrip(new MailTemplateList([Template], true));

        Assert.True(read.IsReadable);
        AssertSame(Template, Assert.Single(read.Templates));
        AssertSame(Template, RoundTrip(Template));
        AssertSame(Template, Assert.Single(RoundTrip(new StoredMailTemplates([Template])).Templates));
    }

    [Fact]
    public void RoundTripsInputAndPreview()
    {
        CreateMailRequest request = new(Template.Id, new MailInput([new MailValue("standort", MailFieldKind.Choice, "Nord")], [new MailPosition([new MailValue("menge", MailFieldKind.Number, "3")])]));

        CreateMailRequest read = RoundTrip(request);

        Assert.Equal(request.TemplateId, read.TemplateId);
        Assert.Equal(request.Input.Values, read.Input.Values);
        Assert.Equal(request.Input.Positions[0].Values, Assert.Single(read.Input.Positions).Values);
        Assert.Equal(new MailPreview("Betreff", "Text"), RoundTrip(new MailPreview("Betreff", "Text")));
    }

    /// <summary>The names survive a later change of the order, unlike numbers.</summary>
    [Fact]
    public void KindIsStoredByItsName()
        => Assert.Contains("\"Choice\"", JsonSerializer.Serialize(Template, CreateServerOptions()), StringComparison.Ordinal);

    [Fact]
    public void MissingPropertiesAreNoticed()
    {
        JsonObject complete = JsonNode.Parse(JsonSerializer.Serialize(Template, CreateServerOptions()))!.AsObject();
        Assert.True(Read(complete).IsComplete());

        foreach (string name in complete.Select(property => property.Key).ToArray())
        {
            JsonObject incomplete = complete.DeepClone().AsObject();
            Assert.True(incomplete.Remove(name));
            Assert.False(Read(incomplete).IsComplete(), name);
        }
    }

    private static MailTemplate Read(JsonObject json) => json.Deserialize((JsonTypeInfo<MailTemplate>)CreateClientOptions().GetTypeInfo(typeof(MailTemplate)))!;

    private static void AssertSame(MailTemplate expected, MailTemplate? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal((expected.Id, expected.Name, expected.Recipient, expected.Subject, expected.PositionLine, expected.Text), (actual.Id, actual.Name, actual.Recipient, actual.Subject, actual.PositionLine, actual.Text));
        foreach ((MailField first, MailField second) in expected.Fields.Concat(expected.PositionFields).Zip(actual.Fields.Concat(actual.PositionFields)))
        {
            Assert.Equal((first.Label, first.Placeholder, first.Kind, first.IsRequired, first.DefaultValue), (second.Label, second.Placeholder, second.Kind, second.IsRequired, second.DefaultValue));
            Assert.Equal(first.Options, second.Options);
        }
    }

    private static T RoundTrip<T>(T value)
    {
        string json = JsonSerializer.Serialize(value, CreateServerOptions());
        return JsonSerializer.Deserialize(json, (JsonTypeInfo<T>)CreateClientOptions().GetTypeInfo(typeof(T)))!;
    }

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
