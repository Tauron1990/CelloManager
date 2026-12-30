# Theme-Auswahl

**Status:** implemented

## Ziel

Jeder Benutzer kann das Aussehen der Anwendung in den Optionen selbst einstellen: das Theme, die Farbpalette und die Helligkeit.

## Verhalten

Der vorletzte Tab der Optionen heißt „Theme“ und ist über `options/theme` direkt erreichbar. Er enthält drei Felder: Theme, Palette und Helligkeit. Jede Auswahl wirkt sofort auf die ganze Anwendung; eine Schaltfläche zum Speichern gibt es nicht. Neben jeder Palette steht ein Farbmuster.

## Anforderungen

- **R1:** Der Tab „Theme“ steht nach „Cello Manager“ und vor „Meldungen“ und hat die Adresse `options/theme`.
- **R2:** Alle registrierten Themes sind wählbar. Eine Änderung wirkt sofort.
- **R3:** Es werden nur die Paletten des aktuellen Themes angeboten, jede mit einem Farbmuster.
- **R4:** Ein Theme-Wechsel behält die Palette, wenn sie auch zum neuen Theme gehört (Material Design 3 und Material Design 3 Expressive teilen sich ihre Paletten). Sonst gilt die Standardpalette des neuen Themes.
- **R5:** Die Helligkeit ist „System“, „Hell“, „Dunkel“ oder „Hoher Kontrast“. „System“ folgt der Einstellung des Betriebssystems.
- **R6:** Die Auswahl gilt je Browser und bleibt nach dem Neuladen erhalten.
- **R7:** Die Felder folgen Änderungen, die außerhalb des Tabs entstehen, auch der Wiederherstellung beim Start.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Eine Änderung schlägt fehl | Die Anwendung meldet den Fehler wie jeden anderen; die Felder zeigen den tatsächlichen Zustand |
| Eine Palette hat keine eigenen Farben für hohen Kontrast | Es gelten ihre dunklen Farben |
| Der Browser kann nichts speichern | Die Auswahl gilt bis zum Neuladen |

## Daten

Theme, Palette und Helligkeit liegen im lokalen Speicher des Browsers. Der Server kennt sie nicht.

## Abgrenzung

Keine eigenen Paletten oder Themes, keine Übertragung der Auswahl auf andere Browser.

## Entscheidungen

- Gewählt: nur passende Paletten je Theme. Verworfen: alle Paletten frei kombinierbar. Grund: Manche Kombinationen wirken unstimmig.

## Offene Fragen

Keine
