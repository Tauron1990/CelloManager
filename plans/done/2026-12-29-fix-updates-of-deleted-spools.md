> **Ergebnis:** Umgesetzt wurden Schritt 1, der Kommentar aus Schritt 3 und Schritt 4. Schritt 2 und die Mindestmengen-Änderung entfielen: Die implizite Konvertierung von `SpoolAmount` validiert nicht, -1 funktioniert beim Speichern und Laden (durch Test belegt).

# Update gelöschter Spulen: Umbenennen und Mindestmenge 0 korrigieren

- **Status:** draft – die Änderungen sind noch nicht kompiliert oder getestet (Plan-Modus)
- **Implementer:** stronger model required (Claude Opus 5.6), da Schritt 4 innerhalb des Mutation-Gates arbeitet

## Context

Ein Update auf eine gelöschte Spule ist eine Lieferung ins Lager. Dass sie dabei neu angelegt wird, ist beabsichtigt. **Die Logik in `SpoolManager.cs:109-114` bleibt deshalb unverändert.** Zwei Fehler daneben werden behoben:

1. **Umbenennen einer gelöschten Spule endet mit 500.** `SpoolRepository.Replace` löscht die alte Zeile, ohne zu prüfen, ob es sie gibt. Entscheidung des Nutzers: unter dem neuen Namen anlegen.
2. **Update mit Mindestmenge 0 endet mit 500.** `needAmount = -1` ruft `SpoolAmount.From(-1)` auf. An der gebauten Assembly bestätigt: Das wirft `ValueObjectValidationException`; `SpoolAmount.NotSet` (Wert -1) ist gültig.

**Zusammenhang mit dem Mapper:** `Mapper.StringToSpoolAmount` liest Werte über dieselbe Konvertierung. Eine gespeicherte `-1` lässt daher `SpoolRepository.Init()` und damit den nächsten Start scheitern. `CompleteOrder` speichert schon heute `NotSet` für fehlende Spulen. Der Mapper muss deshalb **vor** Punkt 2 korrigiert werden.

## Akzeptanzkriterien

| Fall | Ergebnis |
|---|---|
| Update einer gelöschten Spule, gleicher Name | `true`, Spule neu angelegt (wie bisher) |
| Umbenennen einer gelöschten Spule | `true`, nur der neue Name existiert, in Cache und Datenbank |
| Umbenennen einer gelöschten Spule auf einen vergebenen Namen | `false`, vorhandene Spule unverändert |
| Umbenennen einer vorhandenen Spule | `true`, alte Spule ersetzt (wie bisher) |
| Update mit Mindestmenge 0 | `true`, `NeedAmount` ist `NotSet` und lässt sich neu laden |

## Umfang und Regeln

- Geändert werden nur `Mapper.cs`, `SpoolManager.cs`, `SpoolRepository.cs` und eine neue Testdatei.
- API-Verträge, Client, `SpoolAmount`, Datenbankschema und Migrationen bleiben unverändert.
- Tests nur mit SQLite `:memory:`; keine echten Datenbanken öffnen, den Host nicht starten.
- `CelloManager.slnx` nicht bauen (bekannter Fehler in `ConsoleApp1`).
- Die zwei vorhandenen `AD`-Einträge in `git status` nicht anfassen oder mitcommitten.
- Bezeichner, Kommentare und Commit auf Englisch.
- Schlägt eine Prüfung nach zwei Korrekturen weiter fehl: anhalten und berichten. Keine Tests abschwächen.

## Schritte

### [ ] 0. Vorbereitung
- Plan nach `plans/open/2026-12-29-fix-updates-of-deleted-spools.md` kopieren (nicht committen).
- Branch `UI_Rewrite` und `git status --short` prüfen, dann die Core-Tests als Ausgangsstand ausführen. Erwartet: alle grün.

### [ ] 1. Tests anlegen
- **Datei:** `NewUI/CelloManager.Core.Tests/SpoolUpdateTests.cs` (neu)
- **Muster:** `ImportFileTests.WithManager`; der Helfer übergibt zusätzlich das Repository und kann auf derselben Datenbank ein zweites `SpoolRepository` initialisieren.
- **Tests:** je einer pro Akzeptanzkriterium. Jeder prüft Rückgabewert und Cache sowie den Bestand nach dem Neuladen über das zweite Repository.
- **Erwartet:** Genau zwei Tests schlagen fehl: Umbenennen einer gelöschten Spule und Mindestmenge 0.

### [ ] 2. `NotSet` aus der Datenbank lesen
- **Datei:** `NewUI/CelloManager.Core/Data/Converter/Mapper.cs`, `StringToSpoolAmount`
- **Änderung:** Den Wert von `SpoolAmount.NotSet` auf `SpoolAmount.NotSet` abbilden; alle anderen Werte weiter validieren.
  ```csharp
  private static SpoolAmount StringToSpoolAmount(int value) => value == SpoolAmount.NotSet.Value ? SpoolAmount.NotSet : value;
  ```

### [ ] 3. Mindestmenge korrigieren
- **Datei:** `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs`, `UpdateSpool`
- **Änderung:** `needAmount = -1;` durch `needAmount = SpoolAmount.NotSet;` ersetzen.
- Im Zweig `id == old.Id` einen kurzen Kommentar ergänzen: Fehlende Spulen werden absichtlich angelegt, weil das Update eine Lieferung ist. Keine Logikänderung.
- **Erwartet:** Der Test zur Mindestmenge ist grün.

### [ ] 4. Umbenennen einer fehlenden Spule
- **Datei:** `NewUI/CelloManager.Core/Data/SpoolRepository.cs`, `Replace`
- **Änderung:** Innerhalb von `_mutationGate` prüfen, ob `old.Id` in `_spools` existiert. Falls ja, wie bisher `_spoolOperator.Replace`. Falls nein, `_spoolOperator.AddOrUpdate(_spools.Lookup, newData)`. Der folgende `_spools.Edit`-Block bleibt unverändert.
- **Nicht:** in `SpoolManager` prüfen (dort könnte ein paralleles Löschen dazwischenkommen) oder `UpdateSpool` des Repositorys aufrufen (Deadlock am Gate).
- **Erwartet:** Alle Core-Tests sind grün.

## Verifikation

```powershell
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
```

Beide Läufe müssen ohne Fehler enden. Danach den Diff prüfen und nur die vier Dateien committen:

```powershell
git add -- NewUI/CelloManager.Core.Tests/SpoolUpdateTests.cs
git commit -m "Fix updates of deleted spools and unset need amounts" -m "Create the spool when renaming one that no longer exists, store SpoolAmount.NotSet instead of an invalid value and accept it when loading spools." -m "Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>" -- NewUI/CelloManager.Core/Data/Converter/Mapper.cs NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs NewUI/CelloManager.Core/Data/SpoolRepository.cs NewUI/CelloManager.Core.Tests/SpoolUpdateTests.cs
```

Nicht pushen. Den Plan anschließend nach `plans/done/` verschieben.
