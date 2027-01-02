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

Dringlichkeit  Termin      Auftrag   Teil      Folie               Weiterverarbeitung  Bogen
■ Dringend     08.01.2027  4711      Umschlag  50 Matt             Arbeit A,           2.500 · 70 × 100 cm       [⋮]
                           Müller              1 Seite             Arbeit B            ✓ Erledigt  [Rückgängig]
■ Dringend     08.01.2027  4711      Beileger  30 Glanz                                5.000 · 50 × 70 cm        [⋮]
                           Müller              2 Seiten                                [Erledigt]
■ Eilig        31.12.2026  Kalender  Teil 1    25 Matt             Arbeit B            800 · 48,7 × 33 cm        [⋮]
               überfällig                      gibt es nicht mehr                      [Erledigt]
                                               1 Seite
□ Normal       15.01.2027  4720      Teil 1    50 Matt                                 1.200 · 70 × 100 cm       [⋮]
                           Kurz                1 Seite                                 [Erledigt]
```

Die [Weiterverarbeitung](#weiterverarbeitung) hat eine eigene Spalte, und die kaschierten Seiten stehen unter der Folie. Hinter „⋮“ stehen „Bearbeiten“ und „Löschen“. Beide gelten für den ganzen Auftrag.

In schmalen Fenstern wird aus jeder Zeile eine Karte:

```text
┌ ■ Dringend ─────────────── 08.01.2027 ┐
│ 4711 · Müller                     [⋮] │
│ Beileger                              │
│ 30 Glanz · 2 Seiten                   │
│ Weiterverarbeitung: Arbeit A, Arbeit B│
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
│ Weiterverarbeitung (freiwillig)                  │
│ [ Arbeit A ✕   Arbeit B ✕                    ▾ ] │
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
Abgeschlossen  Auftrag  Teil      Folie     Weiterverarbeitung  Bogen
05.01.2027     4698     Umschlag  50 Matt   Arbeit A            900 · 70 × 100 cm  [⋮]
               Huber              1 Seite                       [Rückgängig]
04.01.2027     4698     Beileger  30 Glanz                      900 · 50 × 70 cm   [⋮]
               Huber              2 Seiten                      [Rückgängig]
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

### Weiterverarbeitung

Die Weiterverarbeitung ist das, was nach dem Kaschieren mit einem Teil geschieht. Was zur Wahl steht, legt eine Liste in den Optionen fest. Sie steht im Tab „Cello Manager“ unter der Aufbewahrung von Aufträgen in einem eigenen Rahmen und ist anfangs leer. Die Namen in den Skizzen sind nur Platzhalter:

```text
┌ Weiterverarbeitung ───────────────────────────────┐
│ Diese Einträge stehen bei jedem Teil eines        │
│ Auftrags zur Wahl. Änderungen gelten nicht für    │
│ Teile, die schon gespeichert sind.                │
│ [ Arbeit A                        ]  [↑] [↓] [🗑] │
│ [ Arbeit B                        ]  [↑] [↓] [🗑] │
│ [ Arbeit C                        ]  [↑] [↓] [🗑] │
│ [Eintrag hinzufügen]                              │
│ [Speichern]                                       │
└───────────────────────────────────────────────────┘
```

Im Auftragsdialog hat jedes Teil unter der Bogenzahl eine Auswahl, in der sich mehrere Einträge ankreuzen lassen:

```text
│ Bogenzahl                   [ 2500  ]            │
│ Weiterverarbeitung (freiwillig)                  │
│ [ Arbeit A ✕   Arbeit X ✕                    ▾ ] │
│   Nicht mehr in der Liste: Arbeit X              │
```

Ist die Liste leer und nichts gewählt, steht dort stattdessen: „Die Einträge werden in den Optionen angelegt.“

### Reihenfolge von Hand (approved)

Die Liste „Offen“ bleibt immer automatisch sortiert. Ein Teil, das von Hand verschoben wird, ist danach auf seinem Platz fest. Alle anderen Teile füllen die übrigen Plätze.

```text
      Dringlichkeit  Termin      Auftrag   Teil
⠿ 📌  □ Normal       15.01.2027  4720      Teil 1    …  [⋮]   fest auf Platz 1
⠿     ■ Dringend     08.01.2027  4711      Umschlag  …  [⋮]
⠿ 📌  ■ Eilig        12.01.2027  Kalender  Teil 1    …  [⋮]   fest auf Platz 3
⠿     ■ Dringend     08.01.2027  4711      Beileger  …  [⋮]
⠿     ■ Eilig        09.01.2027  4715      Teil 1    …  [⋮]

Erledigte Teile offener Aufträge
      ■ Dringend     08.01.2027  4711      Karte     …  [⋮]
                                                     ✓ Erledigt  [Rückgängig]
```

1. In der Tabelle wird ein Teil am Griff „⠿“ an den gewünschten Platz gezogen.
2. In der Tabelle und auf den Karten stehen hinter „⋮“ über „Bearbeiten“ außerdem „Als Nächstes“, „Nach oben“ und „Nach unten“, bei festen Teilen auch „Fixierung lösen“.
3. Feste Teile tragen das Zeichen „📌“, auf der Karte in der Kopfzeile.
4. Erledigte Teile offener Aufträge stehen abgeschwächt unter den offenen.

### Verbrauch (approved)

Unter Bogenzahl und Format steht, wie viel Folie ein Teil ungefähr braucht. Die Rollen stehen nur da, wenn die Rollenlänge der Kategorie bekannt ist:

```text
Folie        Weiterverarbeitung  Bogen
50 Matt      Arbeit A            2.500 · 70 × 100 cm        [⋮]
1 Seite                          2.500 m · ca. 0,9 Rollen
                                 [Erledigt]
30 Glanz                         5.000 · 50 × 70 cm         [⋮]
2 Seiten                         7.000 m
                                 [Erledigt]
```

Auf der Karte ist es eine eigene Zeile unter der Bogenzahl. Die Rollenlänge wird wie bisher im Editor unter „Preise“ eingetragen, siehe [Preise und Gesamtwert](foil-prices.md).

Der Zuschlag für Verschnitt steht in den Optionen im Tab „Cello Manager“ unter der Weiterverarbeitung in einem eigenen Rahmen:

```text
┌ Verbrauch der Aufträge ───────────────────────────┐
│ Dieser Zuschlag wird auf den berechneten          │
│ Verbrauch aller Aufträge aufgeschlagen, zum       │
│ Beispiel für Einrichten und Ausschuss.            │
│ Zuschlag für Verschnitt [ 0 ] %                   │
│ [Speichern]                                       │
└───────────────────────────────────────────────────┘
```

### Bestandsprüfung (approved)

Über der Liste „Offen“ steht ein Rahmen, wenn die Folie für die offenen Teile nicht reicht oder knapp wird:

```text
┌ Folie für die offenen Aufträge ─────────────────────────────────┐
│ ⚠ Reicht wahrscheinlich nicht                                   │
│   50 Matt    gebraucht ca. 3,4 · Bestand 2 · bestellt 1         │
│   30 Glanz   gebraucht ca. 1,2 · Bestand 0 · bestellt 0         │
│              gibt es nicht mehr                                 │
│ Reicht erst mit der offenen Bestellung                          │
│   25 Matt    gebraucht ca. 2,1 · Bestand 1 · bestellt 8         │
│ Wird knapp                                                      │
│   70 Matt    gebraucht ca. 3,2 · Bestand 8 · bestellt 0         │
│              danach übrig ca. 4,8 · Reserve 5                   │
│ Nicht geprüft, Rollenlänge fehlt: 70 Glanz, 40 Glanz            │
└─────────────────────────────────────────────────────────────────┘
```

Wie früh „Wird knapp“ erscheint, folgt den [Bestellstufen](orders.md#bestellstufen). In den Optionen lässt sich das im Rahmen „Verbrauch der Aufträge“ verschieben, ohne die Bestellstufen zu ändern:

```text
│ Reserve für die Bestandsprüfung [ 100 ] %         │
│ 100 % warnt, sobald nach den Bestellstufen        │
│ bestellt würde. Mehr warnt früher, weniger später.│
```

### Plan als PDF (approved)

Neben „Neuer Auftrag“ steht der Knopf „Plan als PDF“. Ein Klick erstellt das PDF auf dem Server, danach speichert der Browser es als Datei. Es ist für den Ausdruck an der Maschine gedacht:

```text
Auftragsplan                                                          A4 quer
Stand: 08.01.2027 07:15

Nr.  Dringlichkeit  Termin      Auftrag   Teil      Folie    Weiterverarbeitung  Bogen                     Erledigt
 1   □ Normal       15.01.2027  4720      Teil 1    50 Matt                      1.200 · 70 × 100 cm         [ ]
                                                    1 Seite                      1.200 m · ca. 0,4 Rollen
 2   ■ Dringend     08.01.2027  4711      Umschlag  50 Matt  Arbeit A            2.500 · 70 × 100 cm         [ ]
                                                    1 Seite                      2.500 m · ca. 0,9 Rollen
 3   ■ Eilig        07.01.2027  Kalender  Teil 1    25 Matt  Arbeit B            800 · 48,7 × 33 cm          [ ]
                    überfällig                      1 Seite                      264 m · ca. 0,1 Rollen

Gesamt: 3 Teile                                                                                Seite 1 von 1
```

### Mehrere Maschinen (approved)

Die Maschinen stehen in den Optionen im Tab „Cello Manager“ unter „Verbrauch der Aufträge“ in einem eigenen Rahmen, der anfangs leer ist. Die Breite ist die Einlaufbreite quer zur Folie, die Länge läuft entlang der Folie:

```text
┌ Maschinen ──────────────────────────────────────────────────┐
│ Ab zwei Maschinen hat jede ihre eigene Liste. Ein Teil      │
│ kommt auf die schmalste Maschine, auf die der Bogen passt.  │
│ Name [ Große  ]  Breite bis [ 105 ] cm  Länge bis [  90 ] cm  [🗑]
│ Name [ Kleine ]  Breite bis [  75 ] cm  Länge bis [ 105 ] cm  [🗑]
│ [Maschine hinzufügen]                                       │
│ [Speichern]                                                 │
└─────────────────────────────────────────────────────────────┘
```

Die Liste „Offen“ hat dann je Maschine einen Abschnitt mit eigenen Plätzen:

```text
Anzeigen: [Alle]  Große  Kleine

Große · 2 Teile · 4.200 m
⠿ 📌  □ Normal    15.01.2027  4720  Teil 1    100 Matt  …  [⋮]
⠿     ■ Dringend  08.01.2027  4711  Umschlag  100 Matt  …  [⋮]

Kleine · 1 Teil · 2.500 m
⠿     ■ Dringend  08.01.2027  4711  Beileger  50 Glanz  …  [⋮]

Ohne passende Maschine · 1 Teil · 300 m
      ■ Eilig     12.01.2027  4730  Teil 1    100 Matt  …  [⋮]
```

Bei hoher Auslastung oder einer Störung wechselt ein Teil über „⋮“ und „Maschine wechseln …“. Passt der Bogen auf die andere Maschine nur quer, wird er gedreht und braucht dann meist eine andere Folie:

```text
┌ Maschine wechseln ───────────────────────────┐
│ 4711 · Umschlag                              │
│ Von Große nach [ Kleine                   ▾] │
│ Der Bogen wird gedreht:                      │
│ 100 × 70 cm  →  70 × 100 cm                  │
│ Folie [ 70 Matt                           ▾] │
│ Verbrauch: 700 m  →  1.000 m                 │
│                     [Abbrechen]  [Wechseln]  │
└──────────────────────────────────────────────┘
```

Im Auftragsdialog steht unter der Länge die Maschine:

```text
│ Breite, quer zur Folie      [ 100   ] cm         │
│ Länge, entlang der Folie    [  70   ] cm  [Drehen]
│ Maschine [ Automatisch: Große                 ▾] │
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

- **R30:** Nummer, Name, Kunde und Bezeichnung stehen nie im Serverprotokoll und nie in Warnungen oder Fehlermeldungen, weil diese unter [Meldungen](message-log.md) gesammelt werden und mit Rückmeldungen mitgehen. Dasselbe gilt für die Weiterverarbeitung, sowohl am Teil als auch in der Liste der Optionen.

### Weiterverarbeitung

- **R31:** Die Liste in den Optionen hat höchstens 30 Einträge und beginnt leer. Jeder Eintrag hat 1 bis 50 Zeichen; Leerzeichen am Anfang und Ende entfallen. Derselbe Eintrag darf nur einmal vorkommen, auch nicht in anderer Groß- und Kleinschreibung.
- **R32:** Einträge lassen sich hinzufügen, umbenennen, entfernen und mit Pfeilen verschieben. Alles gilt erst mit „Speichern“, dann aber in allen Browsern ohne Neuladen. „Speichern“ ist gesperrt, solange ein Eintrag leer oder ungültig ist; zu lange und doppelte Einträge werden am Feld erklärt. Der Server prüft erneut.
- **R33:** Die Liste lässt sich in jedem Browser ändern.
- **R34:** Zu jedem Teil lassen sich bis zu 10 Einträge der Liste wählen. Die Auswahl ist freiwillig. Eigener Text ist am Teil nicht möglich.
- **R35:** Am Teil wird der Text der gewählten Einträge gespeichert. Umbenennen, Entfernen und Verschieben in den Optionen ändern gespeicherte Teile nicht, weder offene noch erledigte.
- **R36:** Die gewählten Einträge stehen am Teil in der Reihenfolge der Liste. Maßgeblich ist die Liste zu dem Zeitpunkt, an dem die Auswahl geändert wird. Einträge, die es in der Liste nicht mehr gibt, stehen dahinter.
- **R37:** Gibt es einen gewählten Eintrag nicht mehr in der Liste, nennt ihn der Dialog bei offenen Teilen unter der Auswahl. Er bleibt gewählt und sperrt weder „Speichern“ noch „Erledigt“. Ist er abgewählt, lässt er sich nicht wieder wählen. Die Auftragsliste zeigt ihn ohne Hinweis.
- **R38:** Die Auftragsliste zeigt die Weiterverarbeitung in beiden Tabs, als Tabelle und als Karte. Ohne Auswahl bleibt die Spalte leer, und auf der Karte entfällt die Zeile.
- **R39:** In der Tabelle stehen die kaschierten Seiten unter der Folie. „⋮“ steht in jeder Zeile rechts in einer eigenen Spalte und rutscht bei keiner Fensterbreite unter die anderen Knöpfe.
- **R40:** Die Weiterverarbeitung wird nur angezeigt. Aus ihr werden weder Termin noch Dauer berechnet, und sie bucht nichts.

Für erledigte Teile und gleichzeitige Änderungen gelten R12 und R14 auch für die Weiterverarbeitung.

### Reihenfolge von Hand

- **R41 (approved):** Die offenen Teile werden einzeln sortiert, nach derselben Regel wie in R15: Dringlichkeit, Liefertermin, Nummer oder Name. Danach gilt die Reihenfolge der Teile im Auftrag. Der letzte Satz von R15 entfällt: Durch das Verschieben können die Teile eines Auftrags getrennt stehen.
- **R42 (approved):** Ein verschobenes Teil ist auf seinem neuen Platz fest. Die übrigen Teile füllen die freien Plätze in der Reihenfolge von R41. Ein Platz ist die Stelle unter den offenen Teilen, von 1 an gezählt. Zwei Teile sind nie auf demselben Platz fest.
- **R43 (approved):** Nach dem Verschieben steht die Liste genau so da, wie sie beim Loslassen zu sehen war. Feste Teile, an denen das Teil vorbeigezogen wurde, weichen um einen Platz aus und bleiben fest.
- **R44 (approved):** Wird ein offenes Teil erledigt, aus seinem Auftrag entfernt oder mit ihm gelöscht, rücken alle festen Teile dahinter um einen Platz auf. So kommt jedes feste Teil irgendwann als Nächstes dran.
- **R45 (approved):** Neue Aufträge verschieben feste Teile nicht. Auch ein neuer dringender Auftrag steht hinter einem Teil, das auf Platz 1 fest ist.
- **R46 (approved):** Eine geänderte Dringlichkeit, ein geänderter Liefertermin oder Name sortiert nur die Teile neu, die nicht fest sind.
- **R47 (approved):** „Als Nächstes“ macht das Teil auf Platz 1 fest, auch wenn es dort schon steht. „Nach oben“ und „Nach unten“ verschieben es um einen Platz und machen es dort fest. Ein Eintrag ist gesperrt, wenn er nichts ändern würde.
- **R48 (approved):** „Fixierung lösen“ sortiert das Teil wieder automatisch ein. Andere feste Teile behalten ihren Platz.
- **R49 (approved):** Feste Teile sind an einem Zeichen zu erkennen, das auch ohne Farbe auffällt und für Vorleseprogramme einen Text hat.
- **R50 (approved):** Alles, was das Ziehen kann, geht auch über das Menü „⋮“, also mit der Tastatur, auf Touchgeräten und auf den Karten in schmalen Fenstern. Die Karten haben keinen Griff.
- **R51 (approved):** Erledigte Teile offener Aufträge stehen abgesetzt unter allen offenen Teilen, das zuletzt erledigte zuerst. Sie zählen nicht als Platz und lassen sich nicht verschieben. Die oberste Zeile ist damit immer das nächste Teil. Das ersetzt Punkt 2 unter [Erledigen und zurücknehmen](#erledigen-und-zurücknehmen), nach dem sie an ihrem Platz bleiben.
- **R52 (approved):** „Rückgängig“ macht auch die Folgen für die Reihenfolge rückgängig: Ein Teil, das fest war, ist wieder auf demselben Platz fest, ein anderes wird automatisch einsortiert. Feste Teile, die dadurch hinter ihm stehen, rücken wieder um einen Platz nach hinten. Unmittelbar nach dem Erledigen ergibt das genau die vorherige Reihenfolge. Das gilt auch, wenn der Auftrag schon abgeschlossen war.
- **R53 (approved):** Die Reihenfolge ist in allen Browsern dieselbe und ändert sich ohne Neuladen. Sie lässt sich in jedem Browser ändern.
- **R54 (approved):** Verschieben und „Fixierung lösen“ zählen nicht als Änderung des Auftrags nach R14. Offene Auftragsdialoge bleiben gültig, und ihr „Speichern“ ändert keine Fixierung vorhandener Teile.
- **R55 (approved):** Gespeichert werden nur die Fixierungen, nicht die berechnete Reihenfolge. Ändert eine neue Programmversion die Regel aus R41, gilt sie sofort für alle offenen Teile, und die Fixierungen bleiben.

### Verbrauch

- **R56 (approved):** Der Verbrauch eines Teils in Metern ist `Länge des Bogens in cm / 100 × Bogenzahl × kaschierte Seiten × (1 + Zuschlag in % / 100)`. Gerechnet wird mit einer Bahn Bogen, die ohne Lücke und ohne Überlappung auf der Folie liegen. Die Breite des Bogens zählt nicht mit.
- **R57 (approved):** Der Verbrauch in Rollen ist der Verbrauch in Metern geteilt durch die Rollenlänge, die für die Kategorie der Folie gespeichert ist.
- **R58 (approved):** Angezeigt wird immer aufgerundet: Meter auf ganze Zahlen, Rollen auf eine Nachkommastelle. Die Rollen werden aus den nicht gerundeten Metern berechnet. Beispiel: 2.500 Bogen zu 100 cm auf einer Seite, ohne Zuschlag und mit 3.000 m je Rolle, ergeben „2.500 m · ca. 0,9 Rollen“, mit 5 % Zuschlag „2.625 m · ca. 0,9 Rollen“.
- **R59 (approved):** Ist für die Kategorie keine gültige Rollenlänge gespeichert, stehen nur die Meter da, ohne Hinweis. Ein Preis von 0 stört nicht.
- **R60 (approved):** Der Verbrauch steht in beiden Tabs, in der Tabelle in der Spalte „Bogen“ und auf der Karte. Eine eigene Spalte bekommt er nicht.
- **R61 (approved):** Der Verbrauch wird nur angezeigt und weder gespeichert noch gebucht. Er folgt Änderungen von Auftrag, Rollenlänge und Zuschlag in allen Browsern ohne Neuladen, auch bei erledigten Teilen.
- **R62 (approved):** Der Zuschlag gilt für alle Aufträge. Er ist Pflicht, liegt zwischen 0 und 100 % mit höchstens einer Nachkommastelle und beträgt ohne gespeicherten Wert 0 %. „Speichern“ ist gesperrt, solange die Eingabe fehlt oder ungültig ist. Ungültige Eingaben werden am Feld erklärt. Der Server prüft erneut. Der Zuschlag lässt sich in jedem Browser ändern.

### Bestandsprüfung

Die Bestandsprüfung baut auf dem Verbrauch (R56 bis R62) auf.

- **R63 (approved):** Der Bedarf einer Folie ist die Summe des nicht gerundeten Verbrauchs in Rollen (R57) aller offenen Teile mit dieser Folie, auch aus verschiedenen Aufträgen. Erledigte Teile zählen nicht. Geprüft werden nur Folien, die ein offenes Teil braucht.
- **R64 (approved):** Die Reserve einer Folie ist die Menge, bei der nach den [Bestellstufen](orders.md#bestellstufen) bestellt würde: benötigte Menge minus die fehlenden Rollen der erreichten Stufe, mindestens 0, multipliziert mit dem Prozentwert aus den Optionen. Ist die benötigte Menge nicht gesetzt oder 0 oder gibt es die Folie nicht mehr, gilt statt der Reserve eine feste Grenze von 1 Rolle, unabhängig vom Prozentwert. Mit den Standardstufen und 100 % ergibt das:

  | Benötigt | Bestellen ab fehlenden | Reserve |
  | --- | --- | --- |
  | 1 | 1 | 0 |
  | 3 | 2 | 1 |
  | 7 | 3 | 4 |
  | 10 | 5 | 5 |

- **R65 (approved):** Jede geprüfte Folie steht höchstens einmal im Rahmen, und zwar in der ersten zutreffenden Gruppe:
  1. „Reicht wahrscheinlich nicht“: Der Bedarf ist größer als Bestand und offene Bestellungen zusammen.
  2. „Reicht erst mit der offenen Bestellung“: Der Bedarf ist größer als der Bestand.
  3. „Wird knapp“: Von Bestand und offenen Bestellungen zusammen bliebe nach allen offenen Teilen höchstens die Reserve übrig, bei Folien ohne benötigte Menge weniger als 1 Rolle.
- **R66 (approved):** Jede Zeile nennt Folie, Bedarf, Bestand und bestellte Rollen, bei „Wird knapp“ auch den Rest und die Reserve, bei Folien ohne benötigte Menge nur den Rest. Der Bedarf wird auf eine Nachkommastelle aufgerundet, der Rest abgerundet, die Reserve gerundet und ohne „,0“ angezeigt. Entschieden wird immer mit den nicht gerundeten Werten. Innerhalb einer Gruppe sind die Folien wie in der [Folienansicht](foil-viewer.md) sortiert.
- **R67 (approved):** Folien ohne gültige Rollenlänge nennt eine eigene Zeile „Nicht geprüft, Rollenlänge fehlt“.
- **R68 (approved):** Eine Folie, die es nicht mehr gibt, hat den Bestand 0 und den Zusatz „gibt es nicht mehr“. Offene Bestellungen mit ihrem Namen und ihrer Kategorie zählen mit.
- **R69 (approved):** Der Bestand zählt ganze Rollen. Angebrochene und für laufende Arbeiten schon entnommene Rollen zählen nicht mit, weil ihr Rest nicht bekannt ist. Die Prüfung warnt dadurch eher zu früh als zu spät.
- **R70 (approved):** Der Rahmen steht nur im Tab „Offen“, in jeder Fensterbreite. Gibt es nichts zu nennen, fehlt er ganz. Die Gruppen sind auch ohne Farbe an ihrem Text zu unterscheiden. An den Zeilen der Auftragsliste steht kein Hinweis.
- **R71 (approved):** Der Rahmen folgt Änderungen von Aufträgen, Bestand, benötigten Mengen, Bestellungen, Bestellstufen, Rollenlängen, Zuschlag und Prozentwert in allen Browsern ohne Neuladen.
- **R72 (approved):** Die Prüfung sperrt, bestellt und bucht nichts. „Bestellen“ und „Bedarf übernehmen“ rechnen weiter ohne die Aufträge.
- **R73 (approved):** Der Prozentwert gilt für alle Folien, ist eine ganze Zahl von 0 bis 300 und beträgt ohne gespeicherten Wert 100. Er steht unter dem Zuschlag aus R62 im selben Rahmen und wird mit demselben „Speichern“ übernommen. Für Eingabe, Prüfung und Änderung in jedem Browser gilt R62. Die Bestellstufen ändert er nicht.

### Plan als PDF

Der Plan als PDF baut auf der Reihenfolge von Hand (R41 bis R55) und dem Verbrauch (R56 bis R62) auf, nicht auf der Bestandsprüfung.

- **R74 (approved):** „Plan als PDF“ steht neben „Neuer Auftrag“ und nur, wenn es mindestens ein offenes Teil gibt.
- **R75 (approved):** Das PDF enthält alle offenen Teile aller offenen Aufträge in der Reihenfolge der Liste „Offen“, auch mit ihren festen Plätzen. Erledigte Teile, Fixierungszeichen und die Bestandsprüfung stehen nicht darin.
- **R76 (approved):** Jede Zeile nennt Platz, Dringlichkeit, Liefertermin mit „überfällig“, Nummer oder Name des Auftrags, Teil, Folie mit „gibt es nicht mehr“, kaschierte Seiten, Weiterverarbeitung, Bogenzahl, Format und Verbrauch, mit denselben Texten und Rundungen wie die Liste. Dazu kommt ein leeres Kästchen zum Abhaken von Hand.
- **R77 (approved):** Der Kunde steht nicht im PDF.
- **R78 (approved):** Die Dringlichkeit ist auch im Schwarz-Weiß-Druck an ihrem Wort zu erkennen.
- **R79 (approved):** Das Format ist A4 quer. Die Überschrift „Auftragsplan“ nennt Datum und Uhrzeit der Erstellung, am Ende steht die Zahl der Teile, zum Beispiel „Gesamt: 1 Teil“ oder „Gesamt: 3 Teile“. Spaltenköpfe wiederholen sich auf Folgeseiten, eine Zeile wird nicht auf zwei Seiten verteilt, und die Fußzeile nennt „Seite x von y“. Lange Texte brechen um und werden nicht abgeschnitten.
- **R80 (approved):** Die Datei heißt `Auftragsplan-JJJJ-MM-TT.pdf` mit dem Tag der Erstellung.
- **R81 (approved):** Im Übrigen gelten R2 und R10 bis R12 von [PDF-Download](pdf-download.md): gesperrte Knöpfe während des Erstellens, Ortszeit des Servers, deutsche Formate, ein einheitlicher Stand und keine Schriften auf dem Server. „überfällig“ richtet sich im PDF nach dem Tag des Servers.
- **R100 (approved):** „Plan als PDF“ ist ein geteilter Knopf: Ein Klick zeigt den Plan in einem neuen Tab, „Als Datei speichern“ im Menü speichert ihn. Dafür gelten R13 bis R19 von [PDF-Download](pdf-download.md), mit dem Dateinamen aus R80. Das ersetzt das direkte Speichern.

### Mehrere Maschinen

Die Maschinen bauen auf der Reihenfolge von Hand (R41 bis R55) und dem Verbrauch (R56 bis R62) auf. Was R82 bis R99 zu Bestandsprüfung und PDF sagen, gilt, sobald es diese gibt.

#### Maschinen in den Optionen

- **R82 (approved):** Die Liste hat höchstens 10 Maschinen und beginnt leer. Jede hat einen Namen mit 1 bis 50 Zeichen, der nur einmal vorkommt, auch nicht in anderer Groß- und Kleinschreibung, und eine größte Breite und Länge. Für diese Maße gelten die Grenzen aus R9.
- **R83 (approved):** Maschinen lassen sich hinzufügen, ändern und entfernen. Alles gilt erst mit „Speichern“, dann aber in allen Browsern ohne Neuladen. „Speichern“ ist gesperrt, solange eine Eingabe fehlt oder ungültig ist. Ungültige Eingaben werden am Feld erklärt. Der Server prüft erneut. Jeder Browser kann die Liste ändern.
- **R84 (approved):** Entfernt man eine Maschine, der offene Teile zugeordnet sind, nennt „Speichern“ zuerst deren Zahl und fragt nach. Danach werden diese Teile nach R86 neu zugeordnet; ihre Wahl von Hand und ihre festen Plätze entfallen. Kein Teil wird gelöscht, und Format und Folie bleiben, wie sie sind.
- **R85 (approved):** Mit weniger als zwei Maschinen hat die Liste keine Wirkung: Es gibt dann eine gemeinsame Liste ohne Abschnitte, Auswahl und Maschinenwechsel.

#### Zuordnung

- **R86 (approved):** Jedes Teil gehört zu einer Maschine. Ein Bogen passt, wenn seine Breite und Länge in der eingetragenen Richtung höchstens so groß sind wie die der Maschine. Automatisch gilt unter den passenden die mit der kleinsten Breite, dann die mit der kleinsten Länge, dann die erste der Liste.
- **R87 (approved):** Im Auftragsdialog und beim Maschinenwechsel lässt sich stattdessen eine Maschine von Hand wählen. Diese Wahl gilt, solange der Bogen auf sie passt, sonst gilt wieder R86.
- **R88 (approved):** Der Auftragsdialog zeigt zu jedem Teil die automatische Maschine, sobald Breite und Länge gültig sind. „Drehen“ tauscht Breite und Länge. Passt der Bogen nur gedreht auf eine Maschine oder auf keine, steht das als Hinweis da. Er sperrt „Speichern“ nicht.
- **R89 (approved):** Teile, die in der eingetragenen Richtung auf keine Maschine passen, stehen in einem eigenen Abschnitt „Ohne passende Maschine“ nach allen Maschinen. Dort wird automatisch sortiert, und Teile lassen sich nicht verschieben. Sie lassen sich erledigen und wechseln.

#### Maschine wechseln

- **R90 (approved):** „Maschine wechseln …“ steht im Menü „⋮“ jedes offenen Teils und gilt nur für dieses. Zur Wahl stehen die anderen Maschinen, auf die der Bogen in der eingetragenen Richtung oder gedreht passt. Gibt es keine, ist der Eintrag gesperrt.
- **R91 (approved):** Passt der Bogen nur gedreht, tauscht der Wechsel Breite und Länge. Passt er in beiden Richtungen, bleibt die Richtung, und er lässt sich im Dialog auf Wunsch drehen.
- **R92 (approved):** Der Dialog zeigt altes und neues Format und den alten und neuen Verbrauch nach R56 bis R59. Ohne Drehen ist die bisherige Folie vorbelegt. Mit Drehen ist die Folie leer und muss gewählt werden; auch die bisherige darf es sein. Ohne Folie ist „Wechseln“ gesperrt.
- **R93 (approved):** „Wechseln“ ändert Maschine, Format und Folie gemeinsam oder gar nicht. Es ist eine Änderung des Auftrags nach R14 und wird nur gespeichert, wenn sich der Auftrag seit dem Öffnen nicht geändert hat.

#### Liste und Reihenfolge

- **R94 (approved):** „Offen“ hat je Maschine einen Abschnitt in der Reihenfolge der Optionen. Die Überschrift nennt die Maschine, die Zahl ihrer offenen Teile und deren Verbrauch in Metern. Ein Abschnitt ohne Teile bleibt mit „Keine offenen Teile“ stehen. Die erledigten Teile offener Aufträge (R51) stehen gemeinsam ganz unten.
- **R95 (approved):** Plätze, Fixierungen, Aufrücken und alle Befehle aus R41 bis R55 gelten je Maschine. Gezogen wird nur innerhalb eines Abschnitts.
- **R96 (approved):** Kommt ein Teil auf eine andere Maschine, auch durch ein neues Format oder geänderte Maschinen, ist es nicht mehr fest und wird dort automatisch einsortiert. Auf der alten Maschine rücken feste Teile dahinter auf (R44). Nach „Rückgängig“ (R52) ist es nur dann wieder fest, wenn es noch zur selben Maschine gehört.
- **R97 (approved):** Mit „Anzeigen“ lässt sich die Liste auf eine Maschine beschränken, auch die erledigten Teile. „Ohne passende Maschine“ bleibt immer sichtbar, solange es solche Teile gibt. Der Browser merkt sich die Auswahl, andere Browser betrifft sie nicht.

#### Bestandsprüfung und PDF

- **R98 (approved):** Die Bestandsprüfung (R63 bis R73) zählt die Teile aller Maschinen zusammen, unabhängig von „Anzeigen“.
- **R99 (approved):** Der Plan als PDF (R74 bis R81) ist eine Datei für alle Maschinen, unabhängig von „Anzeigen“. Jede Maschine mit offenen Teilen beginnt auf einer neuen Seite mit der Überschrift „Auftragsplan – “ und ihrem Namen, eigener Nummerierung und eigener Gesamtzahl. Teile ohne passende Maschine stehen zuletzt. „Seite x von y“ zählt über die ganze Datei.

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
| Ältere Aufträge ohne Weiterverarbeitung | Sie bleiben unverändert lesbar; ihre Teile haben keine Auswahl |
| Ein Eintrag wird umbenannt oder entfernt, während der Auftragsdialog offen ist | Er bleibt gewählt und wird als nicht mehr vorhanden genannt; Speichern ist möglich |
| Ein Teil hat schon 10 Einträge | Ein weiterer lässt sich nicht wählen; der Dialog nennt die Grenze |
| Zwei Browser ändern die Liste in den Optionen | Die Änderung des anderen verwirft keine ungespeicherte Eingabe; gespeichert bleibt, was zuletzt gespeichert wurde |
| Das Speichern der Liste scheitert | Einblendung; die Eingaben bleiben stehen |
| Die gespeicherte Liste ist unlesbar oder ungültig | Sie gilt als leer, bis eine neue gespeichert ist; das Serverprotokoll enthält eine Warnung ohne die Einträge. Die Texte an den Teilen bleiben erhalten |
| Sehr lange Einträge | Sie brechen um; die Seite wird nicht breiter als das Fenster |
| Zwei Browser verschieben verschiedene Teile | Beides gilt nacheinander. Hat sich die Liste inzwischen geändert, zählt der Platz, auf den gezogen wurde, höchstens der letzte |
| Zwei Browser verschieben dasselbe Teil | Es gilt das letzte Verschieben; keiner bekommt einen Fehler |
| Das verschobene Teil wurde inzwischen erledigt oder gelöscht | Einblendung, dass es nicht mehr offen ist; die Reihenfolge bleibt |
| Das Verschieben scheitert, zum Beispiel ohne Verbindung | Einblendung; die Liste zeigt wieder den alten Stand |
| Ein Teil wird dort losgelassen, wo es schon stand | Nichts ändert sich, es wird auch nicht fest |
| Die Liste ändert sich während des Ziehens | Das Ziehen darf abbrechen; die Liste zeigt danach den aktuellen Stand |
| Ältere Datenbank ohne Fixierungen | Sie wird beim Start erweitert; kein Teil ist fest |
| Die Folie eines Teils gibt es nicht mehr | Der Verbrauch steht weiter da; maßgeblich ist die Rollenlänge ihrer Kategorie |
| Die Rollenlängen sind noch nicht geladen | Es stehen nur die Meter da; die Rollen kommen ohne Neuladen dazu |
| Ein anderer Browser ändert den Zuschlag, während hier getippt wird | Die ungespeicherte Eingabe bleibt erhalten; der letzte Speichervorgang gilt |
| Das Speichern des Zuschlags scheitert | Einblendung; die Eingabe bleibt stehen |
| Der gespeicherte Zuschlag ist unlesbar oder ungültig | Es gilt 0 %, bis ein neuer gespeichert ist; das Serverprotokoll enthält eine Warnung |
| Bestand, Bestellungen, Bestellstufen oder Rollenlängen sind noch nicht geladen | Der Rahmen erscheint erst, wenn alles vorliegt, damit keine falsche Warnung aufblitzt |
| Der gespeicherte Prozentwert ist unlesbar oder ungültig | Es gelten 100 %, bis ein neuer gespeichert ist; das Serverprotokoll enthält eine Warnung |
| Der Prozentwert ist 0 | „Wird knapp“ erscheint bei Folien mit benötigter Menge nur, wenn genau nichts übrig bliebe; alles andere bleibt |
| Viele Folien oder lange Namen | Der Rahmen wird höher, die Zeilen brechen um; die Seite wird nicht breiter als das Fenster |
| Beim Erstellen des PDFs gibt es keine offenen Teile mehr | Einblendung „Es gibt keine offenen Teile.“, keine Datei |
| Das PDF lässt sich nicht erstellen, oder der Server ist nicht erreichbar | Einblendung mit dem Fehler, ein neuer Versuch ist möglich |
| Der Plan ändert sich nach dem Ausdruck | Das Blatt zeigt den alten Stand; die Uhrzeit in der Überschrift macht das erkennbar |
| Die Rollenlänge fehlt | Im PDF stehen wie in der Liste nur die Meter |
| Eine Maschine wird umbenannt | Ihre Teile, die Wahl von Hand und die festen Plätze bleiben |
| Die Maße einer Maschine ändern sich | Die Teile werden nach R86 und R87 neu zugeordnet; nur Teile, die dabei die Maschine wechseln, verlieren ihren festen Platz |
| Die gemerkte Auswahl „Anzeigen“ nennt eine entfernte Maschine | Es werden alle angezeigt |
| Der Browser kann die Auswahl „Anzeigen“ nicht speichern | Sie gilt bis zum Neuladen; eine Meldung gibt es nicht |
| Die gewählte Maschine wird entfernt, während ein Dialog offen ist | Der Wechsel meldet es und speichert nichts; im Auftragsdialog gilt wieder „Automatisch“ |
| Ein Teil wird erledigt oder gelöscht, während „Maschine wechseln“ offen ist | „Wechseln“ meldet es, nichts wird gespeichert |
| Zwei Browser ändern die Liste der Maschinen | Die Änderung des anderen verwirft keine ungespeicherte Eingabe; gespeichert bleibt, was zuletzt gespeichert wurde |
| Das Speichern der Maschinen oder ein Wechsel scheitert | Einblendung; die Eingaben bleiben stehen |
| Die gespeicherten Maschinen sind unlesbar oder ungültig | Die Liste gilt als leer, bis eine neue gespeichert ist; das Serverprotokoll enthält eine Warnung. Die Wahl von Hand an den Teilen bleibt erhalten |
| Vorhandene Aufträge, wenn die ersten Maschinen angelegt werden | Ihre offenen Teile werden nach R86 zugeordnet; feste Plätze aus der gemeinsamen Liste entfallen |
| Von zwei Maschinen wird eine entfernt | Es gibt wieder eine gemeinsame Liste, in der zunächst kein Teil fest ist |

## Daten

Gespeichert werden je Auftrag Nummer oder Name, Kunde, Liefertermin und Dringlichkeit, je Teil Bezeichnung, Name und Kategorie der Folie, kaschierte Seiten, Breite, Länge, Bogenzahl und der Zeitpunkt, an dem es erledigt wurde, dazu die Texte der gewählten Weiterverarbeitungen, außerdem die Frist und die Liste der Weiterverarbeitungen. Alles liegt in der Datenbank auf dem Server und ist für alle im Netzwerk lesbar, auch die Namen der Kunden. Wer etwas geändert hat, wird nicht gespeichert, weil es keine Anmeldung gibt.

Mit R82 bis R97 (approved) kommen die Maschinen mit Name und Maßen hinzu, je Teil die von Hand gewählte Maschine und die Maschine, an der es fest ist. Die automatische Zuordnung wird nicht gespeichert. Die Auswahl „Anzeigen“ liegt nur im Browser.

Mit R73 (approved) kommt der Prozentwert für die Reserve hinzu.

Mit R62 (approved) kommt der Zuschlag für Verschnitt hinzu.

Mit R55 (approved) kommt je Teil der feste Platz hinzu.

Kaschierte Seiten, Format, Richtung und Bogenzahl werden jetzt nur angezeigt. Sie werden schon gespeichert, damit sich der Verbrauch später auch für vorhandene Aufträge berechnen lässt.

## Abgrenzung

Die Reihenfolge von Hand, die Anzeige des Verbrauchs, die Prüfung des Bestands und das PDF gibt es noch nicht; das sind spätere Schritte mit eigens markierten Anforderungen. Keine Suche und keine Filter, keine Notizen und keine Anhänge, keine Kundenverwaltung, kein Kopieren von Aufträgen und kein Hinweis auf doppelte Nummern. Die Aufträge gehören nicht zum [Datenexport](data-transfer.md), und das Dashboard zeigt sie nicht.

Zur Weiterverarbeitung gehören nicht das Abhaken einzelner Arbeitsschritte, Mengen, Dauer und Termine je Eintrag sowie Filtern oder Sortieren der Auftragsliste danach.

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
- Gewählt: eine feste Auswahlliste in den Optionen. Verworfen: freier Text am Teil. Grund: Dieselbe Arbeit heißt so überall gleich.
- Gewählt: Die Liste beginnt leer. Verworfen: Vorgaben. Grund: Die üblichen Arbeiten legt der Benutzer selbst an.
- Gewählt: Umbenennen ändert vorhandene Teile nicht. Verworfen: Offene Teile folgen wie bei den Folien. Grund: Sonst bekäme ein Auftrag unbemerkt eine andere Arbeit, und gerade offene Auftragsdialoge ließen sich nicht mehr speichern. Dafür bleibt auch ein Tippfehler stehen, bis am Teil neu gewählt wird.
- Gewählt: Ein entfernter Eintrag bleibt in der Auftragsliste ohne Hinweis stehen. Verworfen: „gibt es nicht mehr“ wie bei den Folien. Grund: Die Arbeit ist trotzdem zu tun.
- Gewählt: Reihenfolge von Hand. Verworfen: alphabetisch. Grund: Die Liste kann so der Folge der Arbeitsschritte entsprechen.
- Gewählt: eigene Spalte, die Seiten ziehen unter die Folie. Verworfen: eine Spalte mehr. Grund: Die Tabelle ist bei mittlerer Breite schon eng.
- Gewählt: Die automatische Sortierung läuft immer, verschobene Teile sind auf ihrem Platz fest. Verworfen: eine Reihenfolge, die nach dem ersten Verschieben ganz von Hand gilt und sich über einen Knopf zurücksetzen lässt. Grund: Neue und geänderte Aufträge finden ihren Platz weiter selbst, und es gibt keinen Umschalter.
- Gewählt: Feste Teile rücken auf, wenn davor etwas erledigt wird. Verworfen: ein dauerhaft gleicher Platz. Grund: Ein Teil auf Platz 2 bliebe sonst immer das zweite und käme nie dran.
- Gewählt: Erledigte Teile offener Aufträge stehen unter den offenen. Verworfen: Sie bleiben an ihrem Platz. Grund: Sonst stünde Erledigtes über dem nächsten Teil, und die Plätze wären nicht eindeutig.
- Gewählt: kein Eintrag „Ganz nach unten“. Grund: Feste Teile rücken auf, das Teil bliebe also nicht das letzte.
- Gewählt: ein Zuschlag in Prozent für alle Aufträge in den Optionen. Verworfen: kein Zuschlag oder feste Meter je Teil. Grund: Der Wert lässt sich an die Erfahrung anpassen, ohne dass jedes Teil eine weitere Eingabe braucht.
- Gewählt: Ohne bekannte Rollenlänge stehen nur die Meter da. Verworfen: ein Hinweis in jeder Zeile. Grund: Die Liste ist schon eng, und die Meter sind auch allein brauchbar.
- Gewählt: Der Verbrauch steht unter der Bogenzahl. Verworfen: eine eigene Spalte. Grund: Die Tabelle ist bei mittlerer Breite schon eng.
- Gewählt: Die Reserve folgt aus benötigter Menge und Bestellstufen und lässt sich mit einem Prozentwert verschieben. Verworfen: eine feste Reserve in Rollen, ein Aufschlag in Prozent auf den Bedarf oder gar keine Reserve. Grund: Von Folien, die in größerer Zahl vorhanden sind, wird oft mehr gebraucht, und sie müssen früher bestellt werden.
- Gewählt: Ohne benötigte Menge wird gewarnt, wenn weniger als 1 Rolle übrig bliebe. Verworfen: keine Reserve. Grund: Auch solche Folien sollen nicht unbemerkt zu Ende gehen.
- Gewählt: ein Rahmen über der Liste. Verworfen: ein Hinweis an jedem betroffenen Teil. Grund: In den Zeilen ist wenig Platz, und die Hinweise würden mit jedem Verschieben wandern.
- Gewählt: Folien ohne Rollenlänge werden genannt. Verworfen: sie still auszulassen. Grund: Es sähe sonst so aus, als wäre alles geprüft.
- Gewählt: Der Plan als PDF enthält den Kunden nicht. Verworfen: der Kunde unter der Nummer wie in der Liste. Grund: Das Blatt liegt offen herum oder landet im Papierkorb, und für die Arbeit an der Maschine reichen Nummer oder Name, Teil und Folie.
- Gewählt: A4 quer. Verworfen: A4 hoch wie die übrigen PDFs. Grund: Die Liste hat zu viele Spalten.
- Gewählt: Die Maschine folgt automatisch aus dem Format und lässt sich von Hand ändern. Verworfen: jedes Mal selbst wählen. Grund: Meist entscheidet das Format, nur bei hoher Auslastung oder einer Störung nicht.
- Gewählt: Der Wechsel dreht den Bogen nur, wenn er sonst nicht passt, und verlangt dann die Wahl der Folie. Verworfen: nur die Maschine ändern. Grund: Gedreht läuft der Bogen mit einer anderen Folienbreite und einem anderen Verbrauch, sonst rechnete die Bestandsprüfung mit der falschen Folie.
- Gewählt: Teile wechseln einzeln. Verworfen: eine Maschine als gestört melden und alle Teile auf einmal umziehen oder nach Auslastung verteilen lassen. Grund: Zu jedem gedrehten Teil muss die passende Folie gewählt werden.
- Gewählt: Maschinen sind in den Optionen einstellbar und lassen sich entfernen. Verworfen: zwei fest eingebaute Maschinen. Grund: Der Maschinenpark kann sich ändern, wenn auch selten.
- Gewählt: ein Abschnitt je Maschine mit einer Auswahl. Verworfen: ein eigener Tab je Maschine. Grund: So bleibt der ganze Plan auf einen Blick sichtbar, und der PC an der Maschine zeigt trotzdem nur seine Liste.

## Reihenfolge der Umsetzung

Die mit `(approved)` markierten Anforderungen werden in diesen Schritten umgesetzt, jeder als eigene Änderung. Ein fertiger Schritt entfällt hier, mit dem letzten der ganze Abschnitt.

| Schritt | Anforderungen | Braucht |
| --- | --- | --- |
| 1. Verbrauch | R56 bis R62 | – |
| 2. Reihenfolge von Hand | R41 bis R55 | – |
| 3. Mehrere Maschinen | R82 bis R97 | Verbrauch, Reihenfolge von Hand |
| 4. Plan als PDF | R74 bis R81, R99, R100 | Verbrauch, Reihenfolge von Hand, Mehrere Maschinen |
| 5. Bestandsprüfung | R63 bis R73, R98 | Verbrauch |

- Die Reihenfolge von Hand berücksichtigt schon, dass feste Plätze mit Schritt 3 je Maschine gelten (R95). Die Fixierungen werden so gespeichert, dass die Maschine später ohne Umbau dazukommen kann.
- Die Bestandsprüfung kann vorgezogen werden, sobald es den Verbrauch gibt. Ohne Maschinen ist R98 von selbst erfüllt.

## Offene Fragen

Keine
