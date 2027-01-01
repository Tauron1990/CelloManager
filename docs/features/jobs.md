# Aufträge

**Status:** implemented

## Ziel

Welche Druckbögen mit welcher Folie kaschiert werden, steht heute auf Papierzetteln in farbigen Klarsichthüllen. Künftig stehen die Aufträge in CelloManager: Alle sehen in derselben Liste, was als Nächstes dran ist, was eilt und was schon erledigt ist.

Ein Auftrag hat eine Nummer oder einen Namen, einen Liefertermin und eine Dringlichkeit. Er besteht aus einem oder mehreren Teilen, zum Beispiel Umschlag und Beileger. Jedes Teil hat seine eigene Folie und wird einzeln erledigt.

## Verhalten

### Liste

Der Menüpunkt „Aufträge“ steht direkt unter „Dashboard“. Die Seite hat die Tabs „Offen“ und „Abgeschlossen“ und darüber immer den Knopf „Neuer Auftrag“. Jedes Teil hat eine eigene Zeile. In breiten Fenstern ist die Liste eine Tabelle:

```text
[Neuer Auftrag]
                     Offen  |  Abgeschlossen

Dringlichkeit  Termin      Auftrag       Teil      Folie              Seiten  Bogen
■ Dringend     08.01.2027  4711          Umschlag  50 Matt            1       2.500 · 70 × 100 cm
                           Müller                                             ✓ Erledigt  [Rückgängig] [⋮]
■ Dringend     08.01.2027  4711          Beileger  30 Glanz           2       5.000 · 50 × 70 cm
                           Müller                                             [Erledigt] [⋮]
■ Eilig        31.12.2026  Kalender      Teil 1    25 Matt            1       800 · 48,7 × 33 cm
               überfällig                          gibt es nicht mehr         [Erledigt] [⋮]
□ Normal       15.01.2027  4720          Teil 1    50 Matt            1       1.200 · 70 × 100 cm
                           Kurz                                               [Erledigt] [⋮]
```

Hinter „⋮“ stehen „Bearbeiten“ und „Löschen“. Beide gelten für den ganzen Auftrag.

In schmalen Fenstern wird aus jeder Zeile eine Karte:

```text
┌ ■ Dringend ─────────────── 08.01.2027 ┐
│ 4711 · Müller                     [⋮] │
│ Beileger                              │
│ 30 Glanz · 2 Seiten                   │
│ 5.000 Bogen · 70 × 100 cm             │
│ [Erledigt]                            │
└───────────────────────────────────────┘
```

Bis die Aufträge geladen sind, steht dort eine Ladeanzeige. Ohne Aufträge steht in „Offen“ „Keine offenen Aufträge“ und in „Abgeschlossen“ „Keine abgeschlossenen Aufträge“.

### Anlegen und ändern

„Neuer Auftrag“ und „Bearbeiten“ öffnen denselben Dialog über der Liste. Ein neuer Auftrag beginnt als „Normal“ mit einem leeren Teil.

```text
┌ Neuer Auftrag ───────────────────────────────────┐
│ Nummer oder Name  [ 4711                       ] │
│ Kunde (freiwillig) [ Müller                    ] │
│ Liefertermin      [ 08.01.2027 ]                 │
│ ( ) □ Normal   ( ) ■ Eilig   (•) ■ Dringend      │
│                                                  │
│ ─ Teil 1 ─────────────────────────── [Entfernen] │
│ Bezeichnung (freiwillig) [ Umschlag            ] │
│ Folie [ 50 Matt                              ▾ ] │
│ Kaschierte Seiten  (•) 1   ( ) 2                 │
│ Breite, quer zur Folie      [  70   ] cm         │
│ Länge, entlang der Folie    [ 100   ] cm         │
│ Bogenzahl                   [ 2500  ]            │
│                                                  │
│ ─ Teil 2 ─────────────────────────── [Entfernen] │
│ …                                                │
│ [Teil hinzufügen]                                │
│                      [Abbrechen]  [Speichern]    │
└──────────────────────────────────────────────────┘
```

„Speichern“ schließt den Dialog, und der Auftrag erscheint in allen Browsern. „Abbrechen“ verwirft die Eingaben.

### Erledigen und zurücknehmen

1. „Erledigt“ in der Zeile eines Teils wirkt sofort und ohne Rückfrage.
2. Ist der Auftrag noch nicht fertig, bleibt das Teil an seinem Platz. Es steht dort abgeschwächt mit „Erledigt“ und dem Knopf „Rückgängig“.
3. Mit dem letzten Teil wechselt der ganze Auftrag in den Tab „Abgeschlossen“. Eine Einblendung sagt das, weil die Zeilen dabei aus der Liste verschwinden.
4. „Rückgängig“ macht ein Teil wieder offen. In „Abgeschlossen“ kehrt damit der ganze Auftrag nach „Offen“ zurück; seine anderen Teile bleiben erledigt.

„Abgeschlossen“ zeigt dieselben Zeilen, dazu den Tag, an dem das Teil erledigt wurde:

```text
Abgeschlossen  Auftrag       Teil      Folie     Seiten  Bogen
05.01.2027     4698          Umschlag  50 Matt   1       900 · 70 × 100 cm     [Rückgängig] [⋮]
               Huber
04.01.2027     4698          Beileger  30 Glanz  2       900 · 50 × 70 cm      [Rückgängig] [⋮]
               Huber
                              [Ältere anzeigen]
```

### Frist

In den Optionen steht im Tab „Cello Manager“ unter der Frist für Rückmeldungen ein eigener Rahmen:

```text
┌ Aufbewahrung von Aufträgen ───────────────────────┐
│ Abgeschlossene Aufträge löscht der Server nach    │
│ dieser Frist automatisch. Offene bleiben immer    │
│ erhalten.                                         │
│ Abgeschlossene Aufträge löschen nach [ 24 ] Monaten
│ [Speichern]                                       │
└───────────────────────────────────────────────────┘
```

## Anforderungen

### Auftrag

- **R1:** Pflicht sind Nummer oder Name (höchstens 50 Zeichen), Liefertermin und Dringlichkeit. Der Kunde ist freiwillig und hat höchstens 100 Zeichen. Leerzeichen am Anfang und Ende entfallen.
- **R2:** Der Liefertermin ist ein Datum ohne Uhrzeit und Zeitzone. Er darf in der Vergangenheit liegen.
- **R3:** Die Dringlichkeit ist „Normal“ (weiß), „Eilig“ (gelb) oder „Dringend“ (rot). Sie steht überall als Wort neben der Farbe, und das weiße Feld hat einen Rand, damit es auch auf hellem Grund zu sehen ist.
- **R4:** Dieselbe Nummer darf mehrfach vorkommen.

### Teile

- **R5:** Ein Auftrag hat 1 bis 20 Teile. Sie lassen sich hinzufügen und entfernen; das letzte verbleibende Teil nicht. Ihre Reihenfolge ist die der Eingabe.
- **R6:** Die Bezeichnung ist freiwillig und hat höchstens 50 Zeichen. Ohne sie steht in der Liste „Teil 1“, „Teil 2“ und so weiter nach der Stelle im Auftrag.
- **R7:** Die Folie ist Pflicht und wird aus einer durchsuchbaren Liste aller Folien gewählt, sortiert wie in der [Folienansicht](foil-viewer.md). Gespeichert und angezeigt werden Name und Kategorie.
- **R8:** Kaschiert werden eine oder zwei Seiten; vorbelegt ist eine.
- **R9:** Breite und Länge des Bogens sind Pflicht, in Zentimetern von 1 bis 200 mit höchstens einer Nachkommastelle. Die Breite liegt quer zur Folie, die Länge läuft entlang der Folie. Die Liste zeigt „Breite × Länge“.
- **R10:** Die Bogenzahl ist Pflicht und eine ganze Zahl von 1 bis 1.000.000.

### Dialog

- **R11:** „Speichern“ ist gesperrt, solange eine Eingabe fehlt oder ungültig ist. Ungültige Eingaben werden am Feld erklärt, leere Pflichtfelder nicht. Der Server prüft erneut.
- **R12:** Bearbeiten lassen sich nur offene Aufträge. Schon erledigte Teile zeigt der Dialog, sie sind dort aber gesperrt, bis ihr Abschluss zurückgenommen ist.
- **R13:** Entfernt man das letzte offene Teil, obwohl andere schon erledigt sind, ist der Auftrag nach dem Speichern abgeschlossen. Der Dialog weist vorher darauf hin.
- **R14:** Gespeichert wird nur, wenn sich der Auftrag seit dem Öffnen nicht geändert hat, auch nicht durch das Erledigen eines Teils oder das Umbenennen einer Folie. Sonst nennt der Dialog den Grund, und die Eingaben bleiben sichtbar.

### Liste „Offen“

- **R15:** Die Liste zeigt alle Teile aller offenen Aufträge. Sortiert wird zuerst nach Dringlichkeit (Dringend, Eilig, Normal), dann nach Liefertermin (der früheste zuerst), dann nach Nummer oder Name. Die Teile eines Auftrags stehen immer beieinander.
- **R16:** Liegt der Liefertermin eines Auftrags vor dem heutigen Tag, steht bei seinen offenen Teilen das Wort „überfällig“.
- **R17:** Neue, geänderte und gelöschte Aufträge erscheinen in allen Browsern ohne Neuladen.

### Erledigen

- **R18:** Ein Teil lässt sich in der Liste erledigen und zurücknehmen. Ein Auftrag ist abgeschlossen, wenn alle seine Teile erledigt sind.
- **R19:** Aufträge buchen nichts. Der Bestand ändert sich weder beim Anlegen noch beim Erledigen.

### Liste „Abgeschlossen“

- **R20:** Der zuletzt abgeschlossene Auftrag steht zuerst; seine Teile stehen beieinander. Jede Zeile nennt den Tag, an dem das Teil erledigt wurde.
- **R21:** Angezeigt werden die neuesten 50 Aufträge. „Ältere anzeigen“ ergänzt jeweils 50 und verschwindet, wenn es keine weiteren gibt.

### Löschen

- **R22:** Offene und abgeschlossene Aufträge lassen sich löschen. Die Rückfrage nennt Nummer oder Name und die Zahl der Teile. Löschen ist endgültig.

### Folien

- **R23:** Wird eine Folie umbenannt oder in eine andere Kategorie verschoben, ändern sich alle Teile mit dieser Folie mit, auch erledigte. Folie, Bestellungen und Aufträge werden nur gemeinsam geändert.
- **R24:** Eine Folie lässt sich löschen, obwohl ein Auftrag sie braucht. Die Teile behalten den Namen. Bei offenen Teilen steht dann „gibt es nicht mehr“, bis eine andere Folie gewählt ist oder es wieder eine Folie mit diesem Namen und dieser Kategorie gibt. Ein so markiertes Teil sperrt weder „Speichern“ noch „Erledigt“.

### Aufbewahrung

- **R25:** Abgeschlossene Aufträge werden nach einer Frist automatisch gelöscht. Sie steht in den Optionen im Tab „Cello Manager“, ist eine ganze Zahl von 1 bis 120 Monaten und beträgt ohne gespeicherten Wert 24 Monate. Offene Aufträge werden nie automatisch gelöscht, auch wenn einzelne Teile schon lange erledigt sind.
- **R26:** Die Frist beginnt, wenn das letzte Teil erledigt wird. Nach „Rückgängig“ beginnt sie erst mit dem nächsten Abschluss neu.
- **R27:** Die Aufträge werden im selben täglichen Lauf gelöscht wie die [Rückmeldungen](feedback.md) (dort R20), aber nach ihrer eigenen Frist. Scheitert das Löschen der einen, laufen das Löschen der anderen und die [Datenbankpflege](database-care.md) trotzdem.
- **R28:** Würden durch eine kürzere Frist vorhandene Aufträge ablaufen, nennt „Speichern“ zuerst ihre Zahl und fragt nach.
- **R29:** Die Frist lässt sich in jedem Browser ändern.

### Datenschutz

- **R30:** Nummer, Name, Kunde und Bezeichnung stehen nie im Serverprotokoll und nie in Warnungen oder Fehlermeldungen, weil diese unter [Meldungen](message-log.md) gesammelt werden und mit Rückmeldungen mitgehen.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Das Speichern scheitert, zum Beispiel ohne Verbindung | Einblendung; der Dialog bleibt mit allen Eingaben offen |
| Doppelter Klick auf „Speichern“ oder ein neuer Versuch nach verlorener Antwort | Es entsteht nur ein Auftrag |
| Der Auftrag wird gelöscht, während er bearbeitet wird | „Speichern“ meldet, dass es ihn nicht mehr gibt; er entsteht nicht neu |
| Der Auftrag wird abgeschlossen, während er bearbeitet wird | „Speichern“ meldet es, nichts wird gespeichert |
| Zwei Browser erledigen dasselbe Teil | Es ist erledigt, der erste Zeitpunkt gilt; keiner bekommt einen Fehler |
| Erledigen oder Zurücknehmen bei einem inzwischen gelöschten Auftrag | Einblendung, dass es ihn nicht mehr gibt |
| Erledigen, Zurücknehmen oder Löschen scheitert | Einblendung; der alte Zustand bleibt, ein neuer Versuch ist möglich |
| Eine gewählte Folie wird gelöscht, während der Dialog offen ist | Sie bleibt gewählt und wird markiert; Speichern ist möglich |
| Es gibt noch keine Folien | Die Auswahl ist leer und verweist auf den Editor; Speichern ist gesperrt |
| Das Umbenennen einer Folie scheitert | Folie, Bestellungen und Aufträge behalten den alten Namen |
| Sehr lange Nummern, Namen oder Bezeichnungen | Sie brechen um; die Seite wird nicht breiter als das Fenster |
| Die gespeicherte Frist ist unlesbar oder ungültig | Es werden keine Aufträge gelöscht, bis eine neue gespeichert ist; das Serverprotokoll enthält eine Warnung |
| Die Seite bleibt über Mitternacht offen | „überfällig“ kann bis zur nächsten Änderung oder zum Neuladen fehlen |
| Ältere Datenbank ohne Aufträge | Sie wird beim Start erweitert; vorhandene Daten bleiben unverändert |

## Daten

Gespeichert werden je Auftrag Nummer oder Name, Kunde, Liefertermin und Dringlichkeit, je Teil Bezeichnung, Name und Kategorie der Folie, kaschierte Seiten, Breite, Länge, Bogenzahl und der Zeitpunkt, an dem es erledigt wurde, dazu die Frist. Alles liegt in der Datenbank auf dem Server und ist für alle im Netzwerk lesbar, auch die Namen der Kunden. Wer etwas geändert hat, wird nicht gespeichert, weil es keine Anmeldung gibt.

Kaschierte Seiten, Format, Richtung und Bogenzahl werden jetzt nur angezeigt. Sie werden schon gespeichert, damit sich der Verbrauch später auch für vorhandene Aufträge berechnen lässt.

## Abgrenzung

Keine Weiterverarbeitung, keine Reihenfolge von Hand, keine Anzeige des Verbrauchs, keine Prüfung des Bestands und kein PDF; das sind spätere Schritte. Keine Suche und keine Filter, keine Notizen und keine Anhänge, keine Kundenverwaltung, kein Kopieren von Aufträgen und kein Hinweis auf doppelte Nummern. Die Aufträge gehören nicht zum [Datenexport](data-transfer.md), und das Dashboard zeigt sie nicht.

## Entscheidungen

- Gewählt: Ein erledigtes Teil bleibt in „Offen“, bis der ganze Auftrag fertig ist. Verworfen: Es wechselt sofort den Tab. Grund: Der Stand des Auftrags bleibt auf einen Blick sichtbar.
- Gewählt: Breite und Länge mit fester Richtung zur Folie. Verworfen: zwei Seiten ohne Richtung. Grund: Die Richtung ist je Teil verschieden und lässt sich später nicht mehr ermitteln, wird aber für den Verbrauch gebraucht.
- Gewählt: Format in Zentimetern. Verworfen: Millimeter.
- Gewählt: „Aufträge“ als eigener Menüpunkt unter „Dashboard“. Verworfen: in der Gruppe „Cello Manager“ oder als „Auftragsplanung“. Grund: Die Planung wird täglich gebraucht und gehört nicht zur Bestandsverwaltung.
- Gewählt: Dialog über der Liste. Verworfen: eigene Seite. Grund: Die Liste bleibt sichtbar, und das Formular arbeitet wie „Eigene Bestellung“.
- Gewählt: Speichern nur, wenn sich der Auftrag nicht geändert hat (R14). Verworfen: Der letzte Speichervorgang gilt. Grund: Sonst könnten Teile verschwinden, die ein anderer Browser gerade ergänzt hat.
- Gewählt: Auch erledigte Teile folgen einer umbenannten Folie. Verworfen: nur offene. Grund: Nach „Rückgängig“ stünde sonst ein Name da, den es nicht mehr gibt.
- Gewählt: Der Bestand bleibt in ganzen Rollen, Aufträge buchen nichts. Verworfen: den Verbrauch abziehen. Grund: Gebucht wird weiter beim Entnehmen einer Rolle.
- Gewählt: Die Frist ist in jedem Browser änderbar. Verworfen: nur am Server-PC wie bei den Rückmeldungen. Grund: Aufträge darf jeder anlegen und löschen, und die übrigen Optionen gelten ebenso für alle.

## Offene Fragen

Keine
