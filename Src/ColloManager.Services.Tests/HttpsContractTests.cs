// ReSharper disable All

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Serialization;
using ColloManager_Services;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class HttpsContractTests
{
    private static readonly DateTimeOffset End = new(2027, 4, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void StatusReachesTheClientUnchanged()
    {
        HttpsStatus status = new(
            HttpsState.Faulted,
            new HttpsSettings(true, 5443, "C:\\x.pem", "C:\\x.key", true, false),
            "https://BUERO-PC:5443",
            "Der Port ist belegt.",
            new HttpsCertificate(true, End, "3A", "AB", ["NEUER-PC"]),
            new HttpsExpiry(End, true, true),
            true,
            true,
            HttpsRestart.ByHand);

        HttpsStatus actual = RoundTrip(status);

        Assert.Equal(status.Certificate!.UncoveredNames, actual.Certificate!.UncoveredNames);
        // Lists are compared by reference, everything else by value.
        Assert.Equal(status, actual with { Certificate = actual.Certificate with { UncoveredNames = status.Certificate.UncoveredNames } });
        HttpsStatus off = new(HttpsState.Off, new HttpsSettings());
        Assert.Equal(off, RoundTrip(off));
    }

    [Fact]
    public void InputAndResultReachTheOtherSideUnchanged()
    {
        HttpsInput input = new(5443, "C:\\x.pem", "C:\\x.key", "geheim", true);
        HttpsResult result = HttpsResult.Rejected("Grund", HttpsField.Password);

        Assert.Equal(input, RoundTrip(input));
        Assert.Equal(result, RoundTrip(result));
        Assert.Equal(HttpsResult.Done, RoundTrip(HttpsResult.Done));
    }

    [Fact]
    public void WithoutSettingsHttpsIsOffAndHttpIsAllowed()
        => Assert.Equal(new HttpsSettings(false, 5001, null, null, false, true), new HttpsSettings());

    [Fact]
    public void TextOfTheInputNeverContainsThePassword()
        => Assert.DoesNotContain("geheim", new HttpsInput(5001, "C:\\x.pfx", null, "geheim").ToString(), StringComparison.Ordinal);

    [Fact]
    public void FingerprintIsGroupedInPairs() => Assert.Equal("3A:91:C4", HttpsGuide.FormatFingerprint("3A91C4"));

    private static TValue RoundTrip<TValue>(TValue value)
    {
        // The options of the host, then those of the WebAssembly client.
        JsonSerializerOptions server = new(JsonSerializerDefaults.Web)
                                       {
                                           TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance, new DefaultJsonTypeInfoResolver()),
                                           Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
                                       };
        // Without reflection, so that a type missing in the context fails as in the published client.
        JsonSerializerOptions client = new(JsonSerializerDefaults.Web)
                                       {
                                           TypeInfoResolver = SerializerContext.Instance,
                                           Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
                                       };
        return JsonSerializer.Deserialize<TValue>(JsonSerializer.Serialize(value, server), client)!;
    }
}
