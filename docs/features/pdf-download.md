# PDF-Download

**Status:** implemented

## Ziel

Folienbestand und offene Bestellungen lassen sich als PDF speichern, um sie abzulegen, weiterzugeben oder auszudrucken. Für die Inventur gibt es eine Liste, in die der gezählte Bestand von Hand eingetragen wird.

## Verhalten

1. Das Dashboard hat neben der Folienkarte eine Karte „PDF-Download“. Sie nennt die Zahl der offenen Bestellungen und hat die Knöpfe „Bestandsliste“, „Inventurliste“ und „Bestellungen“.
2. Auf der Seite „Bestellungen“ hat jede Karte einen Knopf „PDF“. Neben „Eigene Bestellung“ steht „Alle als PDF“.
3. Die [Folienansicht](foil-viewer.md) hat neben „Bestellen“ den Knopf „Bestand als PDF“. Er speichert die Bestandsliste mit den Folien aller Kategorien.
4. Ein Klick erstellt das PDF auf dem Server, danach speichert der Browser es als Datei. Eine Erfolgsmeldung gibt es nicht.

```text
┌ PDF-Download ────────────┐    Bestandsliste            Inventurliste
│ Offene Bestellungen: 3   │    Name  Anzahl  Benötigt   Name  Anzahl  Benötigt  Gezählt
│ [Bestandsliste]          │    70         4         6   70         4         6  [     ]
│ [Inventurliste]          │    50         2         –   50         2         –  [     ]
│ [Bestellungen]           │    Gesamt: 7 Rollen
└──────────────────────────┘
```

### Anzeige im Browser (approved)

Ein Klick auf einen PDF-Knopf zeigt das PDF künftig in einem neuen Tab. Der Pfeil daneben öffnet ein Menü mit „Als Datei speichern“; es speichert wie bisher. Die Karte im Dashboard heißt dann „PDF“.

```text
┌ PDF ─────────────────────┐    Karte einer Bestellung:
│ Offene Bestellungen: 3   │    [Abschließen]  E-Mail  PDF ▾
│ [ Bestandsliste    | ▾ ] │                           └──────────────────────┐
│ [ Inventurliste    | ▾ ] │                           │ Als Datei speichern  │
│ [ Bestellungen     | ▾ ] │                           └──────────────────────┘
└──────────────────────────┘    Seite „Bestellungen“:  [ Alle als PDF    | ▾ ]
                                Folienansicht:         [ Bestand als PDF | ▾ ]

Klick ──► PDF wird erstellt, Knöpfe gesperrt ──► neuer Tab mit dem PDF
                    │                                  │ Tab blockiert
                    └ Fehler: Einblendung, kein Tab    └ Datei speichern und Hinweis
```

## Anforderungen

### Knöpfe

- **R1:** „Bestandsliste“ und „Inventurliste“ sind nur aktiv, wenn es mindestens eine Folie gibt, „Bestellungen“ nur, wenn mindestens eine Bestellung offen ist. „Alle als PDF“ erscheint nur, wenn mindestens eine Bestellung offen ist, „Bestand als PDF“ nur, wenn die Folienansicht Folien zeigt. Die Zahl der offenen Bestellungen aktualisiert sich ohne Neuladen; solange sie nicht vorliegt, steht dort „0“.
- **R2:** Während ein PDF erstellt wird, sind alle Knöpfe für PDFs in diesem Browser gesperrt. Danach sind sie wieder nutzbar, auch nach einem Fehler.

### Folienlisten

- **R3:** Die Bestandsliste enthält alle Folien mit den Spalten „Name“, „Anzahl“ und „Benötigt“. Die Inventurliste hat zusätzlich die leere Spalte „Gezählt“ mit Platz zum Schreiben.
- **R4:** Jede Kategorie ist ein eigener Abschnitt mit Überschrift. Kategorien und Folien sind wie in der [Folienansicht](foil-viewer.md) sortiert. Ohne benötigte Menge steht dort „–“, eine benötigte Menge 0 erscheint als „0“.
- **R5:** Die Überschrift heißt „Folienbestand“ oder „Inventurliste“ und nennt Datum und Uhrzeit der Erstellung. Am Ende steht die Gesamtzahl der Rollen, zum Beispiel „Gesamt: 7 Rollen“ oder „Gesamt: 1 Rolle“.

### Bestellungen

- **R6:** Eine Bestellung hat die Überschrift „Bestellung vom“ mit Datum und Uhrzeit der Bestellung, je Kategorie einen Abschnitt mit den Spalten „Name“ und „Menge“ und am Ende die Gesamtzahl der Rollen. Die Sortierung entspricht R4.
- **R7:** Im PDF mit allen Bestellungen beginnt jede auf einer neuen Seite. Die neueste steht zuerst.

### Datei

- **R8:** Das Format ist A4 hoch. Die Spaltenköpfe wiederholen sich auf Folgeseiten, die Fußzeile nennt „Seite x von y“. Im PDF mit allen Bestellungen zählt sie über die ganze Datei. Lange Namen brechen um und werden nicht abgeschnitten.
- **R9:** Die Dateien heißen `Folienbestand-JJJJ-MM-TT.pdf`, `Inventurliste-JJJJ-MM-TT.pdf`, `Bestellungen-JJJJ-MM-TT.pdf` (Tag der Erstellung) und `Bestellung-JJJJ-MM-TT-HHmm.pdf` (Zeitpunkt der Bestellung).
- **R10:** Datum und Uhrzeit sind die Ortszeit des Servers. Zahlen, Daten und Texte sind immer deutsch formatiert, unabhängig von der Sprache des Browsers.
- **R11:** Alle Zahlen einer Datei stammen aus demselben Stand. Das Erstellen ändert keine Daten.
- **R12:** Das Erstellen funktioniert auf einem Server mit Windows oder Linux, ohne dass dort Schriften installiert sind. Die PDFs sehen überall gleich aus.

### Anzeige im Browser

- **R13 (approved):** Jeder PDF-Knopf ist geteilt: Der Knopf zeigt das PDF in einem neuen Tab, der Pfeil daneben öffnet ein Menü mit „Als Datei speichern“. Die Beschriftungen bleiben, auch R1 gilt weiter. Beide Teile lassen sich mit der Tastatur bedienen und haben für Vorleseprogramme eigene Namen. Die Karte im Dashboard heißt „PDF“ statt „PDF-Download“.
- **R14 (approved):** R2 gilt für beide Teile aller PDF-Knöpfe, beim Anzeigen wie beim Speichern.
- **R15 (approved):** Der neue Tab öffnet sich erst, wenn der Server das PDF ohne Fehler erstellt hat. Bei einem Fehler erscheint eine Einblendung, und es öffnet sich kein Tab. CelloManager bleibt im bisherigen Tab unverändert geöffnet.
- **R16 (approved):** Blockiert der Browser den neuen Tab, wird das PDF als Datei gespeichert. Dazu erscheint der Hinweis „Der Browser hat den neuen Tab blockiert. Das PDF wurde stattdessen als Datei gespeichert.“
- **R17 (approved):** Wird das PDF aus der Anzeige gespeichert, schlägt der Browser den Dateinamen nach R9 vor.
- **R18 (approved):** Der Tab zeigt den Stand, den der Server beim Öffnen hat. Neu laden zeigt den dann aktuellen Stand. Gibt es für das PDF keine Daten mehr oder schlägt das Erstellen fehl, steht im Tab ein verständlicher deutscher Text statt eines PDFs.
- **R19 (approved):** Anzeigen und Speichern funktionieren über einfaches HTTP von anderen Computern und auch beim ersten Besuch, solange die Oberfläche noch auf dem Server läuft.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Die Bestellung wurde inzwischen abgeschlossen | Einblendung „Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.“, keine Datei |
| Es gibt keine Folien mehr | Einblendung „Es gibt keine Folien.“, keine Datei |
| Es gibt keine offenen Bestellungen mehr | Einblendung „Es gibt keine offenen Bestellungen.“, keine Datei |
| Der Server ist nicht erreichbar oder das Erstellen schlägt fehl | Einblendung mit dem Fehler, ein neuer Versuch ist möglich |
| Mehrere Browser erstellen gleichzeitig PDFs | Jeder erhält seine vollständige Datei |
| Zwei Bestellungen aus derselben Minute | Die Dateinamen sind gleich; der Browser benennt die zweite Datei um |
| (approved) Das Erstellen dauert länger als etwa 5 Sekunden | Der Browser blockiert den neuen Tab meist; es gilt R16 |
| (approved) Der Browser zeigt keine PDFs an, zum Beispiel auf manchen Handys und Tablets | Der Browser lädt die Datei herunter, mit dem Namen nach R9 |
| (approved) Die angezeigte Bestellung wird abgeschlossen | Die Anzeige bleibt; nach dem Neuladen steht dort „Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.“ |
| (approved) Beim Neuladen ist der Server nicht erreichbar | Der Browser zeigt seine eigene Fehlerseite |

## Daten

Übertragen werden nur Dateiname und Inhalt des PDFs. Der Server speichert keine Datei.

## Abgrenzung

Keine abgeschlossenen Bestellungen (sie werden gelöscht, siehe [Bestellungen](orders.md)), keine Preise, kein Drucken aus dem Programm, kein einstellbares Layout, kein Einlesen ausgefüllter Inventurlisten und kein Anhang an der [Bestell-E-Mail](order-mail.md).

## Entscheidungen

- Gewählt: zwei Folienlisten. Verworfen: eine Liste, die immer eine Spalte zum Eintragen hat. Grund: Zum Ablegen und Weitergeben stört die leere Spalte.
- Gewählt: eigene Karte im Dashboard. Verworfen: Knöpfe auf der Folienkarte. Grund: Alle Downloads stehen an einer Stelle, und die Folienkarte bleibt übersichtlich.
- Gewählt: Der Server erstellt das PDF. Verworfen: Erstellen im Browser. Grund: Es würde den ersten Aufruf vergrößern, und im Browser fehlen die Schriften.
- Gewählt: Die Oberfläche fordert die Datei an und speichert sie. Verworfen: ein einfacher Link auf die Datei. Grund: Ein Fehler erschiene sonst als kaputter Download statt als verständliche Meldung.
- Gewählt: PDFsharp/MigraDoc. Verworfen: QuestPDF. Grund: QuestPDF ist nur unter Bedingungen kostenlos, die vom Umsatz und der Art des Betriebs abhängen.
- Gewählt: PDFsharp/MigraDoc 6.2.4 (MIT). Verworfen: Version 6.5. Grund: Sie benötigt das Paket `empira.License`, dessen Lizenztext keine Erlaubnis zur Weitergabe enthält.
- Gewählt: Die Schrift Liberation Sans ist im Programm enthalten. Verworfen: Schriften des Servers. Grund: Unter Linux fehlt Arial meist, dann ließe sich kein PDF erstellen. Liberation Sans hat dieselben Zeichenbreiten wie Arial und darf unter der SIL Open Font License 1.1 weitergegeben werden.
- (approved) Gewählt: geteilter Knopf, der anzeigt und im Menü das Speichern anbietet. Verworfen: Speichern als Hauptaktion; zwei Knöpfe je PDF. Grund: Die Anzeige ist der häufigere Wunsch, und aus ihr lässt sich auch speichern und drucken. Zwei Knöpfe je PDF würden Karten und Kopfzeilen überladen.
- (approved) Gewählt: Der Tab öffnet sich erst nach dem Erstellen. Verworfen: sofort einen leeren Tab öffnen und später füllen. Grund: Nach einem Fehler oder Verbindungsabbruch bliebe ein leerer Tab stehen. In Chrome und Edge klappte das Öffnen im Versuch noch 4 Sekunden nach dem Klick.
- (approved) Gewählt: Der Tab zeigt eine Adresse des Servers, die nur liest. Verworfen: eine Adresse im Speicher des Browsers (Blob). Grund: Beim Speichern aus der Anzeige ginge der Dateiname verloren, und Neuladen wäre nicht möglich. Dafür erstellt der Server das PDF beim Anzeigen zweimal.

## Offene Fragen

Keine
