# Verlorene Bestandsänderungen verhindern

- **Status:** done
- **Implementer:** kleines lokales Modell (z. B. Qwen3.5-9B) oder stärker. Der kritische Code wurde in einem temporären Worktree kompiliert und getestet (Core 37/37, Hosting 33/33 grün).

## Ziel

Gleichzeitige oder auf veralteten Daten beruhende Bestandsänderungen gehen nicht mehr verloren. `UpdateSpool` bucht nur die Differenz, die der Client geändert hat, auf den aktuellen Bestand.

## Ursache

1. `SpoolManager.UpdateSpool` schreibt die absolute Menge des Clients, ohne den aktuellen Bestand zu lesen.
2. `RunIncrement`, `RunDecrement` und `CreateSpool` lesen unter `_lock`, `SpoolRepository.CompleteOrder` bucht aber nur unter `_mutationGate`. Eine Bestellung, die zwischen Lesen und Schreiben abgeschlossen wird, geht verloren. `_lock` in `UpdateSpool` zu ergänzen, würde deshalb nicht genügen.

**Lösung:** Lesen, Berechnen und Schreiben laufen gemeinsam unter `_mutationGate`, in der neuen Methode `SpoolRepository.ChangeSpool`. `_lock` entfällt.

## Akzeptanzkriterien

| Fall | Ergebnis | Test in `SpoolUpdateTests` |
|---|---|---|
| Client sieht 2, Bestand ist 3, Client speichert 7 | `true`, Bestand 8 | `StaleUpdateKeepsInterimBookings` |
| Dasselbe mit Umbenennen von „50“ in „60“ | `true`, nur „60“ mit Bestand 8 | `StaleRenameKeepsInterimBookings` |
| Client sieht 2, Bestand ist 1, Client speichert 0 | `true`, Bestand 0, nicht negativ | `StaleUpdateDoesNotStoreNegativeAmount` |
| Increment wartet hinter einem Schreibvorgang, der 5 setzt | Bestand 6 | `IncrementUsesAmountOfQueuedWrite` |
| Anlegen wartet hinter einem Schreibvorgang, der dieselbe Spule anlegt | `false`, vorhandene Spule unverändert | `CreateDoesNotOverwriteQueuedSpool` |
| Update ohne Konflikt; Update oder Umbenennen gelöschter Spulen; vergebener Name | wie bisher | vorhandene Tests |

## Umfang

- **Zu ändern:** `NewUI/CelloManager.Core.Tests/SpoolUpdateTests.cs`, `NewUI/CelloManager.Core/Data/SpoolRepository.cs`, `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs`.
- **Unverändert:** `ISpoolManager`, `UpdateSpoolRequest`, API-Endpunkte, Client, Datenbankschema, Migrationen und die Importmethoden. Importe lesen die alte Spule direkt vor `UpdateSpool` und setzen damit weiterhin die importierte Menge.
- **Bewusst nicht enthalten:** Die Mindestmenge (`NeedAmount`) bleibt absolut, der letzte Schreiber gewinnt. Sie ist eine Einstellung und keine Buchung.

## Bestätigte Fakten

- Entscheidung des Nutzers: Differenz buchen, nicht ablehnen.
- Entscheidung aus einer früheren Aufgabe: Ein Update ist eine Lieferung. Eine gelöschte Spule wird dabei absichtlich neu angelegt, und zwar mit der absoluten Menge.
- Bisher ruft keine UI-Seite `UpdateSpool` auf, nur der Client-Proxy. Manuelle UI-Prüfungen entfallen daher.
- Keine Blocker.

## Regeln für diese Aufgabe

- Nur mit den Tests arbeiten, sie nutzen SQLite `:memory:`. Den Host nicht starten und keine echte Datenbank öffnen.
- `CelloManager.slnx` nicht bauen: `Test\ConsoleApp1` ist bekanntermaßen defekt.
- Bezeichner und Kommentare auf Englisch, Methoden unter 40 Zeilen, vier Leerzeichen Einrückung.
- Kleine Modelle committen nicht. Niemand pusht. `plans/` wird nie committet.

### Stoppregeln

1. Schritte der Reihe nach abarbeiten. Keinen Schritt beginnen, bevor die vorige Prüfung bestanden ist.
2. Fehlt ein Ankertext oder kommt er mehrfach vor: anhalten und berichten. Keine andere Stelle raten.
3. Schlägt eine Prüfung fehl: höchstens zwei Korrekturen, nur im Code des aktuellen Schritts. Danach anhalten und den Befehl mit vollständiger Fehlerausgabe berichten.
4. Niemals einen Test ändern, überspringen oder löschen, damit er besteht, außer der Schritt verlangt es.
5. Keine Dateien außerhalb des Umfangs ändern, keine Pakete ergänzen, keine fremden Probleme beheben. Stattdessen berichten.
6. Beim Anhalten den Arbeitsbaum so lassen, wie er ist. Nichts zurücksetzen, wiederherstellen oder löschen.

## Vorbereitung

```powershell
git branch --show-current
git status --short
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
```

Erwartet: Branch `UI_Rewrite`; genau zwei `AD`-Einträge (`CelloManager.sln - Kopie.DotSettings` und `NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`), die unangetastet bleiben; 32 Tests bestanden.

## Schritte

Der Prüfbefehl jedes Schritts ist der Core-Testlauf aus der Vorbereitung.

### [x] Schritt 1: Fehler mit Tests nachweisen

- **Datei:** `NewUI/CelloManager.Core.Tests/SpoolUpdateTests.cs` (ändern)
- **Zuerst lesen:** die ganze Datei
- **Stelle:** vor dem Anker `private static SpoolData CreateSpool(` einfügen
- **Änderung:** Den Helfer `RunBehindGate` und fünf `[Fact]`-Tests ergänzen. `Spool` ist die vorhandene Konstante („50“, Kategorie „Matt“, Menge 2, Mindestmenge 5). Jeder Test speichert sie zuerst mit `repository.UpdateSpool(Spool)`, außer dem fünften.
  - `StaleUpdateKeepsInterimBookings`: `manager.RunIncrement(Spool)`, dann `manager.UpdateSpool` mit unverändertem Namen, Menge 7, Mindestmenge 5. Rückgabe `true`; erwartet „50“ mit Menge 8, Mindestmenge 5.
  - `StaleRenameKeepsInterimBookings`: wie der erste Test, aber mit neuem Namen „60“. Erwartet nur „60“ mit Menge 8, Mindestmenge 5.
  - `StaleUpdateDoesNotStoreNegativeAmount`: `manager.RunDecrement(Spool)`, dann `manager.UpdateSpool` mit Menge 0, Mindestmenge 5. Rückgabe `true`; erwartet „50“ mit Menge 0, Mindestmenge 5.
  - `IncrementUsesAmountOfQueuedWrite`: `RunBehindGate`, erste Operation `repository.UpdateSpool` mit `Spool` und Menge 5, zweite `manager.RunIncrement(Spool)`. Erwartet „50“ mit Menge 6, Mindestmenge 5.
  - `CreateDoesNotOverwriteQueuedSpool`: `Spool` nicht vorab speichern. `RunBehindGate`, erste Operation `repository.UpdateSpool(Spool)`, zweite `manager.CreateSpool` mit Name und Kategorie von `Spool`, Menge 9, Mindestmenge 5. Das Ergebnis von `CreateSpool` ist `false`; erwartet `Spool` unverändert.
- **Vorbild:** `RenameOfExistingSpoolReplacesIt` in derselben Datei
- **Kritischer Code:**
  ```csharp
  // Starts both operations in order while the mutation gate is held, so that the second one is queued behind the first.
  private static async Task RunBehindGate(SpoolRepository repository, Func<Task> first, Func<Task> second)
  {
      using ManualResetEventSlim release = new();
      TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
      Task holder = Task.Run(() => repository.TryAddOrder((_, _) =>
      {
          entered.SetResult();
          release.Wait(TimeSpan.FromSeconds(10));
          return null;
      }));
      await entered.Task;

      Task firstTask = first();
      Task secondTask = second();
      release.Set();

      await Task.WhenAll(holder, firstTask, secondTask).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
  }
  ```
- **Nicht:** `first()` oder `second()` vor `release.Set()` mit `await` abwarten. Das blockiert, weil das Gate noch belegt ist.
- **Erwartet:** 33 bestanden, genau 4 fehlgeschlagen: `StaleUpdateKeepsInterimBookings`, `StaleRenameKeepsInterimBookings`, `IncrementUsesAmountOfQueuedWrite`, `CreateDoesNotOverwriteQueuedSpool`.
- **Bei Fehlern:** Stoppregeln.

### [x] Schritt 2: Atomare Änderung im Repository ergänzen

- **Datei:** `NewUI/CelloManager.Core/Data/SpoolRepository.cs` (ändern)
- **Zuerst lesen:** `Replace`, `UpdateSpool`, `TryAddOrder`
- **Stelle:** vor dem Anker `public async Task Replace(` einfügen
- **Änderung:** Die Methode `ChangeSpool` ergänzen. Sie liefert `false`, wenn der Callback `null` zurückgibt, sonst `true`. Weicht die neue Id von `id` ab, ist es eine Umbenennung.
- **Kritischer Code:**
  ```csharp
  /// <summary>Changes, creates or renames one spool based on its current state as one atomic operation.</summary>
  /// <remarks>
  /// The callback runs inside the mutation gate and must not call mutating repository methods, which would deadlock.
  /// It receives the stored spool, if any, and returns the new state, or null to change nothing.
  /// </remarks>
  public async Task<bool> ChangeSpool(EntityId id, Func<Optional<SpoolData>, SpoolData?> change)
  {
      await _mutationGate.WaitAsync().ConfigureAwait(false);
      try
      {
          Optional<SpoolData> current = _spools.Lookup(id);
          if (change(current) is not { } changed)
          {
              return false;
          }

          if (current.HasValue && changed.Id != id)
          {
              await _spoolOperator.Replace(current.Value, changed).ConfigureAwait(false);
          }
          else
          {
              await _spoolOperator.AddOrUpdate(_spools.Lookup, changed).ConfigureAwait(false);
          }

          _spools.Edit(update =>
                       {
                           if (changed.Id != id)
                           {
                               update.RemoveKey(id);
                           }

                           update.AddOrUpdate(changed);
                       });
          return true;
      }
      finally
      {
          _mutationGate.Release();
      }
  }
  ```
- **Nicht:** den Cache vor dem Datenbankzugriff ändern. Schlägt die Datenbank fehl, muss der Cache unverändert bleiben.
- **Erwartet:** Der Build gelingt; dieselben 4 Tests schlagen fehl wie in Schritt 1.
- **Bei Fehlern:** Stoppregeln.

### [x] Schritt 3: `UpdateSpool` bucht die Differenz

- **Datei:** `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (ändern)
- **Zuerst lesen:** `UpdateSpool`
- **Stelle:** beim Anker `public async Task<bool> UpdateSpool(` die ganze Methode ersetzen, bis vor `public Task<ExportResult> ExportToJson()`
- **Änderung:** Die Signatur bleibt gleich. Dahinter zwei private Methoden ergänzen: `ApplyDifference` (siehe unten) und `private void LogUpdate(bool updated, bool isRename)`. `LogUpdate` übernimmt die drei vorhandenen Logaufrufe der alten Methode mit unveränderten Event-Ids, Leveln und Texten: 2004, wenn `updated` falsch ist; sonst 2003 bei einer Umbenennung; sonst 2002.
- **Kritischer Code:**
  ```csharp
  public async Task<bool> UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
  {
      if (needAmount <= 0)
      {
          needAmount = -1;
      }

      bool isRename = SpoolData.CreateId(name ?? old.Name, category ?? old.Category) != old.Id;

      // An update is a delivery to the warehouse: a spool that no longer exists is created again on purpose.
      bool updated = await _repository.ChangeSpool(old.Id, current =>
      {
          SpoolAmount newAmount = current.HasValue ? ApplyDifference(current.Value.Amount, old.Amount, amount) : amount;
          if (!isRename)
          {
              return old with { Amount = newAmount, NeedAmount = needAmount };
          }

          return _repository.ValidateName(name, category) ? SpoolData.New(name, category, newAmount, needAmount) : null;
      }).ConfigureAwait(false);

      LogUpdate(updated, isRename);
      return updated;
  }

  // The client may have edited an outdated amount. Booking only its difference keeps the changes made in the meantime.
  private static SpoolAmount ApplyDifference(SpoolAmount current, SpoolAmount old, SpoolAmount requested)
      => Math.Clamp(current.Value + requested.Value - old.Value, 0, short.MaxValue - 1);
  ```
- **Nicht:** im Callback `_repository.UpdateSpool` oder `_repository.Replace` aufrufen. Beide warten auf dasselbe Gate, das Programm hängt dann.
- **Erwartet:** 35 bestanden, 2 fehlgeschlagen: `IncrementUsesAmountOfQueuedWrite`, `CreateDoesNotOverwriteQueuedSpool`.
- **Bei Fehlern:** Stoppregeln.

### [x] Schritt 4: Anlegen, Increment und Decrement umstellen, `_lock` entfernen

- **Datei:** `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (ändern)
- **Zuerst lesen:** `CreateSpool`, `RunDecrement`, `RunIncrement` und den Klassenkopf
- **Stellen und Änderungen:**
  1. Anker `public async Task<bool> CreateSpool(`: den Rumpf ersetzen. Negative Mengen weiterhin auf 0 setzen. Ist `_repository.ValidateName(name, category)` falsch oder liefert `TryAdd` für `SpoolData.New(name, category, amount, needAmount)` `false`, den vorhandenen Logaufruf 2001 ausführen und `false` zurückgeben. Sonst den vorhandenen Logaufruf 2000 ausführen und `true` zurückgeben. Direkt dahinter die private Methode `TryAdd` ergänzen.
  2. Anker `public async Task RunDecrement(` und `public async Task RunIncrement(`: beide Methoden ganz ersetzen.
  3. Das Feld `_lock` mit seinem Attribut `[Dispose]`, das Klassenattribut `[Disposable]`, das Schlüsselwort `partial` der Klasse und `using ReflectionIT.DisposeGenerator.Attributes;` entfernen.
- **Kritischer Code:**
  ```csharp
  private Task<bool> TryAdd(SpoolData data)
      => _repository.ChangeSpool(data.Id, current => current.HasValue ? null : data);

  public Task RunDecrement(SpoolData model)
      => _repository.ChangeSpool(
          model.Id,
          current => current.HasValue && current.Value.Amount > 0 ? current.Value with { Amount = current.Value.Amount - 1 } : null);

  public Task RunIncrement(SpoolData model)
      => _repository.ChangeSpool(
          model.Id,
          current => current.HasValue && current.Value.Amount >= 0 ? current.Value with { Amount = current.Value.Amount + 1 } : null);
  ```
- **Nicht:** `model.Amount` verwenden. Das ist der möglicherweise veraltete Wert des Clients.
- **Erwartet:** Alle 37 Tests bestanden.
- **Bei Fehlern:** Stoppregeln.

### [x] Schritt 5: Ungenutzte Methode entfernen

- **Datei:** `NewUI/CelloManager.Core/Data/SpoolRepository.cs` (ändern)
- **Stelle:** Anker `public async Task Replace(`, die ganze Methode löschen
- **Änderung:** `SpoolRepository.Replace` hat nach Schritt 3 keinen Aufrufer mehr.
- **Nicht:** `Replace` in `DatabaseExtensions.cs` löschen (`ChangeSpool` nutzt es) und `SpoolRepository.UpdateSpool` nicht löschen (die Tests nutzen es).
- **Erwartet:** Alle 37 Tests bestanden.
- **Bei Fehlern:** Stoppregeln.

## Abschlussprüfung

```powershell
dotnet test .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
git diff --stat
```

Erwartet: 33 Tests bestanden; der Diff enthält nur die drei Dateien aus dem Umfang und die zwei schon vorher vorhandenen Löschungen.

## Übergabe

- **Kleines Modell:** Nicht committen. Geänderte Dateien und Prüfergebnisse berichten und anhalten. Der Reviewer committet und verschiebt den Plan nach `plans/done/`.
- **Anderes Modell:** Committen (den eigenen Modellnamen im Trailer eintragen), danach den Plan nach `plans/done/` verschieben:
  ```powershell
  git commit -m "Keep concurrent stock changes when updating spools" -m "Read, calculate and store spool changes inside the repository mutation gate and book only the difference made by the client." -m "Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>" -- NewUI/CelloManager.Core.Tests/SpoolUpdateTests.cs NewUI/CelloManager.Core/Data/SpoolRepository.cs NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs
  ```

## Checkliste

- [x] Alle sechs Akzeptanzkriterien sind durch grüne Core-Tests belegt (37/37).
- [x] Hosting-Tests grün (33/33).
- [x] `_lock` kommt in `SpoolManager.cs` nicht mehr vor.
- [x] Nur die drei Dateien aus dem Umfang wurden geändert.
