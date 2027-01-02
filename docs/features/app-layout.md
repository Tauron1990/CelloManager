# Oberfläche, Dashboard und Optionen

**Status:** implemented

## Ziel

Alle Funktionen sind von jeder Seite aus erreichbar, und die Startseite zeigt die wichtigsten Kennzahlen.

## Verhalten

Jede Seite hat denselben Rahmen: oben die Kopfzeile, links das Menü, daneben der Inhalt. Das Menü lässt sich über den Button in der Kopfzeile schließen und öffnen.

| Menüpunkt | Adresse | Beschreibung |
| --- | --- | --- |
| Dashboard | Startseite | dieses Dokument |
| Aufträge | `jobs` | [Aufträge](jobs.md) |
| Cello Manager: Folien | `cellomanager` | [Folienansicht](foil-viewer.md) |
| Cello Manager: Editor | `editor` | [Folien-Editor](foil-editor.md), [Preise](foil-prices.md), [Import und Export](data-transfer.md) |
| Cello Manager: Bestellungen | `Orders` | [Bestellungen](orders.md) |
| E-Mails | `emails` | [E-Mail-Vorlagen](email-templates.md) |
| Melden | – | öffnet ein Formular über der Seite, siehe [Rückmeldungen](feedback.md) |
| Rückmeldungen | `feedback` | [Rückmeldungen](feedback.md) |
| Optionen | `options` | dieses Dokument |

Das Dashboard zeigt eine Karte mit der Anzahl der Folien und ihrem Gesamtwert. „Anzeigen“ führt zur Folienansicht, der Button mit den drei Punkten zum Tab „Cello Manager“ der Optionen. Eine zweite Karte bietet Listen und Bestellungen als PDF an, siehe [PDF-Download](pdf-download.md).

## Anforderungen

### Rahmen

- **R1:** Die Kopfzeile zeigt links „Cello Manager“, den Titel der Seite und den [Gesamtwert](foil-prices.md), rechts „By Dr. Pixel“. In Fenstern unter 720 Pixel Breite stehen dort nur der Titel der Seite und darunter der Gesamtwert.
- **R2:** Beim Öffnen ist das Menü offen. In schmalen Fenstern liegt es über dem Inhalt.
- **R3:** „Optionen“ ist der letzte Menüpunkt und gehört zu keiner Gruppe.
- **R4:** Tabs stehen immer zentriert.
- **R5:** Fehler und Warnungen erscheinen 15 Sekunden als Einblendung und werden unter [Meldungen](message-log.md) gesammelt.
- **R6:** Texte, Zahlen, Zeiten und Sortierung sind immer deutsch, unabhängig von der Sprache des Browsers und des Servers. Nur Zahlen- und Datumsfelder stellt der Browser während der Eingabe selbst dar. Solange die Oberfläche auf dem Server läuft, gelten dessen Uhrzeit und Zeitzone; siehe [Serverbetrieb](server-operation.md), R16.
- **R7:** Bis die Oberfläche bereit ist, bedeckt eine Ladeanzeige die Seite. Lädt der Browser dafür die Programmdateien, zeigt ihr Balken den Fortschritt.

### Dashboard

- **R8:** „Anzahl Folien“ zählt die angelegten Folien, nicht die Rollen. „Wert“ ist der Gesamtwert.
- **R9:** Beide Werte aktualisieren sich ohne Neuladen. Solange ein Wert nicht vorliegt, steht dort „–“.

### Optionen

- **R10:** Die Tabs sind in dieser Reihenfolge direkt erreichbar:

  | Tab | Adresse | Inhalt |
  | --- | --- | --- |
  | Allgemein | `options/general` | „Über CelloManager“: Lizenz, Gewährleistungsausschluss und Link zum Quellcode |
  | Cello Manager | `options/cellomanager` | [Bestellstufen](orders.md#bestellstufen), [Zeit für Rücknahmen](stock-history.md#zeit-für-rücknahmen-einstellen), [Bestell-E-Mail](order-mail.md), [Frist für Rückmeldungen](feedback.md#aufbewahrung), [Frist für Aufträge](jobs.md#aufbewahrung), [Weiterverarbeitung](jobs.md#weiterverarbeitung), [Verbrauch der Aufträge](jobs.md#verbrauch) |
  | Theme | `options/theme` | [Theme-Auswahl](theme-selection.md) |
  | HTTPS | `options/https` | [Verschlüsselter Zugriff](https.md) |
  | Aktualisierung | `options/update` | [Automatische Aktualisierung](auto-update.md) |
  | Meldungen | `options/messages` | [Meldungen](message-log.md) |

- **R11:** Ohne Angabe oder mit unbekanntem Namen öffnet sich „Allgemein“. Groß- und Kleinschreibung ist unerheblich.
- **R12:** Ein Tabwechsel passt die Adresse an, ohne einen Eintrag im Browserverlauf anzulegen. Ungespeicherte Eingaben in den anderen Tabs bleiben erhalten.
- **R13:** Vor „Aktualisierung“ steht der Tab „HTTPS“ (`options/https`); siehe [Verschlüsselter Zugriff](https.md).

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Die Adresse gibt es nicht | Seite „Nichts gefunden“ im normalen Rahmen |
| Ein unerwarteter Fehler beendet die Oberfläche | Leiste am unteren Rand mit „Neu laden“ |
| Die Seite wird gewechselt | Ungespeicherte Eingaben gehen ohne Rückfrage verloren |
| Sehr schmales Fenster (etwa 400 Pixel) | „By Dr. Pixel“ kann aus dem sichtbaren Bereich fallen |

## Abgrenzung

Keine Anmeldung und keine Benutzerrollen, keine Übersetzungen, kein anpassbares Dashboard und keine Verläufe oder Diagramme. Als App installieren lässt sich die Anwendung am Server-PC über `localhost`, an anderen PCs nur mit [HTTPS](https.md) und einem Zertifikat, dem der PC vertraut.

## Offene Fragen

Keine
