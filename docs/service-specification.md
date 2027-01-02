# Service specification

How a service is defined, implemented and carried from the backend to the client. It is the basis for every new feature that needs data or logic from the server.

- **Must** marks a rule that keeps the application working. **Should** marks a convention; deviate only with a reason.
- `Sample` stands for the name of the feature. The code was compiled and tested in a disposable copy of the repository; it is not part of the solution.
- `AGENTS.md` takes precedence on data safety, deployment and UI rules. [Workflow.md](../Workflow.md) and [workflow/planning.md](workflow/planning.md) govern planning: a new service spans several layers and therefore needs a plan.

## The principle

A service is **one interface with two implementations**. The interface lives in the shared project; the server implements it with real logic and the client with a proxy. View models know only the interface, so they contain no HTTP, URLs or JSON and can be tested with a fake.

```text
                    ISampleManager (ColloManager.Services)
                   /                                      \
      SampleManager (Core)                      SampleManagerApi (Client/Core)
      logic, on the server                      proxy, in the browser
```

Commands and state take separate paths:

```text
Command  View -> ViewModel -> ISampleManager = client proxy -> ISampleManagerApi
              == HTTP ==> endpoint -> ISampleManager = manager -> repository -> database, then cache

State    cache -> repository -> manager -> EventsApiHelper
              == SSE /api/Events ==> IEventApiConnection -> EventApi -> client proxy -> ViewModel -> View
```

A command returns only its outcome. The changed state arrives through the event stream, in every open browser and not only in the one that sent the command. View models **must not** update lists themselves after a command.

## Layers

Paths are relative to `Src`. `Client` and `Host` are the projects `CelloManager.UI.Hosting.Client` and `CelloManager.UI.Hosting` below `CelloManager.UI.Hosting`.

| # | Layer | Location | Responsibility |
|---|---|---|---|
| 1 | Domain types | `ColloManager.Services/Data` | Value objects and records with their validation |
| 2 | Contract | `ColloManager.Services/Logic/<Area>` | Interface, request and result types |
| 3 | Serialization | `ColloManager.Services/SerializerContext.cs`, `SSEventNames.cs` | JSON metadata, event names |
| 4 | Database | `CelloManager.Data` | EF entity, `DbSet`, migration |
| 5 | Repository | `CelloManager.Core/Data` | Cache, persistence, atomic changes |
| 6 | Manager | `CelloManager.Core/Logic/<Area>` | Business rules, logging |
| 7 | Endpoints | `Host/Services` | Routes, request validation, status codes |
| 8 | Event source | `Host/Services/EventsApiHelper.cs` | Sends the streams of all services |
| 9 | Client transport | `Client/Core` | REST interface, event connection and cache |
| 10 | Client proxy | `Client/Core` | Implements the contract on top of 9 |
| 11 | View model and view | `CelloManager.UI/ViewModels/<Area>`, `CelloManager.UI/Components/<Area>` | Presentation; see "UI development" in `AGENTS.md` |

`ColloManager.Services` references no other project. `CelloManager.UI` references only `ColloManager.Services`, never Core or the host. A feature without stored data skips layer 4, one without live state skips the event parts. A feature that only offers live state, such as `IServerLogManager`, skips the endpoints and the REST interface.

## 1. Domain types

- Values with rules **must** be Vogen value objects instead of plain `string`, `int` or `double`. `Validate` holds the rule and `NormalizeInput` the clean-up, so that server and client share both. Validation messages are German because users see them.
- Entities are immutable `sealed record`s that implement `IHasId`.
- If a natural key identifies the entity, derive the id from it with `EntityId.Create` and a namespace GUID of its own. This prevents duplicates. Otherwise use `EntityId.CreateNew()`. Never change a namespace GUID later: every stored id would become invalid.
- Misspelled names such as `Compled`, `Knowen` and `Lenght` are part of contracts and JSON. Keep them where they exist, but do not use them in new names.

```csharp
[ValueObject<string>]
public sealed partial class SampleName
{
    private static string NormalizeInput(string input) => input.Trim();

    private static Validation Validate(string input)
        => string.IsNullOrEmpty(input) ? Validation.Invalid("Der Name darf nicht leer sein") : Validation.Ok;
}

public sealed record SampleData(EntityId Id, SampleName Name, SpoolAmount Amount) : IHasId
{
    private static readonly Guid Namespace = new("<new guid>");

    public static EntityId CreateId(SampleName name) => EntityId.Create(Namespace, name);

    public static SampleData New(SampleName name, SpoolAmount amount) => new(CreateId(name), name, amount);
}
```

## 2. Contract

```csharp
public interface ISampleManager
{
    IObservable<IChangeSet<SampleData, EntityId>> Samples { get; }

    Task<Maybe<SampleData>> Find(SampleName name);

    Task Save(SampleData sample);

    /// <summary>Returns false if the sample does not exist.</summary>
    Task<bool> Delete(EntityId id);
}
```

- **State** is a property: `IObservable<IChangeSet<TItem, TKey>>` for collections, `IObservable<TValue>` for single values such as totals or flags.
- **Actions and queries** are methods that return `Task` or `Task<T>`, even if the server answers from memory, because the client always needs a request.
- An outcome that is part of normal use is a return value, not an exception. Document what `false` means.
- The interface **must not** contain anything specific to one side: no `HttpClient`, `IResult`, `DbContext` or EF entity.

| Outcome | Return type |
|---|---|
| Always succeeds, or fails unexpectedly | `Task` |
| Accepted or rejected by a rule, existing or not | `Task<bool>` |
| Optional value | `Task<Maybe<T>>` |
| Failure with a reason for the user | `Task<ErrorMessage?>`, `null` means success |

If an action has several parameters, add a `sealed record` such as `SampleActionRequest` next to the interface. It is the JSON body; the interface method keeps its separate parameters.

## 3. Serialization

- Every type that crosses the network as a whole **must** be registered in `SerializerContext` with `[JsonSerializable]`: request and result types, single stream values, and `Change<TItem, TKey>[]` for collections.
- The client knows only this context, while the server also falls back to reflection. A missing registration therefore **works on the server and throws `NotSupportedException` on the client**. Tests must use the options of the client.
- `Maybe<T>` cannot be serialized. Endpoint and REST interface transfer `T?`; the proxy converts it.
- A change set travels as an array of `Change<TItem, TKey>`. `ChangeJsonConverterFactory` handles it; no converter per feature is needed.
- Send plain data, not models with behavior or service references. If the contract exposes such a model, the server sends its data and the client proxy creates the model again (`ReadySpoolModel`).
- Each stream gets a constant in `SsEventNames`, used by both sides.

```csharp
[JsonSerializable(typeof(SampleData))]
[JsonSerializable(typeof(Change<SampleData, EntityId>[]))]
```

## 4. Database

1. Add `SampleDataDb` with primitive properties: `[Key]`, the id as a string with `[MaxLength(36)]`, further strings with a suitable `[MaxLength]`.
2. Add the `DbSet` to `SpoolDataBase`.
3. Create the migration in `Src/CelloManager.Data`. The design-time factory uses an in-memory database, so this does not touch user data:

   ```powershell
   dotnet restore
   dotnet ef migrations add AddSamples
   ```

4. Add `FromDatabase` and `ToDatabase` to `Mapper` and a private conversion method for each new value object.

The host applies pending migrations by itself with its first database operation. A migration therefore reaches the production data at the next start after a deployment: check that it keeps existing rows, and never edit one that has been released. `CelloManager.Core/Migrations` belongs to the legacy database and is unrelated.

## 5. Repository

The repository holds the complete data in a DynamicData `SourceCache`. Reads and streams come from the cache; the database is read only by `Init`.

Every change **must** follow this order: enter the mutation gate, read the current state, write to the database, then update the cache.

```csharp
public IObservable<IChangeSet<SampleData, EntityId>> Samples => _samples.Connect().ObserveOn(Scheduler.Default);

public async Task Init()
    => _samples.AddOrUpdate(await manager.Query(db => db.Samples, query => query.Select(row => row.FromDatabase())).ConfigureAwait(false));

public async Task<bool> Delete(EntityId id)
{
    await _mutationGate.WaitAsync().ConfigureAwait(false);
    try
    {
        Optional<SampleData> current = _samples.Lookup(id);
        if(!current.HasValue || !await _operator.Remove(current.Value).ConfigureAwait(false))
        {
            return false;
        }

        _samples.RemoveKey(id);
        return true;
    }
    finally
    {
        _mutationGate.Release();
    }
}
```

- If the database operation fails, the exception **must** leave the method before the cache changes. Otherwise clients see data that is not stored.
- Checks that decide about a change belong **inside** the gate. A check in the manager before the call can be outdated by the time the change is made.
- Several clients edit at the same time. Apply a relative change to the stored value instead of overwriting it with the client's copy; `SpoolRepository.ChangeSpool` with a callback is the model.
- The gate is not reentrant. Code inside it must not call another changing method of the same repository.
- Database access goes only through `DataOperationManager` (`Query`, `CreateOperations`, `RunItem`). It processes one work item after the other, and each work item is saved as one unit. Changes to several tables that belong together go into **one** work item, as in `SpoolRepository.CompleteOrder`.
- A new, independent entity gets its own repository. Data that must change atomically together with spools, orders or prices belongs in `SpoolRepository`, because each repository has its own gate.
- Settings that apply to all clients need no table of their own: store them as one record with `OptionsRepository.AddOrUpdate` and observe them with `Watch`, as `OrderMailManager` does. Fall back to default values if the stored entry is unreadable. A settings record with a collection needs its own equality by content, as in `OrderLevelSettings`. An entry that is changed piece by piece needs a gate around reading and storing and must not be replaced while it is unreadable, as in `MailTemplateManager`.
- Every change of a stock names its `StockMovementKind` and is recorded by `SpoolRepository` in the same work item, so no other code may write the amount.
- Data that grows without a limit, such as the movements in `StockLedger`, is not cached but read page by page, and a small cached summary announces changes.
- Register the repository as a singleton in `DataModule` and call its `Init` in `RepositoryStartUp`.

## 6. Manager

- `sealed class`, constructor injection, registered as a singleton in the logic module: `AddSingleton<ISampleManager, SampleManager>()`. It must be thread-safe and must not depend on scoped services such as `SpoolDataBase`. A manager whose answer depends on the caller is scoped instead, as `FeedbackManager`; `EventsApiHelper`, a singleton, then uses the repository.
- It contains the business rules and delegates storage to the repository. Do not trust ids from clients: derive them again where possible.
- Streams are derived from repository streams. They **must**
  - deliver the current state at once to every new subscriber, because each browser connection subscribes separately and there is no other initial load;
  - never fail or complete: an error in one stream ends the whole event connection, including the streams of all other services;
  - contain no per-client state.
- Log completed and rejected operations with a stable `EventId`. Used ranges: 100 spool repository, 1000 database, 2000 spools, 3000 orders, 4000 request protection, 5000 import folders, 6000 order mail, 7000 automatic update, 8000 PDF documents, 9000 order levels, 10000 mail templates, 11000 stock history, 12000 time zone of the browser, 13000 feedback, 14000 care of the databases, 15000 HTTPS, 16000 jobs. A new service takes the next free block of 1000.

## 7. Endpoints

One static class per service, called from the host's `Program.cs` through `RegisterEndpoints`. An endpoint only checks the request, calls the contract and translates the result; it contains no business rules.

```csharp
public static class SampleManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/sample-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    api =>
                    {
                        api.MapGet("/find/{name}", Find);
                        api.MapPut("/save", Save);
                        api.MapDelete("/delete/{id}", Delete);
                    });
            });
    }

    private static async Task<SampleData?> Find([FromServices] ISampleManager manager, [FromRoute] SampleName name)
        => await manager.Find(name).ConfigureAwait(false) is SampleData sample ? sample : null;

    private static async Task<Results<Ok, ProblemHttpResult>> Save([FromServices] ISampleManager manager, [FromBody] SampleData sample)
    {
        // Properties missing in the JSON leave the value objects uninitialized, which would throw on first access.
        if(sample.Name is null || !sample.Amount.IsInitialized() || sample.Amount.Value < 0)
        {
            return TypedResults.Problem("Name and a valid amount are required.", statusCode: StatusCodes.Status400BadRequest);
        }

        await manager.Save(sample).ConfigureAwait(false);
        return TypedResults.Ok();
    }

    private static async Task<Results<Ok, NotFound>> Delete([FromServices] ISampleManager manager, [FromRoute] EntityId id)
        => await manager.Delete(id).ConfigureAwait(false) ? TypedResults.Ok() : TypedResults.NotFound();
}
```

- Base path `/api/<feature>-manager` and all sub-routes in kebab case.
- `GET` only reads, because the cross-site protection does not check it; `POST` creates, triggers an action or checks a request body; `PUT` replaces a whole record and must be idempotent; `PATCH` changes a record in any other way, for example by a difference; `DELETE` deletes and takes the id from the route, without a body.
- Check every property of a body before using it, including nested ones: reference types for `null`, value object structs with `IsInitialized()`. Predefined instances such as `NotSet` (-1) pass deserialization, so exclude them where they are not allowed.
- Files are accepted only as paths resolved through `ImportFileResolver`.
- An address that a browser opens itself, such as those in `DocumentView`, answers errors with a German page from `NoticePage` instead of JSON, sends `no-store` and catches exceptions itself; here missing data is 404 and a failure 500.

| Situation | Response | Client proxy |
|---|---|---|
| Success | 200, with the value if there is one | Returns the value |
| Optional value is missing | 200 with `null` | Returns `Unit.Default` as `Maybe<T>` |
| Valid request, but a rule means there is nothing to do or it is rejected | 200 with `false` | Returns `false` |
| Addressed entity does not exist (any more) | 404 | Returns `false` |
| Request conflicts with the stored state, for example because it has changed since the input was started | 409 with the result | Returns the result |
| Incomplete or malformed request | 400 with problem details | `ApiException`: a programming error |
| Processing failed with a reason for the user | 422 with `ErrorMessage` | Returns the `ErrorMessage` |
| Unexpected exception | 500 through the exception handler | `ApiException` |

## 8. Event stream, server side

Inject the contract into `EventsApiHelper` and add the stream in `GetServerEvents`: `SerializeChangeSet` for collections, `SerializeC` for single values.

```csharp
SerializeChangeSet(sampleManager.Samples, SsEventNames.Samples),
```

All services **must** share the connection `/api/Events`. Browsers allow only a few HTTP/1.1 connections per host, so a feature never opens its own.

## 9. Client transport

REST interface; its routes must match the endpoints exactly:

```csharp
[RestApi]
public interface ISampleManagerApi
{
    [Get("/find/{name}")]
    Task<SampleData?> Find(SampleName name);

    [Put("/save")]
    Task Save([Body] SampleData sample);

    [Delete("/delete/{id}")]
    Task Delete(EntityId id);
}
```

For a stream, extend three files:

| File | Addition |
|---|---|
| `IEventApiConnection` | `[SseEvent(SsEventNames.Samples)] IObservable<string> Samples { get; }` (raw JSON) |
| `IEventApi` | The typed stream, as in the contract |
| `EventApi` | A new entry in `streams` in the constructor: `ReadChanges` and an `IntermediateCache` for collections, `ReadValue` and a `ReplaySubject` for single values. A new cache must also be cleared in `ClearCollections` |

`EventApi` is a singleton that keeps the latest state. View models created later receive it immediately without another request. `EventApi` restores a lost connection for all streams together, with growing delays up to 30 seconds. 30 seconds without an event also count as lost. The first event of the new connection clears the collections, because the server sends nothing for empty ones.

## 10. Client proxy

Named `SampleManagerApi`, like the endpoint class in the host; the namespaces differ. It takes streams from `IEventApi`, forwards commands to the REST interface and turns *expected* status codes back into return values. It contains no business logic.

```csharp
public sealed class SampleManagerApi(IEventApi events, ISampleManagerApi api) : ISampleManager
{
    public IObservable<IChangeSet<SampleData, EntityId>> Samples => events.Samples;

    public Task Save(SampleData sample) => api.Save(sample);

    public async Task<bool> Delete(EntityId id)
    {
        try
        {
            await api.Delete(id).ConfigureAwait(false);
            return true;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    // Find: convert null to Unit.Default, see SpoolPriceManagerApi.
}
```

Catch only the status codes the contract gives a meaning; all other exceptions pass through to the view model. Register both in `ClientCoreConfig`. The path has **no** leading slash, otherwise it ignores `PathBase`:

```csharp
collection.AddTransient(GetRestService<ISampleManagerApi>(baseUri, "api/sample-manager"));
collection.AddScoped<ISampleManager, SampleManagerApi>();
```

## 11. Use in the view model

- Inject the contract, never the proxy, the REST interface or `IEventApi`.
- Pass every stream through `ObserveOnUserInterface()` first: on the first visit the view model runs on the server, where the shared manager sends from any thread.
- Bind streams with `ToProperty` and dispose them through `CompositeDisposable`. Provide an initial value, because the first event arrives after the first rendering.
- Commands **must** catch exceptions and pass them to `ErrorDispatcher.Send`; `MainLayout` shows them as a snackbar. An exception that escapes a command ends in Blazor's unhandled error UI.
- Show expected outcomes (`false`, `ErrorMessage`) next to the action as a message of the view model.
- Client-side validation only helps the user. The server checks everything again.

`OrderMailSettingsViewModel` (a form that follows a stream without losing unsaved input), `OrdersViewModel` (stream and command) and `PriceEditorViewModel` (query and command) are good examples.

## Errors

| Origin | Path to the user |
|---|---|
| Expected outcome | Return value -> status code -> return value in the proxy -> message in the view model |
| Exception in manager or repository | Server log, 500 -> `ApiException` -> `ErrorDispatcher` of the client -> snackbar |
| Event stream | `EventApi` -> `ErrorDispatcher` of the client -> snackbar |

Every user interface has its own `ErrorDispatcher`, also while it runs on the server (see "Website architecture" in `AGENTS.md`). The back end has another one with the key `BackEndExtensions.ServiceKey`. Nothing subscribes to that one: `Send` there does **not** reach a browser. Errors that users should see must be part of the response.

Everything the server logs as warning or error also appears in the options of every browser, without the stack trace (`LogCollectorProvider`, see [message-log.md](features/message-log.md)). This helps to find a cause later and does not replace the response. Never log secrets or personal data.

Code that runs in the browser must not start threads. `ObserveOn(Scheduler.Default)` does that and throws there, although all tests pass; `ErrorDispatcher` shows the alternative.

## Tests

| Project | What to test |
|---|---|
| `ColloManager.Services.Tests` | Round trip of every new network type: written with the server options, read with the client options (`EventPayloadSerializationTests`) |
| `CelloManager.Core.Tests` | Rules, persistence, concurrent changes and a failing database, with a disposable database |
| `CelloManager.UI.Hosting.Tests` | Client proxy against the real endpoints, all status codes, incomplete JSON. Only with `IsolatedHostFactory` |
| `CelloManager.UI.Tests` | View models and components with a `FakeSampleManager` |

`IsolatedHostFactory` replaces `ISpoolManager` and does not run `RepositoryStartUp`, so caches start empty. When extending an existing contract, also update its fakes and the `DispatchProxy` classes in the tests. New test files begin with `// ReSharper disable All`.

## Checklist for a new service

- [ ] Value objects and records with validation
- [ ] Interface, request types, documented return values
- [ ] `SerializerContext` and `SsEventNames`
- [ ] Entity, `DbSet`, migration, `Mapper`
- [ ] Repository: gate, database before cache; registered in `DataModule`, `Init` in `RepositoryStartUp`
- [ ] Manager with its own `EventId` block, registered in the logic module
- [ ] Endpoints with complete request checks, called in the host's `Program.cs`
- [ ] Stream in `EventsApiHelper`
- [ ] REST interface, `IEventApiConnection`, `IEventApi`, `EventApi`
- [ ] Client proxy, both registrations in `ClientCoreConfig`
- [ ] View model registered in `CelloManagerUI.Register`
- [ ] Tests in all four projects

For a new method in an existing service, the contract, manager, endpoint, REST interface, proxy, `SerializerContext` and fakes change together.
