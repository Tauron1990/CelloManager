# Bestellungen

**Status:** implemented

## Ziel

Fehlende Rollen werden mit einem Klick bestellt, ohne den Bedarf von Hand auszurechnen. Bei der Lieferung wird genau das eingebucht, was wirklich angekommen ist.

## Verhalten

1. „Bestellen“ auf der Seite „Folien“ legt eine Bestellung über alle fehlenden Rollen an. Eine Rückfrage gibt es nicht; das Ergebnis erscheint als Einblendung.
2. Die Seite „Bestellungen“ (`Orders`) zeigt jede offene Bestellung als Karte mit Datum, Gesamtzahl der Rollen und den Folien je Kategorie. Ohne offene Bestellungen steht dort ein Hinweis.
3. „Abschließen“ öffnet den Dialog „Lieferschein prüfen“. Er enthält je Folie ein Feld, vorbelegt mit der bestellten Menge. Abweichungen vom Lieferschein werden dort korrigiert.
4. „Lieferung buchen“ erhöht den Bestand um die gelieferten Mengen und entfernt die Bestellung. „Abbrechen“ bucht nichts und verwirft die Eingaben.

Der Button „E-Mail“ auf der Karte ist in [Bestell-E-Mail](order-mail.md) beschrieben.

## Anforderungen

### Bestellen

- **R1:** Für jede Folie zählt der Bestand zuzüglich aller offenen Bestellungen. Bestellt wird erst, wenn davon genug fehlt:

  | Benötigte Menge | Bestellt wird ab |
  | --- | --- |
  | nicht gesetzt oder 0 | nie |
  | 1 bis 2 | 1 fehlenden Rolle |
  | 3 bis 6 | 2 fehlenden Rollen |
  | 7 bis 9 | 3 fehlenden Rollen |
  | ab 10 | 5 fehlenden Rollen |

- **R2:** Bestellt wird immer bis zur vollen benötigten Menge.
- **R3:** „Bestellen“ ist nur aktiv, wenn nach R1 mindestens eine Folie zu bestellen ist. Alle Browser sehen denselben Zustand.
- **R4:** Derselbe Bedarf wird nur einmal bestellt, auch bei einem Doppelklick oder wenn mehrere Browser gleichzeitig bestellen. Steigt der Bedarf danach, enthält die nächste Bestellung nur die Differenz.

### Anzeigen

- **R5:** Die neueste Bestellung steht zuerst. Der Titel nennt Datum und Uhrzeit in der Ortszeit des Browsers.
- **R6:** Kategorien und Folien sind wie in der [Folienansicht](foil-viewer.md) sortiert.
- **R7:** Neue und abgeschlossene Bestellungen erscheinen in allen Browsern ohne Neuladen.

### Lieferung buchen

- **R8:** Jede Menge ist Pflicht und eine ganze Zahl von 0 bis 32766; 0 bedeutet „nicht geliefert“. Solange eine Menge ungültig ist, ist das Buchen gesperrt.
- **R9:** Eine Abweichung wird am Feld angezeigt und darunter zusammengefasst. Der Button heißt dann „Mit Abweichungen buchen“. Eine zweite Rückfrage gibt es nicht.
- **R10:** Gebucht werden die gelieferten Mengen. Danach ist die Bestellung abgeschlossen, auch wenn etwas fehlt; fehlende Rollen können nach R1 erneut bestellt werden.
- **R11:** Buchung und Abschluss gelingen nur gemeinsam. Eine Bestellung wird höchstens einmal gebucht.
- **R12:** Eine gelieferte Folie, die es nicht mehr gibt, wird mit der gelieferten Menge und ohne benötigte Menge neu angelegt. Bei Menge 0 geschieht das nicht.
- **R13:** Wird eine Folie umbenannt oder in eine andere Kategorie verschoben, ändern sich alle offenen Bestellungen mit. Der Bedarf gilt weiter als bestellt, und die Lieferung wird auf die umbenannte Folie gebucht.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Es gibt nichts mehr zu bestellen, weil ein anderer Browser schneller war | Einblendung „Es gibt nichts zu bestellen.“ |
| Das Anlegen schlägt fehl | Einblendung; es entsteht keine Bestellung, ein neuer Versuch ist möglich |
| Die Bestellung wurde inzwischen in einem anderen Browser abgeschlossen | Meldung im Dialog, es wird nichts gebucht |
| Das Buchen schlägt fehl | Einblendung; Bestellung, Dialog und Eingaben bleiben für einen neuen Versuch erhalten |
| Die Antwort kommt erst, wenn schon der Dialog einer anderen Bestellung offen ist | Dieser Dialog bleibt offen |
| Eine Lieferung hebt den Bestand über 32766 | Bekannter Fehler: Der Bestand wird auf 32767 begrenzt. Dieser Wert gilt sonst als ungültig, die Folie lässt sich danach weder buchen noch löschen |
| Eine bestellte Folie wird umbenannt, während der Dialog offen ist | Beim Buchen erscheint eine Meldung im Dialog, es wird nichts gebucht. Nach „Abbrechen“ und erneutem „Abschließen“ zeigt er den neuen Namen |
| Eine Bestell-E-Mail wurde vor dem Umbenennen verschickt | Sie enthält den alten Namen; die Bestellung zeigt nur noch den neuen |

## Daten

Eine offene Bestellung speichert Zeitpunkt sowie Name, Kategorie und Menge jeder Folie. Mit dem Abschluss wird sie gelöscht; ein Archiv und die Abweichungen werden nicht gespeichert.

## Abgrenzung

Kein Ändern oder Stornieren von Bestellungen, keine Auswahl der Mengen beim Bestellen, keine Teillieferungen mit offenem Rest, kein Buchen nicht bestellter Folien (das geschieht in der Folienansicht oder im Editor), kein Einlesen von Lieferscheinen und keine Unterscheidung mehrerer Lieferanten.

## Entscheidungen

- Gewählt: vorbelegte Mengen, die korrigiert werden; danach ist die Bestellung geschlossen. Verworfen: ein offener Rest. Grund: Fehlende Rollen erfasst die nächste Bestellung.
- Gewählt: Bestellen ohne Rückfrage. Grund: Der Server berechnet die Mengen und verhindert Dopplungen.

## Offene Fragen

Keine
