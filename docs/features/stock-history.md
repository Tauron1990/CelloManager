# Bestandsverlauf und Korrekturen

**Status:** implemented

## Ziel

Jede Änderung des Bestands wird mit Zeitpunkt und Art aufgezeichnet. So lässt sich nachlesen, was mit einer Folie geschehen ist, und die spätere Bedarfsprognose erhält verlässliche Verbrauchsdaten. Damit Verbrauch und Berichtigung getrennt bleiben, gibt es eine eigene Ansicht, in der gezählte Mengen als Korrektur gebucht werden.

## Verhalten

Die Aufzeichnung läuft immer und braucht keine Bedienung. „−“ und „+“ in der [Folienansicht](foil-viewer.md) funktionieren wie bisher.

### Rückgabe

Wurde eine entnommene Rolle doch nicht gebraucht, bucht „Rückgabe“ auf der Folienkarte sie wieder ein. Anders als „+“, das neue Ware bedeutet, verringert das den Verbrauch, auch Tage nach der Entnahme.

```text
┌ Matt 50 ─────────────┐
│ Anzahl 4  Benötigt 6 │
│   [ − ]      [ + ]   │
│     [ Rückgabe ]     │
└──────────────────────┘
```

### Bestand korrigieren

„Bestand korrigieren“ auf der Seite „Folien“ öffnet die Seite `correction`. Dort wird je Folie die gezählte Menge eingetragen; wer nur eine Folie berichtigt, füllt nur dieses eine Feld aus. „Korrekturen buchen“ übernimmt alle Abweichungen auf einmal. „Zurück zu den Folien“ führt zurück.

```text
┌ Bestand korrigieren ─────────────────────────────────┐
│ [← Zurück zu den Folien]                             │
│                  Glanz | [Matt]                      │
│ Folie         Bestand    Gezählt                     │
│ Matt 100         2       [ 3 ]     +1                │
│ Matt 70          4       [ 4 ]     stimmt            │
│ Matt 50          8       [   ]                       │
│                                                      │
│ 2 gezählt, 1 Abweichung      [Korrekturen buchen]    │
└──────────────────────────────────────────────────────┘
```

### Verlauf

Der vierte Tab des [Folien-Editors](foil-editor.md) (`editor`) heißt „Verlauf“ und zeigt die Bewegungen, die neueste zuerst.

```text
┌ Folien | Preise | Import / Export | [Verlauf] ───────┐
│ Folie [ Alle ▾]        Anzeigen [ Alle Bewegungen ▾] │
│                                                      │
│ Zeit            Folie         Art       Menge Bestand│
│ 01.01.27 14:03  Matt 50       Rücknahme    +1      5 │
│ 01.01.27 14:02  Matt 50       Entnahme     −1      4 │
│ 01.01.27 09:30  Matt 50       Lieferung    +3      5 │
│ 31.12.26 16:11  Glanz 100     Korrektur    −2      1 │
│                 [Ältere anzeigen]                    │
└──────────────────────────────────────────────────────┘
```

Gibt es keine passende Bewegung, steht dort „Keine Bewegungen vorhanden“.

### Zeit für Rücknahmen

Der Tab „Cello Manager“ der Optionen enthält einen Rahmen „Rücknahme von Buchungen“. Dort steht, wie lange ein Gegenklick als Rücknahme gilt.

```text
┌ Rücknahme von Buchungen ─────────────────────────────┐
│ Gegenklick gilt als Rücknahme innerhalb von          │
│ [ 5 ] Minuten      (0 = nie)                         │
│ [Speichern]                                          │
└──────────────────────────────────────────────────────┘
```

## Anforderungen

### Aufzeichnung

- **R1:** Jede Änderung des Bestands erzeugt genau eine Bewegung mit Zeitpunkt, Folie, Art, Menge (mit Vorzeichen) und dem Bestand danach. Die Menge ist die tatsächliche Änderung, auch wenn der Server eine Eingabe begrenzt hat.
- **R2:** Bestand und Bewegung werden nur gemeinsam gespeichert. Schlägt das Speichern fehl, ändert sich beides nicht.
- **R3:** Es gibt diese Arten:

  | Art | Entsteht durch | Gruppe |
  | --- | --- | --- |
  | Entnahme | „−“ in der Folienansicht | Verbrauch |
  | Zugang | „+“ in der Folienansicht | Zugänge |
  | Rücknahme | „−“ oder „+“, das eine Buchung zurücknimmt (R4) | Gruppe der zurückgenommenen Buchung |
  | Rückgabe | „Rückgabe“ in der Folienansicht (R24) | Verbrauch |
  | Lieferung | „Lieferung buchen“ bei einer [Bestellung](orders.md) | Zugänge |
  | Korrektur | „Korrekturen buchen“ oder geänderte Anzahl im Folien-Editor | Korrekturen |
  | Import | [Import](data-transfer.md), der eine Anzahl ändert oder eine Folie anlegt | Korrekturen |
  | Anfangsbestand | Anlegen einer Folie im Folien-Editor; Beginn der Aufzeichnung (R8) | Korrekturen |
  | Löschung | Löschen einer Folie; der restliche Bestand wird ausgebucht | Korrekturen |

- **R4:** „+“ nimmt ein „−“ derselben Folie zurück, wenn dieses nicht älter als die eingestellte Zeit (R21) und noch nicht zurückgenommen ist. Gibt es mehrere, gilt es für das jüngste. Umgekehrt nimmt „−“ ebenso ein „+“ zurück. Eine Rücknahme kann selbst nicht zurückgenommen werden. „+“ nimmt ein „−“ nur zurück, solange der Verbrauch der Folie (R5) über 0 liegt. Es ist gleich, aus welchem Browser die Buchungen kommen und ob der Server dazwischen neu gestartet wurde.
- **R5:** Der Verbrauch einer Folie ist die Summe ihrer Entnahmen abzüglich der Rücknahmen von Entnahmen und der Rückgaben. Er fällt nie unter 0. Korrekturen, Importe und Löschungen zählen nie als Verbrauch.
- **R6:** Ändert sich der Bestand nicht, entsteht keine Bewegung, zum Beispiel wenn nur die benötigte Menge geändert wird. Ausnahmen sind „Anfangsbestand“, die Anlage durch einen Import und „Löschung“: Sie werden auch mit der Menge 0 aufgezeichnet, damit erkennbar bleibt, seit wann und bis wann es eine Folie gab.
- **R7:** Wird eine Folie umbenannt oder in eine andere Kategorie verschoben, gehört ihr ganzer Verlauf danach zum neuen Namen. Wird sie gelöscht, bleibt der Verlauf erhalten; wird dieselbe Folie erneut angelegt, läuft er weiter.
- **R8:** Beim ersten Start mit dieser Funktion erhält jede vorhandene Folie einmalig einen „Anfangsbestand“ mit ihrem aktuellen Bestand. Danach ergibt die Summe aller Bewegungen einer Folie immer ihren Bestand.
- **R9:** Der Verlauf wird unbegrenzt aufbewahrt und lässt sich in der Oberfläche weder ändern noch löschen.

### Bestand korrigieren

- **R10:** Die Seite „Folien“ zeigt neben „Bestellen“ und „Bestand als PDF“ den Button „Bestand korrigieren“. Die Seite steht nicht im Menü. „Zurück zu den Folien“ steht auf ihr immer bereit.
- **R11:** Kategorien und Folien sind wie in der Folienansicht aufgeteilt und sortiert. Eingaben bleiben beim Wechsel der Kategorie erhalten.
- **R12:** Alle Felder sind zunächst leer. Leer bedeutet „nicht gezählt“ und ändert nichts. Erlaubt sind ganze Zahlen von 0 bis 32766; Fehler stehen am Feld und sperren „Korrekturen buchen“.
- **R13:** Neben jeder Eingabe steht die Abweichung zum Bestand oder „stimmt“. Unten stehen die Zahl der gezählten Folien und die der Abweichungen über alle Kategorien. Ohne Abweichung ist „Korrekturen buchen“ gesperrt. Eine Rückfrage gibt es nicht.
- **R14:** Gebucht wird die Differenz zwischen der gezählten Menge und dem Bestand, der beim Eintragen angezeigt wurde. Buchungen, die danach eintreffen, bleiben so erhalten. Beispiel: Bestand 8, gezählt 5, danach entnimmt jemand eine Rolle: Der Bestand ist nach dem Buchen 4. Hat sich der Bestand seit dem Eintragen geändert, nennt die Zeile das Ergebnis, zum Beispiel „−3, danach 4“.
- **R15:** Alle Korrekturen werden gemeinsam gebucht oder gar keine. Nach Erfolg sind die Felder leer, und eine Meldung nennt die Zahl der Korrekturen; die Seite bleibt offen.
- **R16:** Sind noch Eingaben vorhanden, fragt „Zurück zu den Folien“ vorher nach.

### Verlauf anzeigen

- **R17:** Der Tab zeigt die neuesten 50 Bewegungen. „Ältere anzeigen“ ergänzt jeweils 50 und verschwindet, wenn es keine weiteren gibt. Die Zeit erscheint mit Jahr in der Ortszeit des Browsers.
- **R18:** „Folie“ ist eine durchsuchbare Auswahl mit allen Folien, zu denen es Bewegungen gibt. Gelöschte sind mit „gelöscht“ gekennzeichnet. Folien mit gleichem Namen sind durch die Kategorie unterscheidbar.
- **R19:** „Anzeigen“ bietet „Alle Bewegungen“, „Verbrauch“, „Zugänge“ und „Korrekturen“ nach den Gruppen aus R3. Beide Filter wirken zusammen und auf den gesamten Verlauf, nicht nur auf die geladenen Zeilen.
- **R20:** Neue Bewegungen erscheinen ohne Neuladen, auch aus anderen Browsern. Filter und bereits nachgeladene Zeilen bleiben dabei erhalten.

### Zeit für Rücknahmen einstellen

- **R21:** Die Zeit ist eine ganze Zahl von 0 bis 60 Minuten; ohne gespeicherten Wert gelten 5 Minuten. Bei 0 gibt es keine Rücknahmen: „−“ ist dann immer eine Entnahme und „+“ immer ein Zugang. Fehler stehen am Feld und sperren „Speichern“. Der Server prüft erneut.
- **R22:** Der Rahmen „Rücknahme von Buchungen“ steht im Tab „Cello Manager“ der Optionen zwischen den [Bestellstufen](orders.md#bestellstufen) und der [Bestell-E-Mail](order-mail.md).
- **R23:** Erst „Speichern“ übernimmt die Zeit. Sie gilt für alle Browser und ab der nächsten Buchung; bereits aufgezeichnete Bewegungen ändern sich nicht. Speichert ein anderer Browser, während hier getippt wird, bleibt die Eingabe erhalten; der letzte Speichervorgang gilt.

### Rückgabe buchen

- **R24:** „Rückgabe“ steht auf jeder Folienkarte und bucht genau eine Rolle in den Bestand zurück, unabhängig davon, wann sie entnommen wurde. Eine Rückfrage gibt es nicht. Im Verlauf zählt sie für den Zeitpunkt der Rückgabe.
- **R25:** Der Button ist gesperrt, solange der aufgezeichnete Verbrauch der Folie 0 ist, ab einem Bestand von 1000 wie „+“ und während einer Buchung. Der Zustand folgt Änderungen aus anderen Browsern. Der Server prüft dieselben Bedingungen.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Das Speichern einer Bewegung schlägt fehl | Die ganze Buchung schlägt fehl; der Bestand bleibt, es erscheint eine Einblendung |
| Jemand nimmt neue Ware mit „+“ auf und entnimmt innerhalb der eingestellten Zeit eine Rolle mit „−“ | Das gilt als Rücknahme des Zugangs; der Verbrauch ist um eine Rolle zu niedrig. Eine kürzere Zeit oder 0 in den Optionen verhindert das |
| Zwischen „−“ und „+“ liegt mehr als die eingestellte Zeit | Entnahme und Zugang bleiben beide stehen |
| Eine Rolle wird zurückgegeben, die vor Beginn der Aufzeichnung entnommen wurde | „Rückgabe“ ist gesperrt, wenn seitdem nichts entnommen wurde; dann bleibt „+“ |
| „Rückgabe“ wird versehentlich geklickt | „−“ gleicht Bestand und Verbrauch wieder aus |
| Zwei Browser buchen gleichzeitig die letzte mögliche Rückgabe | Nur eine wird gebucht, gemeldet wird nichts; die Karte zeigt den aktuellen Stand |
| Anzahl und Name werden im Editor zusammen geändert | Der Verlauf wechselt zum neuen Namen, die geänderte Anzahl ist eine Korrektur |
| Eine Folie erhält den Namen einer früher gelöschten Folie | Beide Verläufe werden zu einem. „Bestand danach“ zeigt weiterhin die damaligen Werte |
| Eine Lieferung legt eine gelöschte Folie wieder an | Die Bewegung ist eine „Lieferung“, der frühere Verlauf läuft weiter |
| Ein Import bricht mittendrin ab | Bereits importierte Folien behalten Bestand und Bewegung |
| Bestand korrigieren: Die Differenz führte unter 0 oder über 32766 | Der Bestand wird auf diese Grenze gesetzt und die tatsächliche Änderung aufgezeichnet |
| Bestand korrigieren: Eine Folie wird während der Eingabe gelöscht oder umbenannt | Ihre Zeile verschwindet mit der Eingabe; unter neuem Namen ist das Feld leer |
| Bestand korrigieren: Die Löschung trifft erst beim Buchen ein | Meldung auf der Seite, nichts wird gebucht; die übrigen Eingaben bleiben |
| Bestand korrigieren: Der Server ist nicht erreichbar | Einblendung; die Eingaben bleiben für einen neuen Versuch erhalten |
| Bestand korrigieren: Es gibt keine Folien | Hinweis wie in der Folienansicht, „Zurück zu den Folien“ bleibt |
| Die Seite wird über das Menü verlassen | Eingaben gehen wie überall ohne Rückfrage verloren |
| Zeit für Rücknahmen: Der gespeicherte Wert ist unlesbar oder ungültig | Es gelten 5 Minuten, das Serverprotokoll enthält eine Warnung |
| Zeit für Rücknahmen: Das Speichern schlägt fehl | Einblendung; die Eingabe bleibt für einen neuen Versuch erhalten |
| Die Uhr des Servers wird zurückgestellt | Die Reihenfolge folgt den Buchungen, nicht der Uhrzeit |

## Daten

Neu gespeichert werden die Bewegungen nach R1, bei einer Rücknahme auch die zurückgenommene Buchung. Die Zeit für Rücknahmen liegt zentral in der vorhandenen Tabelle `Options`. Vorhandene Folien, Bestellungen, Preise und Einstellungen bleiben unverändert. Für die Zeit vor dem Update gibt es keine Daten. Wer gebucht hat, wird nicht gespeichert, weil es keine Anmeldung gibt.

Die Bewegungen liegen in derselben Datenbank wie der Bestand und sind damit in der Sicherung vor einem Update enthalten. Bei 100 Buchungen am Tag wächst sie um wenige Megabyte im Jahr.

## Abgrenzung

Keine Auswertung je Monat, keine Diagramme und keine Prognose. Kein Export, Import oder PDF des Verlaufs, kein Ändern oder Löschen einzelner Bewegungen und kein „Rückgängig“ im Verlauf. Kein Grund und keine Notiz zu einer Korrektur. Keine Rückgabe mehrerer Rollen auf einmal und keine Zuordnung zu einer bestimmten Entnahme. Preise, benötigte Mengen, Umbenennungen und Bestellungen ohne Lieferung werden nicht aufgezeichnet. Angefangene Zählungen werden nicht zwischengespeichert.

## Entscheidungen

- Gewählt: eine einfache Liste. Verworfen: zusätzlich eine Auswertung; ebenso nur die Aufzeichnung. Grund: Für eine Auswertung fehlen anfangs die Daten, und ohne Anzeige fielen falsche Einträge erst bei der Prognose auf.
- Gewählt: „+“ ist neue Ware. Verworfen: „+“ verringert den Verbrauch. Grund: So wird es im Alltag benutzt.
- Gewählt: Rücknahme innerhalb einer einstellbaren Zeit, zu Beginn 5 Minuten. Verworfen: eine feste Zeit; ein Knopf „Rückgängig“ im Verlauf; ebenso keine Regel. Grund: Fehlklicks berichtigen sich ohne einen zusätzlichen Schritt.
- Gewählt: „Rückgabe“ auf der Folienkarte. Verworfen: „Zurückgeben“ neben der Entnahme im Verlauf; ebenso nur „+“. Grund: Gebucht wird dort, wo auch entnommen wird, und der Verbrauch bleibt richtig.
- Gewählt: Eine Änderung im Folien-Editor ist eine Korrektur. Verworfen: sie als Verbrauch zählen oder nach dem Grund fragen. Grund: Verbraucht wird nur über „−“.
- Gewählt: eine eigene Seite zum Korrigieren, erreichbar aus der Folienansicht. Verworfen: nur der Editor. Grund: Mehrere gezählte Mengen lassen sich auf einmal buchen.
- Gewählt: Der Verlauf folgt der Folie und übersteht das Löschen. Verworfen: mitlöschen; ebenso den alten Namen behalten. Grund: Der Verbrauch zerfiele sonst in Teile, oder ein Versehen kostete die gesammelten Daten.
- Gewählt: jede Bewegung als eigener Eintrag. Verworfen: nur Tagessummen oder tägliche Bestände. Grund: Die Art der Änderung ginge verloren, und gelöschte Einzelheiten lassen sich nicht nachholen.

## Offene Fragen

Keine
