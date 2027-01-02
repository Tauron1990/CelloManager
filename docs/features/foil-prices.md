# Preise und Gesamtwert

**Status:** implemented

## Ziel

Der Wert des gesamten Folienbestands ist jederzeit sichtbar. Dafür werden Preis und Rollenlänge einmal je Kategorie hinterlegt.

## Verhalten

Im Tab „Preise“ des Editors (`editor`) wird eine Kategorie gewählt. Danach erscheinen ihr Preis (€/m²) und ihre Länge (m); ohne gespeicherten Preis sind beide Felder leer. „Speichern“ übernimmt die Werte und bestätigt das im Tab. Ohne Folien steht dort ein Hinweis, dass zuerst eine Folie angelegt werden muss.

Aus der Länge berechnet die Auftragsliste außerdem den [Verbrauch in Rollen](jobs.md#verbrauch); der Preis spielt dafür keine Rolle.

Der Gesamtwert steht auf jeder Seite in der Kopfzeile und als „Wert“ auf dem [Dashboard](app-layout.md). Er folgt jeder Änderung von Bestand und Preisen ohne Neuladen.

## Anforderungen

### Preise

- **R1:** Preis und Länge gelten für alle Folien einer Kategorie.
- **R2:** Zur Wahl stehen die Kategorien, zu denen es Folien gibt, nach Namen sortiert.
- **R3:** Der Preis ist Pflicht, mindestens 0 und kleiner als 2147483647. Die Länge ist Pflicht, größer als 0 und kleiner als 32767. Nachkommastellen sind erlaubt.
- **R4:** „Speichern“ ist gesperrt, solange keine Kategorie gewählt ist, die Werte laden oder eine Eingabe ungültig ist.
- **R5:** Beim schnellen Wechsel der Kategorie erscheinen nur die Werte der zuletzt gewählten.
- **R6:** Nach einem Import werden die Werte der gewählten Kategorie neu geladen.

### Gesamtwert

- **R7:** Der Wert einer Folie ist `Breite in cm / 100 × Länge in m × Anzahl × Preis je m²`. Der Gesamtwert ist die Summe über alle Folien.
- **R8:** Die Breite ist die Zahl am Anfang des Namens, mit Komma als Dezimaltrennzeichen: `50 matt` ist 50 cm breit, `12,5` ist 12,5 cm breit.
- **R9:** Folien ohne Preis, mit Preis 0 oder ohne erkennbare Breite zählen als 0. Darauf weist die Anwendung nicht hin.
- **R10:** Der Wert wird mit zwei Nachkommastellen und „€“ im Zahlenformat des Browsers angezeigt.
- **R11:** Solange kein Gesamtwert vorliegt, zum Beispiel weil noch kein Preis gespeichert ist, zeigt die Kopfzeile nichts und das Dashboard „–“.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Der Name enthält hinter der Breite weitere Ziffern, zum Beispiel `50 matt 20` | Die Breite wird nicht erkannt; die Folie zählt als 0 und wird nach dem Namen statt nach der Breite sortiert |
| Ein anderer Browser ändert denselben Preis | Der Gesamtwert folgt; die Felder zeigen weiter den alten Preis, bis die Kategorie neu gewählt wird. Es gilt der letzte Speichervorgang |
| Das Laden eines Preises schlägt fehl | Einblendung; die Felder sind leer, andere Kategorien lassen sich weiter laden |
| Das Speichern schlägt fehl | Einblendung; die Eingaben bleiben für einen neuen Versuch erhalten |
| Ein Import enthielt einen nicht gesetzten Preis oder eine nicht gesetzte Länge | Das Feld zeigt -1 mit einem Fehlerhinweis; die Folien zählen als 0 |

## Daten

Gespeichert werden Preis und Länge je Kategorie. Der Gesamtwert wird auf dem Server berechnet und nicht gespeichert.

## Abgrenzung

Keine Preise je Folie, kein Löschen von Preisen (Preis 0 nimmt die Kategorie aus dem Gesamtwert), kein Preisverlauf, keine Teilsummen je Kategorie, keine Preise in Bestellungen und keine Anzeige von Preisen für Kategorien ohne Folien.

## Entscheidungen

- Gewählt: Speichern über einen Button. Verworfen: automatisches Speichern kurz nach der Eingabe wie im früheren Desktop-Programm.
- Gewählt: Folien ohne Preis zählen ohne Hinweis als 0.

## Offene Fragen

Keine
