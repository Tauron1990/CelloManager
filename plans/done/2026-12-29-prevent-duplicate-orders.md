# Plan: Doppelte Bestellungen verhindern (Befund 7)

## Context

`OrderManager.PlaceOrder` berechnet den Bedarf und speichert danach die Bestellung, ohne dass beides zusammen geschützt ist. 8 parallele Aufrufe ergaben 8 identische Bestellungen. Es gibt zwei Ursachen:

1. **Prüfung außerhalb der Sperre:** `SpoolRepository.AddOrder` sperrt mit `_mutationGate` nur das Speichern. Parallele Aufrufe prüfen alle denselben alten Stand.
2. **Verzögerte Cache-Kopien:** `OrderManager` liest `_orders` und `_spools` aus Kopien, die über `ObserveOn(Scheduler.Default)` asynchron nachziehen. Auch ein direkt folgender Aufruf kann die eben gespeicherte Bestellung noch übersehen.

**Goal:** Ein Bedarf wird nur einmal bestellt, auch bei Doppelklick oder mehreren Clients gleichzeitig.

**Lösung:** Lesen, Prüfen und Speichern laufen gemeinsam unter dem vorhandenen `_mutationGate` und direkt auf den Quell-Caches des Repositorys.

**Nicht tun:** Keine zusätzliche Sperre in `OrderManager` anlegen. Sie behebt Ursache 2 nicht.

## Acceptance criteria

- **A1:** 8 parallele `PlaceOrder`-Aufrufe ergeben genau einmal `true`, siebenmal `false` und eine Bestellung in der Datenbank.
- **A2:** Ein zweiter Aufruf direkt nach dem ersten liefert `false`.
- **A3:** Steigt der Bedarf nach einer Bestellung, enthält die nächste nur die Differenz.
- **A4:** Schlägt das Speichern fehl, kommt der Fehler beim Aufrufer an, der Cache bleibt unverändert und ein neuer Versuch gelingt.

## Scope

Für die Planablage (Schritt 0) kommen `.gitignore`, `Plan.md` und die nicht versionierte Plandatei unter `plans/` hinzu. Für die Fehlerbehebung genau diese drei Dateien ändern, keine neuen anlegen:

- `NewUI/CelloManager.Core/Data/SpoolRepository.cs`
- `NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs`
- `NewUI/CelloManager.Core.Tests/OrderCompletionTests.cs`

Unverändert bleiben `IOrderManager`, der Endpunkt `/api/order-manager/place-order`, Client-Proxy, SSE, Datenbankschema, `CanSpoolOrderd`, `ValidateCanOrder`, `CanOrder`, `GetAll`, `CompledOrder` und `AddOrder` (die bestehenden Tests nutzen es).

Nicht enthalten: Button-Sperre im UI (in `CelloManager.UI` ruft derzeit nichts `PlaceOrder` auf) und die Bereinigung vorhandener doppelter Bestellungen.

**Am Code bestätigt:** `DataOperationManager.RunItem` reicht Datenbankfehler als Exception an den Aufrufer weiter. Die Tabelle heißt `Orders`. `Mapper.FromDatabase` ist öffentlich.
**Annahme:** Nur ein Host-Prozess nutzt die Datenbank. `SpoolRepository` ist dort Singleton, daher reicht die Sperre im Prozess.

## Schritte

Der Code unten ist noch nicht kompiliert. Bei Compilerfehlern nur Syntax oder Typen anpassen, nicht den Ablauf.

### 0. Planablage einrichten (eigener Commit, vor der Fehlerbehebung)

Struktur im Repository-Stamm:

```text
plans/
  open/   geplante und laufende Arbeiten
  done/   umgesetzte Pläne
```

1. **`.gitignore`:** Am Ende ergänzen. Die letzte Zeile `*.pyc` endet ohne Zeilenumbruch, deshalb zuerst einen Umbruch einfügen; CRLF beibehalten.

   ```gitignore

   # Local implementation plans
   /plans/
   ```

2. **`Plan.md`** (existiert bereits): Zwischen „Before writing the plan“ und „Plan format“ diesen Abschnitt einfügen, sonst nichts ändern:

   ```markdown
   ## Where plans are stored

   Save every implementation plan as a Markdown file in the repository-root folder `plans`:

   - `plans/open/` holds plans that are waiting for implementation or in progress.
   - `plans/done/` holds plans whose changes are implemented, verified and committed.

   Name the file `YYYY-MM-DD-<short-kebab-case-topic>.md`, using the creation date and an English topic, for example `plans/open/2026-12-29-prevent-duplicate-orders.md`. Use one file per task and update it when the plan changes instead of adding a copy. Move it to `plans/done/` with its name unchanged once the work is complete. Create missing folders as needed.

   The `plans` folder is excluded through `.gitignore`: plans are local working documents. Never commit them or force-add them, and do not reference them from committed files or commit messages. If a tool requires its own plan location, copy the final plan to `plans/open/`.

   The tracked files in `.junie/plans` predate this rule; leave them in place and do not add new plans there.
   ```

3. **Plan ablegen:** Diesen vollständigen Plan nach `plans/open/2026-12-29-prevent-duplicate-orders.md` kopieren.
4. **Prüfung:** `git check-ignore -v plans/open/2026-12-29-prevent-duplicate-orders.md` nennt die neue Regel, und `git status --short` zeigt `plans/` nicht an.
5. **Commit**, nur mit diesen beiden Dateien:

   ```powershell
   git commit -m "Document where implementation plans are stored" -m "Keep plans in the local plans folder and exclude it from commits." -m "Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>" -- .gitignore Plan.md
   ```

### 1. Tests ergänzen

**Ort:** `OrderCompletionTests.cs`. `using CelloManager.Core.Data.Converter;` ergänzen. Die Tests hinter `FailedSecondInventoryWriteRollsBackAndCanBeRetried` einfügen, die Helfer hinter `WaitUntil`.

```csharp
[Fact]
public async Task ConcurrentPlaceOrderCreatesOnlyOneOrder()
{
    await using TestDatabase database = await TestDatabase.Create();
    using SpoolRepository repository = CreateRepository(database);
    using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
    await InitWithSpool(repository, orderManager, CreateSpool("9-parallel", amount: 0, needAmount: 10));

    TaskCompletionSource start = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Task<bool>[] calls = [.. Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
    {
        await start.Task;
        return await orderManager.PlaceOrder();
    }))];
    start.TrySetResult();
    bool[] results = await Task.WhenAll(calls).WaitAsync(Timeout, TestContext.Current.CancellationToken);

    Assert.Single(results, result => result);
    Assert.Equal(new[] { 10 }, await ReadOrderedAmounts(database));
}

[Fact]
public async Task RepeatedPlaceOrderDoesNotDuplicateOrder()
{
    await using TestDatabase database = await TestDatabase.Create();
    using SpoolRepository repository = CreateRepository(database);
    using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
    await InitWithSpool(repository, orderManager, CreateSpool("10-repeated", amount: 0, needAmount: 10));

    bool first = await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken);
    bool second = await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken);

    Assert.True(first);
    Assert.False(second);
    Assert.Equal(new[] { 10 }, await ReadOrderedAmounts(database));
}

[Fact]
public async Task PlaceOrderOrdersOnlyAdditionalNeed()
{
    await using TestDatabase database = await TestDatabase.Create();
    using SpoolRepository repository = CreateRepository(database);
    using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
    SpoolData spool = CreateSpool("11-additional", amount: 0, needAmount: 10);
    await InitWithSpool(repository, orderManager, spool);

    Assert.True(await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken));
    await repository.UpdateSpool(spool with { NeedAmount = (SpoolAmount)25 })
                    .WaitAsync(Timeout, TestContext.Current.CancellationToken);
    Assert.True(await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken));

    Assert.Equal(new[] { 10, 15 }, await ReadOrderedAmounts(database));
}

[Fact]
public async Task FailedPlaceOrderCanBeRetried()
{
    await using TestDatabase database = await TestDatabase.Create();
    using SpoolRepository repository = CreateRepository(database);
    using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
    await InitWithSpool(repository, orderManager, CreateSpool("12-retry", amount: 0, needAmount: 10));
    await ExecuteSql(database, "CREATE TRIGGER FailOrderInsert BEFORE INSERT ON Orders BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");

    await Assert.ThrowsAsync<DbUpdateException>(
        () => orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken));
    Assert.Empty(await ReadOrderedAmounts(database));

    await ExecuteSql(database, "DROP TRIGGER FailOrderInsert;");
    Assert.True(await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken));
    Assert.Equal(new[] { 10 }, await ReadOrderedAmounts(database));
}
```

Helfer:

```csharp
private static SpoolRepository CreateRepository(TestDatabase database)
    => new(new ErrorDispatcher(NullLoggerFactory.Instance), database.Manager, NullLogger<SpoolRepository>.Instance);

private static async Task InitWithSpool(SpoolRepository repository, OrderManager orderManager, SpoolData spool)
{
    await repository.Init().WaitAsync(Timeout, TestContext.Current.CancellationToken);
    using IObservableCache<SpoolData, EntityId> observedSpools = repository.Spools.AsObservableCache();
    await repository.UpdateSpool(spool).WaitAsync(Timeout, TestContext.Current.CancellationToken);
    await WaitUntil(() => observedSpools.Lookup(spool.Id).HasValue);

    // The manager has its own asynchronous copy of the spools.
    DateTime deadline = DateTime.UtcNow + Timeout;
    while ((await orderManager.GetAll()).Spools.IsEmpty)
    {
        Assert.True(DateTime.UtcNow < deadline, "The order manager did not observe the spool");
        await Task.Delay(TimeSpan.FromMilliseconds(10), TestContext.Current.CancellationToken);
    }
}

private static async Task<int[]> ReadOrderedAmounts(TestDatabase database)
{
    await using SpoolDataBase context = database.CreateContext();
    List<PendingOrderDb> orders = await context.Orders.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
    return [.. orders.Select(order => order.FromDatabase().Spools.SelectMany(list => list.Spools).Sum(spool => (int)spool.Amount)).Order()];
}

private static async Task ExecuteSql(TestDatabase database, string sql)
{
    await using SpoolDataBase context = database.CreateContext();
    await context.Database.ExecuteSqlRawAsync(sql, TestContext.Current.CancellationToken);
}
```

Die Prüfung über `observedSpools` in `InitWithSpool` darf entfallen, die Schleife über `GetAll()` nicht: Ohne sie kann der alte Code zufällig `false` liefern.

**Prüfung:** Tests vor Schritt 2 ausführen. `ConcurrentPlaceOrderCreatesOnlyOneOrder` muss fehlschlagen. A2 und A3 hängen im alten Code vom Timing ab und dürfen grün oder rot sein; A4 sichert bestehendes Verhalten.

### 2. Atomare Methode im Repository

**Ort:** `SpoolRepository.cs`, direkt hinter `AddOrder`.

```csharp
/// <summary>Creates and stores an order based on the current spools and orders as one atomic operation.</summary>
/// <remarks>The callback runs inside the mutation gate and must not call mutating repository methods, which would deadlock.</remarks>
public async Task<PendingOrder?> TryAddOrder(Func<IEnumerable<SpoolData>, IEnumerable<PendingOrder>, PendingOrder?> createOrder)
{
    await _mutationGate.WaitAsync().ConfigureAwait(false);
    try
    {
        PendingOrder? order = createOrder(_spools.Items, _orders.Items);
        if (order is null)
        {
            return null;
        }

        await _orderOperator.AddOrUpdate(_orders.Lookup, order).ConfigureAwait(false);
        _orders.AddOrUpdate(order);
        return order;
    }
    finally
    {
        _mutationGate.Release();
    }
}
```

Nicht `AddOrder` aus dieser Methode aufrufen: `SemaphoreSlim` ist nicht reentrant, das blockiert dauerhaft.

**Prüfung:** Core-Projekt baut.

### 3. `PlaceOrder` umstellen

**Ort:** `OrderManager.cs`.

1. Feld `_orders` (Zeile 22) und seine Zuweisung im Konstruktor (Zeile 31) entfernen. `_spools` bleibt für `GetAll`, `Orders = repository.Orders` bleibt ebenfalls.
2. `PlaceOrder` vollständig ersetzen:

```csharp
public async Task<bool> PlaceOrder()
{
    PendingOrder? order = await _repository.TryAddOrder(CreateOrder).ConfigureAwait(false);
    if (order is null)
    {
        _logger.LogDebug(new EventId(3001, "OrderNotPlaced"), "No order was placed because no inventory items require ordering");
        return false;
    }

    _logger.LogInformation(new EventId(3000, "OrderPlaced"), "Order added to the order cache for {SpoolCount} spools", order.Spools.Sum(list => list.Spools.Count));
    return true;
}

private static PendingOrder? CreateOrder(IEnumerable<SpoolData> spools, IEnumerable<PendingOrder> orders)
{
    ImmutableList<SpoolData> toOrder =
    [
        .. spools
          .OrderBy(sd => sd.Id)
          .Select(
               sd => sd with
                     {
                         Amount = sd.Amount + orders
                                             .SelectMany(o => o.Spools)
                                             .SelectMany(l => l.Spools)
                                             .Where(os => os.SpoolId == sd.Id)
                                             .Sum(os => os.Amount),
                     })
          .Where(CanSpoolOrderd),
    ];

    return toOrder.Count == 0 ? null : PendingOrder.New(toOrder, sd => sd.NeedAmount - sd.Amount);
}
```

**Prüfung:** Alle vier neuen und alle bisherigen Tests sind grün.

### 4. Abschluss

Diff prüfen und nur die drei Dateien committen. Im Index liegen fremde Änderungen, deshalb die Pfade ausdrücklich angeben:

```powershell
git commit -m "Prevent duplicate orders from concurrent requests" -m "Check the demand and store the order inside the repository mutation gate." -m "Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>" -- NewUI/CelloManager.Core/Data/SpoolRepository.cs NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs NewUI/CelloManager.Core.Tests/OrderCompletionTests.cs
```

Setzt ein anderes Modell den Plan um, dessen Namen im Trailer beider Commits eintragen. Kein Push.

Danach die Plandatei von `plans/open/` nach `plans/done/` verschieben.

## Verification

```powershell
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
```

Die Core-Tests nach der Korrektur fünfmal ausführen; alle Läufe müssen grün sein. Alle Tests nutzen Wegwerf-Datenbanken. Den Host nicht mit `dotnet run` starten und `CelloManager.slnx` nicht als Ganzes bauen (bekannter Fehler in `Test\ConsoleApp1`). Schlägt etwas aus anderem Grund fehl, nicht nebenbei reparieren, sondern melden.

| Kriterium | Nachweis |
|---|---|
| A1 | `ConcurrentPlaceOrderCreatesOnlyOneOrder` |
| A2 | `RepeatedPlaceOrderDoesNotDuplicateOrder` |
| A3 | `PlaceOrderOrdersOnlyAdditionalNeed` |
| A4 | `FailedPlaceOrderCanBeRetried` |
| Planablage ignoriert und dokumentiert | `git check-ignore` und `git status` aus Schritt 0, Diff von `Plan.md` |
| Unveränderte API | Hosting-Tests, insbesondere `CrossSiteProtectionTests` |
