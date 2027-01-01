# Import und Export

**Status:** implemented

## Ziel

Der Bestand und die Preise lassen sich als Datei sichern und wieder einlesen, ohne die Schnittstelle des Servers von Hand aufzurufen. Auch Dateien, die bereits auf dem Server liegen, und alte Datenbanken können übernommen werden.

## Verhalten

Der dritte Tab des Folien-Editors (`editor`) heißt „Import / Export“. Oben lädt „Exportieren“ alle Daten als JSON-Datei herunter. Darunter stehen für den Import drei Quellen zur Wahl:

- **Text:** Der Inhalt einer Exportdatei wird eingefügt.
- **Datei:** Eine Datei wird ausgewählt oder in das Feld gezogen.
- **Server:** Ein Explorer zeigt die freigegebenen Importordner des Servers.

„Importieren“ öffnet eine Sicherheitsabfrage. Erst nach der Bestätigung beginnt der Import. Das Ergebnis steht danach im Tab.

## Anforderungen

- **R1:** Der Editor hat die Tabs „Folien“, „Preise“ und „Import / Export“. Beim Wechsel bleiben ungespeicherte Eingaben erhalten.
- **R1 (approved):** Als vierter Tab kommt „Verlauf“ hinzu, siehe [Bestandsverlauf und Korrekturen](stock-history.md).
- **R2:** „Exportieren“ lädt alle Folien und Preise als `CelloManager-JJJJ-MM-TT.json` herunter (Ortsdatum des Browsers).
- **R3:** Die Datei enthält die Felder `Spools` (Liste der Folien) und `Prices` (Liste der Preise mit `Name`, `Price` und `Lenght`). Ein Export lässt sich ohne Änderung wieder importieren.
- **R4:** Das alte Format, eine reine Liste von Folien, wird weiterhin importiert. Groß- und Kleinschreibung der Feldnamen ist unerheblich.
- **R5:** Alle Folien und Preise werden geprüft, bevor etwas gespeichert wird. Ein ungültiger Eintrag verwirft den ganzen Import; die Meldung nennt Art und Nummer des Eintrags.
- **R6:** Ein Import ändert vorhandene Einträge und legt fehlende an. Er löscht nichts.
- **R7:** Als Text wird nur angenommen, was mit `[` oder `{` beginnt. So wird eine Eingabe nie als Pfad auf dem Server verstanden.
- **R8:** Als Datei wird genau eine `.json`-Datei bis 10 MB angenommen.
- **R9:** Der Explorer zeigt zuerst Ordner, dann `.json`- und `.db`-Dateien mit Datum und Größe. Man kann Ordner öffnen, eine Ebene nach oben gehen, aktualisieren und eine Datei auswählen.
- **R10:** Der Explorer zeigt und öffnet nichts außerhalb der freigegebenen Ordner und keine Verknüpfungen im Dateisystem (Links, Junctions). Fehlende und gesperrte Ordner führen zur selben Antwort.
- **R11:** Vor jedem Import nennt ein Dialog die Quelle und weist darauf hin, dass vorhandene Mengen und Preise überschrieben werden und dies nicht rückgängig gemacht werden kann. „Abbrechen“ ändert nichts.
- **R12:** Erfolg und Ablehnung stehen im Tab, unerwartete Fehler erscheinen als Einblendung. Während eines Vorgangs sind die Schaltflächen gesperrt. Nach einem Import zeigt der Preis-Tab den neuen Preis.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Datei ist kein JSON oder enthält keine Datensätze | Meldung im Tab, nichts wird importiert |
| Speichern bricht mittendrin ab | Bereits importierte Einträge bleiben erhalten |
| Importordner fehlt oder wurde inzwischen gelöscht | Der Explorer nennt den Pfad mit einem Hinweis |
| Datei ist größer als 10 MB | Sie wird abgelehnt |
| Ungespeicherter Preis während eines Imports | Der Preis wird neu geladen, die Eingabe entfällt |
| Verbindung zum Server fehlt | Einblendung; die Auswahl bleibt für einen neuen Versuch erhalten |

## Daten

Übertragen werden Name, Kategorie, Menge und Sollmenge der Folien sowie Preis und Länge je Kategorie. Nicht gesetzte Werte stehen als `-1` in der Datei. Der Explorer überträgt vollständige Pfade der freigegebenen Ordner an den Browser.

## Abgrenzung

Keine Bestellungen, kein Schreiben von Dateien auf dem Server, kein Löschen fehlender Einträge, kein Rückgängigmachen und kein Hochladen alter Datenbanken aus dem Browser. Der Importordner wird nicht automatisch angelegt.

## Entscheidungen

- Gewählt: Folien und Preise in einer Datei. Verworfen: nur Folien. Grund: Die Preise sollen mitgesichert werden. Ältere Programmversionen können das neue Format nicht lesen.
- Gewählt: vollständige Pfade im Explorer. Verworfen: nur Namen. Grund: Der Benutzer sieht, wohin Dateien gehören, und der Import nimmt solche Pfade bereits an.
- Gewählt: Sicherheitsabfrage vor jedem Import. Verworfen: sofortiger Import. Grund: Überschriebene Werte lassen sich nicht wiederherstellen.

## Offene Fragen

Keine
