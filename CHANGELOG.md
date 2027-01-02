# Changelog

Die Änderungen bis Version 1.7 stehen in den [GitHub-Releases](https://github.com/Tauron1990/CelloManager/releases).

## [Unveröffentlicht]

### Neu

- Die neue Seite „Aufträge“ ersetzt die Auftragszettel aus Papier. Ein Auftrag hat einen Liefertermin, eine Dringlichkeit und ein oder mehrere Teile mit Folie, Format und Bogenzahl; beim Wechsel in ein Zahlenfeld ist der Wert markiert und lässt sich direkt überschreiben. Die Liste zeigt alle offenen Teile nach Dringlichkeit und Termin; „Erledigt“ hakt ein Teil ab, und fertige Aufträge wechseln in den Tab „Abgeschlossen“. Wird eine Folie umbenannt, ändern sich die Aufträge mit. Der Bestand ändert sich durch Aufträge nicht. Abgeschlossene Aufträge löscht der Server nach einer Frist, die in den Optionen im Tab „Cello Manager“ festgelegt wird (anfangs 24 Monate).
- Zu jedem Teil eines Auftrags lässt sich die Weiterverarbeitung angeben, also was nach dem Kaschieren damit geschieht. Welche Arbeiten zur Wahl stehen, legt eine Liste in den Optionen im Tab „Cello Manager“ fest; sie ist anfangs leer. Die Auftragsliste zeigt die gewählten Arbeiten in einer eigenen Spalte, die kaschierten Seiten stehen dort jetzt unter der Folie.
- Die Auftragsliste zeigt unter der Bogenzahl, wie viel Folie ein Teil ungefähr braucht, in Metern und in Rollen. Die Rollen stehen nur da, wenn im Editor unter „Preise“ eine Länge für die Kategorie gespeichert ist. Ein Zuschlag für Verschnitt lässt sich in den Optionen im Tab „Cello Manager“ einstellen; anfangs beträgt er 0 %.

### Verbessert

- PDFs öffnen sich jetzt in einem neuen Tab des Browsers und lassen sich dort ansehen, drucken und speichern. Der Pfeil neben jedem PDF-Knopf bietet weiterhin „Als Datei speichern“. Blockiert der Browser den neuen Tab, wird das PDF wie bisher als Datei gespeichert. Die Karte auf dem Dashboard heißt jetzt „PDF“.

### Behoben

- Beim schnellen Wechsel zwischen Zahlenfeldern, zum Beispiel unter „Bestand korrigieren“, beim Prüfen einer Lieferung und in den Optionen, springt der Fokus beim ersten Besuch nicht mehr zwischen den Feldern hin und her. Eine getippte Zahl landet dadurch immer im gewählten Feld und ersetzt dort weiterhin den bisherigen Wert.

## [3.2.0] - 2027-01-01

### Neu

- In den Optionen legen im Tab „Cello Manager“ die „Bestellstufen“ fest, ab wie vielen fehlenden Rollen eine Folie je nach benötigter Menge bestellt wird. Sie gelten für alle Folien und Browser; ohne Änderung wird wie bisher bestellt.
- Jede Änderung des Bestands wird erfasst. Der Tab „Verlauf“ im Editor zeigt die Bewegungen mit Filtern; er beginnt mit dem Bestand zum Zeitpunkt der Aktualisierung.
- „Bestand korrigieren“ auf der Seite „Folien“ bucht gezählte Mengen gemeinsam, ohne sie als Verbrauch zu zählen.
- „Rückgabe“ auf der Folienkarte bucht eine nicht gebrauchte Rolle zurück. Ein Klick auf „+“ kurz nach „−“ (oder umgekehrt) nimmt die Buchung zurück; die Zeit dafür wird in den Optionen im Tab „Cello Manager“ festgelegt (anfangs 5 Minuten).
- Die neue Seite „E-Mails“ erstellt E-Mails aus eigenen Vorlagen, zum Beispiel um andere Verbrauchsmaterialien zu bestellen. Eine Vorlage hat eigene Felder und beliebig viele Positionen; „Verwenden“ öffnet ein Formular und danach das Mailprogramm. Die Vorlagen gelten für alle Browser. Ein „?“ neben den Textfeldern zeigt, welche Platzhalter dort möglich sind. Ändert sich der Platzhalter eines Feldes, ändern sich die Texte mit; wird ein noch verwendetes Feld entfernt, weist der Editor darauf hin.
- „Melden“ im Menü schickt Fehler und Wünsche direkt aus CelloManager ab. Die Seite „Rückmeldungen“ zeigt allen, was schon gemeldet ist und wie es damit steht. Bearbeiten, Löschen und die große Anzeige zum Fotografieren gibt es nur an dem PC, auf dem der Server läuft. Abgeschlossene Rückmeldungen löscht der Server nach einer Frist, die in den Optionen im Tab „Cello Manager“ festgelegt wird (anfangs 24 Monate).
- Der Server pflegt seine Datenbanken jede Nacht, damit Abfragen schnell bleiben, und verkleinert sie, wenn es sich lohnt. In den Optionen zeigt der Tab „Allgemein“ unter „Datenbankpflege“ ihre Größe; „Jetzt verkleinern“ startet das sofort. Der bisherige jährliche Lauf entfällt.
- In den Optionen schaltet der neue Tab „HTTPS“ am Server-PC den verschlüsselten Zugriff ein, mit einem Zertifikat von CelloManager oder einer eigenen Datei. Andere PCs können CelloManager dann auch als App installieren. HTTP bleibt erreichbar und lässt sich für andere Rechner abschalten. Ohne diese Einstellung ändert sich nichts.

### Verbessert

- In den Optionen sind die Rahmen nur noch so breit wie nötig und in allen Tabs möglichst gleich breit. Nur „Meldungen“ wird breiter, wenn die Tabelle den Platz braucht.
- Zahlen, Zeiten und Sortierung sind jetzt immer deutsch, auch wenn Browser oder Server eine andere Sprache verwenden.
- Die Hilfe zu den Texten der E-Mail-Vorlagen und der Bestell-E-Mail verlinkt für aufwendigere Vorlagen die Dokumentation von Scriban.

### Behoben

- Folien mit Komma im Namen, zum Beispiel „63,5“, stehen jetzt auch dann an der richtigen Stelle, wenn Browser oder Server nicht auf Deutsch eingestellt sind.
- Steht in der Vorlage der Bestell-E-Mail ein unbekannter Platzhalter, ist die Meldung jetzt deutsch und nennt die möglichen Platzhalter.
- Der Rahmen um den Inhalt umschließt jetzt auch lange Seiten vollständig. Bisher endete er mitten im Inhalt.
- In schmalen Fenstern, zum Beispiel auf dem Smartphone, ist der Gesamtwert in der Kopfzeile nicht mehr abgeschnitten. Er steht dort unter dem Titel der Seite; „Cello Manager“ und „By Dr. Pixel“ entfallen.

## [3.1.0] - 2026-12-31

### Wichtige Änderungen

- CelloManager steht jetzt unter der GNU Affero General Public License, Version 3 (AGPL-3.0). Für die Benutzung ändert sich dadurch nichts. Der Lizenztext liegt dem Programm bei, der Tab „Allgemein“ in den Optionen nennt die Lizenz und führt zum Quellcode.

### Neu

- Auf der Seite „Bestellungen“ legt „Eigene Bestellung“ eine Bestellung mit frei gewählten Folien und Mengen an, auch für Folien, die es noch nicht gibt. „Bedarf übernehmen“ ergänzt darin die fehlenden Rollen.
- Die neue Karte „PDF-Download“ auf dem Dashboard speichert den Folienbestand, eine Zählliste für die Inventur und alle offenen Bestellungen als PDF. Auf der Seite „Bestellungen“ speichert „PDF“ eine einzelne Bestellung und „Alle als PDF“ alle. Den Folienbestand gibt es auch in der Folienansicht über „Bestand als PDF“. Die Schrift dafür bringt CelloManager selbst mit.
- CelloManager läuft jetzt auch unter Linux (64-Bit-Prozessor von Intel oder AMD), im Terminal oder als Dienst. Das Update mit einem Klick funktioniert dort ebenso. Die Einrichtung beschreibt `LIESMICH.txt` im Abschnitt „Linux“.
- Die automatische Aktualisierung lässt sich mit der Einstellung `Update:Enabled` auf dem Server abschalten, zum Beispiel für den Betrieb in Docker. Hinweise dazu stehen in `LIESMICH.txt` im Abschnitt „Docker“.

### Verbessert

- Der erste Aufruf in einem Browser und der erste nach einem Update zeigen die Oberfläche deutlich früher, vor allem über WLAN. Die Oberfläche läuft dabei zunächst auf dem Server, während der Browser die Programmdateien im Hintergrund lädt. Ab dem nächsten Aufruf läuft sie wie bisher im Browser.

### Behoben

- Wird eine Folie umbenannt oder in eine andere Kategorie verschoben, ändern sich offene Bestellungen mit. Bisher ließ sich der Bedarf doppelt bestellen, und die Lieferung legte die Folie unter dem alten Namen wieder an.
- Auf dem Server-PC speichert der Browser die Programmoberfläche jetzt wie vorgesehen zwischen. Bisher schlug das wegen einer fehlenden Datei unbemerkt fehl.

## [3.0.0] - 2026-12-31

### Wichtige Änderungen

- Der Programmordner ist neu aufgebaut: Jede Version liegt in einem eigenen Ordner unter `Versionen`. Der Umstieg von Version 2.1.0 oder älter erfolgt einmal von Hand: Daten sichern, den Inhalt des Programmordners löschen und das neue ZIP in denselben Ordner entpacken. Die Schritte stehen in `LIESMICH.txt` unter „Aktualisieren“.
- Eine eigene `appsettings.json` gehört jetzt neben `CelloManager starten.cmd`. Dort gilt sie für alle Versionen und bleibt bei Updates erhalten.

### Neu

- CelloManager meldet neue Versionen in jedem Browser und spielt sie nach einem Klick ein. Der neue Tab „Aktualisierung“ in den Optionen zeigt die Änderungen und den Fortschritt.
- Vor jedem Update werden die Daten automatisch gesichert. Startet die neue Version nicht, läuft wieder die vorherige mit den Daten von vor dem Update.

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
