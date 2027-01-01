// ReSharper disable All

using System.Collections.Concurrent;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Mails;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests;

public sealed class MailTemplateManagerTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task ThereAreNoTemplatesAtFirst()
    {
        await using Fixture fixture = await Fixture.Create();

        MailTemplateList templates = await fixture.Current();

        Assert.Empty(templates.Templates);
        Assert.True(templates.IsReadable);
    }

    [Fact]
    public async Task SavedTemplatesReachEverySubscriberAndSurviveARestart()
    {
        await using Fixture fixture = await Fixture.Create();
        ConcurrentQueue<MailTemplateList> received = new();
        using IDisposable subscription = fixture.Manager.Templates.Subscribe(received.Enqueue);
        MailTemplate template = Template("Büro");

        Assert.Null(await fixture.Manager.Save(template));

        await WaitUntil(() => received.LastOrDefault()?.Templates.Count == 1);
        Assert.Equal(2, received.Count);
        Assert.Equal(template, Assert.Single((await fixture.Current()).Templates));
        await fixture.Restart();
        Assert.Equal(template, Assert.Single((await fixture.Current()).Templates));
    }

    [Fact]
    public async Task SavingAgainReplacesTheTemplateAndMayRenameIt()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate first = Template("Büro");
        MailTemplate second = Template("Reinigung");
        await fixture.Save(first, second);

        await fixture.Save(first with { Name = "BÜRO", Subject = "Neu" });

        MailTemplateList templates = await fixture.Current();
        Assert.Equal(2, templates.Templates.Count);
        Assert.Contains(first with { Name = "BÜRO", Subject = "Neu" }, templates.Templates);
        Assert.Contains(second, templates.Templates);
    }

    [Fact]
    public async Task DeletedTemplateIsGoneAndCanBeSavedAgain()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate first = Template("Büro");
        MailTemplate second = Template("Reinigung");
        await fixture.Save(first, second);

        Assert.True(await fixture.Manager.Delete(first.Id));
        Assert.False(await fixture.Manager.Delete(first.Id));
        await fixture.Restart();
        Assert.Equal(second, Assert.Single((await fixture.Current()).Templates));

        await fixture.Save(first);
        Assert.Equal(2, (await fixture.Current()).Templates.Count);
    }

    [Fact]
    public async Task ConcurrentChangesOfDifferentTemplatesAllSurvive()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate[] deleted = [.. Enumerable.Range(0, 8).Select(number => Template($"Alt {number}"))];
        await fixture.Save(deleted);
        MailTemplate[] added = [.. Enumerable.Range(0, 8).Select(number => Template($"Neu {number}"))];

        await Task.WhenAll([
                               .. added.Select(template => Task.Run(async () => Assert.Null(await fixture.Manager.Save(template)))),
                               .. deleted.Select(template => Task.Run(async () => Assert.True(await fixture.Manager.Delete(template.Id)))),
                           ])
                  .WaitAsync(Limit, TestContext.Current.CancellationToken);

        await fixture.Restart();
        Assert.Equal(added.Select(template => template.Name), (await fixture.Current()).Templates.Select(template => template.Name).Order());
    }

    [Fact]
    public async Task ConcurrentTemplatesWithTheSameNameAreNotBothSaved()
    {
        await using Fixture fixture = await Fixture.Create();

        ErrorMessage?[] results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => fixture.Manager.Save(Template("Büro")))))
                                            .WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.Single(results, result => result is null);
        Assert.Single((await fixture.Current()).Templates);
    }

    public static TheoryData<string, MailTemplate> InvalidTemplates => new()
    {
        { "Name", Template("") },
        { "Name", Template("vorhanden") },
        { "Name", Template(" VORHANDEN ") },
        { "Empfänger", Template("Neu") with { Recipient = "kein-empfaenger" } },
        { "Empfänger", Template("Neu") with { Recipient = "ä@example.com" } },
        { "Betreff, Zeile 1", Template("Neu") with { Subject = "{{ produkt }}" } },
        { "Zeile je Position, Zeile 1", Template("Neu") with { PositionLine = "{{ for }}" } },
        { "Text, Zeile 2", Template("Neu") with { Text = "{{ positionen }}\n{{ unbekannt }}" } },
        { "Text", Template("Neu") with { Text = "ohne Liste" } },
        { "unvollständig", Template("Neu") with { Text = null! } },
    };

    [Theory]
    [MemberData(nameof(InvalidTemplates), DisableDiscoveryEnumeration = true)]
    public async Task InvalidTemplateIsRejectedByPreviewAndSave(string reason, MailTemplate invalid)
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate existing = Template("Vorhanden");
        await fixture.Save(existing);

        ErrorMessage? saved = await fixture.Manager.Save(invalid);
        ErrorMessage previewed = Assert.IsType<ErrorMessage>((await fixture.Manager.Preview(invalid)).Value);

        Assert.Contains(reason, saved?.Message, StringComparison.Ordinal);
        Assert.Equal(saved?.Message, previewed.Message);
        await fixture.Restart();
        Assert.Equal(existing, Assert.Single((await fixture.Current()).Templates));
    }

    [Fact]
    public async Task RejectedChangeKeepsTheStoredTemplate()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate template = Template("Büro");
        await fixture.Save(template);

        Assert.NotNull(await fixture.Manager.Save(template with { Text = "{{ positionen }}{{ unbekannt }}" }));

        Assert.Equal(template, Assert.Single((await fixture.Current()).Templates));
    }

    [Fact]
    public async Task PreviewStoresNothing()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate template = Template("Büro");
        await fixture.Save(template);

        MailPreview preview = Assert.IsType<MailPreview>((await fixture.Manager.Preview(template with { Subject = "Neu" })).Value);

        Assert.Equal("Neu", preview.Subject);
        Assert.Equal(template, Assert.Single((await fixture.Current()).Templates));
    }

    [Fact]
    public async Task AtMostHundredTemplatesAreStored()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate[] templates = [.. Enumerable.Range(1, 100).Select(number => Template($"Vorlage {number}"))];
        await fixture.Save(templates);

        ErrorMessage? error = await fixture.Manager.Save(Template("Eine zu viel"));

        Assert.Contains("100", error?.Message, StringComparison.Ordinal);
        await fixture.Save(templates[0] with { Name = "Umbenannt" });
        Assert.Equal(100, (await fixture.Current()).Templates.Count);
    }

    [Fact]
    public async Task MailUsesTheCurrentTemplate()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate template = Template("Büro");
        await fixture.Save(template);
        await fixture.Save(template with { Subject = "Geändert" });

        OrderMail mail = Assert.IsType<OrderMail>((await fixture.Manager.CreateMail(template.Id, Input("produkt"))).Value);

        Assert.Equal("Geändert", mail.Subject);
        Assert.Contains("2 x Toner", mail.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReasonForAMissingMailIsReturned()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate template = Template("Büro");
        await fixture.Save(template);

        ErrorMessage changed = Assert.IsType<ErrorMessage>((await fixture.Manager.CreateMail(template.Id, Input("artikel"))).Value);
        await fixture.Manager.Delete(template.Id);
        ErrorMessage deleted = Assert.IsType<ErrorMessage>((await fixture.Manager.CreateMail(template.Id, Input("produkt"))).Value);

        Assert.Contains("erneut öffnen", changed.Message, StringComparison.Ordinal);
        Assert.Contains("gelöscht", deleted.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{", null)]
    [InlineData("{}", null)]
    [InlineData("""{"Templates":[null]}""", null)]
    [InlineData("""{"Templates":[{"Name":"Büro"}]}""", null)]
    [InlineData(null, "Another.Type")]
    public async Task UnreadableTemplatesAreKept(string? value, string? type)
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate template = Template("Büro");
        await fixture.Save(template);
        OptionEntryDb damaged = await fixture.ChangeStoredEntry(entry => entry with { Value = value ?? entry.Value, VerifyData = type ?? entry.VerifyData });
        await fixture.Restart();

        MailTemplateList templates = await fixture.Current();

        Assert.False(templates.IsReadable);
        Assert.Empty(templates.Templates);
        Assert.Contains(fixture.Logger.Entries, entry => entry.Level == LogLevel.Warning);
        Assert.NotNull(await fixture.Manager.Save(Template("Neu")));
        Assert.IsType<ErrorMessage>((await fixture.Manager.Preview(Template("Neu"))).Value);
        Assert.IsType<ErrorMessage>((await fixture.Manager.CreateMail(template.Id, Input("produkt"))).Value);
        Assert.False(await fixture.Manager.Delete(template.Id));
        Assert.Equal(damaged, await fixture.ChangeStoredEntry(entry => entry));
    }

    [Fact]
    public async Task NamesAddressesAndTextsAreNotLogged()
    {
        await using Fixture fixture = await Fixture.Create();
        MailTemplate template = Template("Geheimname") with { Recipient = "geheim@example.com", Subject = "Geheimbetreff {{ datum }}" };
        await fixture.Save(template);
        await fixture.Manager.Save(template with { Subject = "{{ geheim }}" });
        await fixture.Manager.CreateMail(template.Id, Input("produkt", "Geheimwert"));
        await fixture.Manager.CreateMail(template.Id, Input("geheim", "Geheimwert"));
        await fixture.Manager.Delete(template.Id);

        Assert.NotEmpty(fixture.Logger.Entries);
        Assert.DoesNotContain(fixture.Logger.Entries, entry => entry.Text.Contains("geheim", StringComparison.OrdinalIgnoreCase));
    }

    private static MailTemplate Template(string name) => MailTemplate.CreateExample() with { Name = name, Recipient = "a@example.com" };

    private static MailInput Input(string placeholder, string value = "Toner")
        => new([], [new MailPosition([new MailValue(placeholder, MailFieldKind.Text, value), new MailValue("menge", MailFieldKind.Number, "2")])]);

    private static async Task WaitUntil(Func<bool> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private sealed class RecordingLogger : ILogger<MailTemplateManager>
    {
        public ConcurrentQueue<(LogLevel Level, string Text)> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Enqueue((logLevel, $"{formatter(state, exception)} {exception}"));
    }

    /// <summary>The manager with an in-memory database that outlives a simulated restart.</summary>
    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DataOperationManager _database;
        private readonly ServiceProvider _services;

        private Fixture(SqliteConnection connection)
        {
            _connection = connection;
            _services = new ServiceCollection().AddLogging().AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection)).BuildServiceProvider();
            _database = new DataOperationManager(NullLogger<DataOperationManager>.Instance, _services.GetRequiredService<IServiceScopeFactory>());
        }

        public RecordingLogger Logger { get; } = new();

        public IMailTemplateManager Manager { get; private set; } = null!;

        public static async Task<Fixture> Create()
        {
            SqliteConnection connection = new("Data Source=:memory:");
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            Fixture fixture = new(connection);
            await fixture.Restart();
            return fixture;
        }

        public async Task Restart()
        {
            OptionsRepository options = new(new ErrorDispatcher(NullLoggerFactory.Instance), _database);
            await options.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
            Manager = new MailTemplateManager(options, Logger);
        }

        public async Task<MailTemplateList> Current() => await Manager.Templates.FirstAsync().Timeout(Limit);

        public async Task Save(params MailTemplate[] templates)
        {
            foreach (MailTemplate template in templates)
            {
                ErrorMessage? error = await Manager.Save(template);
                Assert.True(error is null, error?.Message);
            }
        }

        public async Task<OptionEntryDb> ChangeStoredEntry(Func<OptionEntryDb, OptionEntryDb> change)
        {
            await using SpoolDataBase context = new(new DbContextOptionsBuilder<SpoolDataBase>().UseSqlite(_connection).Options);
            OptionEntryDb changed = change(await context.Options.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken));
            context.Options.Update(changed);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            return changed;
        }

        public async ValueTask DisposeAsync()
        {
            await _database.Shutdown().WaitAsync(Limit, TestContext.Current.CancellationToken);
            await _services.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
