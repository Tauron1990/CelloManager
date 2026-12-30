# Changelog

Die Änderungen bis Version 1.7 stehen in den [GitHub-Releases](https://github.com/Tauron1990/CelloManager/releases).

## [Unveröffentlicht]

## [2.1.0] - 2026-12-31

### Neu

- `CelloManager starten.cmd` startet den Server per Doppelklick und zeigt die Adressen für diesen PC und für andere Rechner. Administratorrechte sind dafür nicht nötig.
- Die Anleitung `LIESMICH.txt` liegt dem ZIP bei. Sie beschreibt Installation, automatischen Start, Firewall-Freigabe, Datensicherung und Aktualisierung.

### Behoben

- Das Dashboard zeigt „–“ statt „-1 €“, solange kein Gesamtwert vorliegt, und gibt den Wert mit zwei Nachkommastellen an.
- Das Dashboard zeigt „–“ statt „[UNINITIALIZED]“, solange die Anzahl der Folien nicht vorliegt.

## [2.0.0] - 2026-12-30

### Wichtige Änderungen

- Eine Web-App ersetzt das Desktop-Programm. Sie wird im Browser bedient.
- Zum Starten das ZIP entpacken und `CelloManager.UI.Hosting.exe` direkt im entpackten Ordner ausführen.
- Für den Zugriff von anderen Rechnern muss das Programm mit `--urls=http://0.0.0.0:5000` gestartet werden.
- Wird die Anwendung unter einem anderen Namen als dem Rechnernamen oder der IP-Adresse aufgerufen, muss dieser Name in der Einstellung `TrustedHosts` eingetragen werden.
- Vorhandene Daten in `%APPDATA%\Tauron\CelloManager` werden weiterverwendet. Bitte vorher eine Sicherung anlegen.
- Dateien lassen sich über ihren Pfad standardmäßig nur noch aus `Dokumente\CelloManager\Import` importieren.
- Ältere Versionen können das neue Exportformat nicht lesen.

### Neu

- Dashboard als Startseite.
- Folienkarten je Kategorie, mit denen sich Rollen einzeln buchen lassen.
- Editor für Folien und Preise.
- Bestellseite mit Prüfung des Lieferscheins.
- Bestell-E-Mail an den Lieferanten.
- Import und Export einschließlich der Preise.
- Auswahl des Themes.
- Liste der Meldungen.
- Änderungen erscheinen sofort in allen geöffneten Browsern.

### Verbessert

- Importe werden vollständig geprüft, bevor etwas gespeichert wird.
- Anfragen von fremden Webseiten werden abgewiesen.
- Unterbrochene Verbindungen werden automatisch wiederhergestellt.

### Behoben

- Gleichzeitige Buchungen überschreiben sich nicht mehr.
- Gleichzeitige Bestellungen erzeugen keine doppelten Einträge mehr.
