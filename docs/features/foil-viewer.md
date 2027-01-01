# Folienansicht

**Status:** implemented

## Ziel

Wer Folie entnimmt oder einlagert, sieht den Bestand auf einen Blick und bucht einzelne Rollen mit einem Klick.

## Verhalten

Die Seite „Folien“ (`cellomanager`) zeigt je Kategorie einen Tab und darin eine Karte je Folie. Die Karte nennt Name, Anzahl und benötigte Menge. Mit „−“ und „+“ wird eine Rolle entfernt oder hinzugefügt; der neue Bestand erscheint sofort auf der Karte, eine Erfolgsmeldung gibt es nicht. Neben den Tabs steht der Button „Bestellen“, siehe [Bestellungen](orders.md), und der Button „Bestand als PDF“, siehe [PDF-Download](pdf-download.md). „Bestand korrigieren“ daneben bucht gezählte Mengen, und „Rückgabe“ auf der Karte bucht eine nicht gebrauchte Rolle zurück, siehe [Bestandsverlauf und Korrekturen](stock-history.md).

Ohne Folien steht dort „Keine Folien vorhanden“ mit einem Button zum Editor.

## Anforderungen

- **R1:** Jede Kategorie mit mindestens einer Folie hat einen Tab. Die Tabs sind nach Namen sortiert.
- **R2:** Angezeigt werden nur die Folien der gewählten Kategorie. Sie sind nach der Zahl am Anfang des Namens absteigend sortiert (70 vor 50), Folien ohne erkennbare Zahl nach dem Namen.
- **R3:** Eine Karte zeigt den Namen, „Anzahl“ und „Benötigt“. Ohne benötigte Menge steht dort „–“.
- **R4:** Ein Klick bucht genau eine Rolle. Der Server rechnet mit dem aktuellen Bestand und nicht mit dem angezeigten; gleichzeitige Buchungen gehen deshalb nicht verloren.
- **R5:** „−“ ist bei 0 gesperrt, „+“ ab 1000. Der Server prüft dieselben Grenzen.
- **R6:** Import, Editor und Lieferung dürfen 1000 überschreiten. Ein höherer Bestand bleibt erhalten, nur „+“ ist dann gesperrt.
- **R7:** Während einer Buchung ist der jeweilige Button gesperrt.
- **R8:** Änderungen aus anderen Browsern erscheinen ohne Neuladen. Die gewählte Kategorie bleibt dabei erhalten.
- **R9:** Neben „Bestellen“ und „Bestand als PDF“ öffnet „Bestand korrigieren“ die gleichnamige Seite, siehe [Bestandsverlauf und Korrekturen](stock-history.md). Jede Buchung wird dort aufgezeichnet.
- **R10:** Jede Karte hat zusätzlich den Button „Rückgabe“ für eine entnommene, aber nicht gebrauchte Rolle, siehe [Rückgabe buchen](stock-history.md#rückgabe-buchen).

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Die Buchung schlägt fehl | Einblendung mit dem Fehler, der Bestand bleibt; ein neuer Klick ist möglich |
| Die Folie wurde inzwischen gelöscht | Es wird nichts gebucht und nichts gemeldet; die Karte verschwindet mit der Aktualisierung |
| Ein anderer Browser hat die Grenze gerade erreicht | Es wird nichts gebucht und nichts gemeldet; die Karte zeigt den aktuellen Bestand |
| Die gewählte Kategorie verschwindet | Ein anderer Tab wird gezeigt |
| Die Verbindung wird wiederhergestellt | Die gewählte Kategorie bleibt gewählt |
| Die Daten sind noch nicht geladen | Es erscheint derselbe Hinweis wie ohne Folien |

## Daten

Geändert wird nur die Anzahl der Folie. Einzelne Buchungen werden nicht aufgezeichnet.

## Abgrenzung

Kein Anlegen, Ändern oder Löschen von Folien (siehe [Folien-Editor](foil-editor.md)), kein Buchen mehrerer Rollen auf einmal, kein Verlauf, keine Suche, keine Hervorhebung knapper Bestände und keine eigene Adresse je Kategorie.

## Entscheidungen

- Gewählt: Obergrenze 1000 nur für „+“. Grund: Sie entspricht dem früheren Desktop-Programm, und vorhandene höhere Bestände bleiben erhalten.

## Offene Fragen

Keine
