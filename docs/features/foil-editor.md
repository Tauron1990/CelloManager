# Folien-Editor

**Status:** implemented

## Ziel

Folien lassen sich anlegen, ändern und löschen, ohne dass dabei Buchungen anderer Benutzer verloren gehen.

## Verhalten

Der Tab „Folien“ des Editors (`editor`) zeigt links alle Folien, nach Kategorien gruppiert und zunächst eingeklappt. Ein Klick auf eine Folie öffnet rechts das Formular mit Name, Kategorie, Anzahl und benötigter Menge. „Neue Folie“ öffnet es leer mit der Anzahl 0.

„Speichern“ übernimmt die Eingaben und schließt das Formular, „Abbrechen“ verwirft sie. „Löschen“ fragt vorher nach. Ohne Folien steht in der Liste ein Hinweis; „Neue Folie“ bleibt nutzbar.

Die übrigen Tabs beschreiben [Preise und Gesamtwert](foil-prices.md) sowie [Import und Export](data-transfer.md).

## Anforderungen

### Liste

- **R1:** Kategorien und Folien sind wie in der [Folienansicht](foil-viewer.md) sortiert. Die Liste folgt Änderungen aus anderen Browsern.
- **R2:** Mehrere Kategorien können gleichzeitig aufgeklappt sein. Nach dem Anlegen einer Folie ist ihre Kategorie aufgeklappt.

### Eingaben

- **R3:** Der Name ist Pflicht und beginnt mit einer Ziffer. Erlaubt sind Buchstaben, Ziffern, Komma und Leerzeichen; andere Zeichen werden beim Speichern stillschweigend entfernt.
- **R4:** Die Kategorie ist Pflicht. Erlaubt sind nur Buchstaben und Ziffern; andere Zeichen, auch Leerzeichen, werden stillschweigend entfernt.
- **R5:** Die Anzahl ist Pflicht, eine ganze Zahl von 0 bis 32766. Die benötigte Menge hat denselben Bereich und darf leer sein; leer und 0 bedeuten „nicht gesetzt“.
- **R6:** „Speichern“ ist gesperrt, solange eine Eingabe ungültig ist. Ungültige Eingaben werden am Feld erklärt, leere Pflichtfelder nicht.
- **R7:** Name und Kategorie zusammen sind eindeutig. Groß- und Kleinschreibung wird unterschieden. Eine Dopplung wird gemeldet, es wird nichts gespeichert und die Eingaben bleiben erhalten.

### Speichern und Löschen

- **R8:** Beim Ändern bucht der Server nur die Differenz zwischen der Anzahl beim Öffnen des Formulars und der eingegebenen Anzahl. Beispiel: Geöffnet mit 2, inzwischen sind es 3, gespeichert wird 7: Der Bestand ist danach 8. Das Ergebnis liegt immer zwischen 0 und 32766.
- **R9:** Bei der benötigten Menge gilt die letzte Eingabe.
- **R10:** Änderungen aus anderen Browsern überschreiben die Eingaben im offenen Formular nicht.
- **R11:** Umbenennen und Wechseln der Kategorie übernehmen den Bestand. Offene Bestellungen und alle [Aufträge](jobs.md), auch erledigte Teile, folgen dem neuen Namen und der neuen Kategorie; Folie, Bestellungen und Aufträge werden nur gemeinsam geändert.
- **R12:** Gelöscht wird erst nach einer Rückfrage. Sie nennt Name und Kategorie der gespeicherten Folie, nicht die geänderten Eingaben. Löschen ist endgültig.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Die Folie wurde inzwischen gelöscht | Speichern meldet das und legt sie nicht wieder an; die Eingaben bleiben erhalten |
| Die zu löschende Folie ist schon gelöscht | Meldung „Die Änderung wurde nicht übernommen.“ |
| Der Server ist nicht erreichbar | Einblendung; die Eingaben bleiben für einen neuen Versuch erhalten |
| Die Antwort kommt erst, wenn schon ein anderes Formular offen ist | Sie verändert das neue Formular nicht |
| Eine Folie erhält einen Namen, der in derselben offenen Bestellung schon vorkommt (nur möglich, wenn die andere Folie gelöscht wurde) | Die Bestellung führt beide als eine Position mit der Summe der Mengen |
| Eine Folie mit offener Bestellung wird gelöscht | Die Bestellung bleibt; die Lieferung legt die Folie wieder an |
| Eine Folie, die ein [Auftrag](jobs.md) braucht, wird gelöscht | Das Teil behält den Namen und wird, solange es offen ist, mit „gibt es nicht mehr“ markiert |
| Die letzte Folie einer Kategorie wird gelöscht | Die Kategorie verschwindet; ihr Preis bleibt gespeichert |

## Daten

Gespeichert werden Name, Kategorie, Anzahl und benötigte Menge. Kategorien werden nicht eigens verwaltet, sie ergeben sich aus den Folien.

## Abgrenzung

Kein Umbenennen oder Löschen ganzer Kategorien, keine Mehrfachauswahl, kein Rückgängigmachen und keine Lieferantendaten je Folie.

## Entscheidungen

- Gewählt: eine Seite mit Tabs. Verworfen: getrennte Seiten für Folien und Preise.
- Gewählt: Differenz buchen (R8). Verworfen: das Speichern bei zwischenzeitlichen Änderungen ablehnen; ebenso die eingegebene Anzahl direkt übernehmen. Grund: Buchungen anderer Benutzer bleiben erhalten, ohne dass die Eingabe wiederholt werden muss.

## Offene Fragen

Keine
