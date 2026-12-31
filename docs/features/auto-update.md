# Automatische Aktualisierung

**Status:** implemented

## Ziel

Eine neue Version einzuspielen erfordert bisher viele Handgriffe am Server-PC. CelloManager meldet neue Versionen künftig selbst und spielt sie nach einem Klick ein, ohne dass Daten verloren gehen oder eine halbe Installation zurückbleibt.

## Verhalten

1. Der Server fragt bei GitHub nach der neuesten veröffentlichten Version. Gibt es eine neuere, erscheint in jedem geöffneten Browser oben ein Hinweis, der zu den Optionen führt.
2. Der Tab „Aktualisierung“ in den Optionen (`options/update`) zeigt die installierte und die verfügbare Version, die Änderungen und den Zeitpunkt der letzten Prüfung. „Jetzt prüfen“ fragt sofort nach.
3. „Jetzt aktualisieren“ öffnet eine Rückfrage: CelloManager ist kurz für alle nicht erreichbar, nicht gespeicherte Eingaben gehen verloren.
4. Nach der Bestätigung sehen alle Browser den Fortschritt: Herunterladen, Prüfen, Entpacken, Neustart. Bis zum Neustart kann weitergearbeitet werden.
5. Der Server beendet sich, sichert die Datenbanken und startet in der neuen Version. Die Browser verbinden sich wieder, laden die neue Oberfläche und melden den Erfolg.
6. Startet die neue Version nicht, läuft danach wieder die alte mit den Daten von vor dem Update. Der Tab nennt den Fehlschlag.

## Anforderungen

### Prüfen und anzeigen

- **R1:** Der Server prüft kurz nach dem Start und danach alle 24 Stunden. Die Prüfung verzögert den Start nicht.
- **R2:** „Jetzt prüfen“ löst höchstens eine Anfrage pro Minute aus; dazwischen gilt das letzte Ergebnis.
- **R3:** Angeboten wird nur die neueste veröffentlichte Version, wenn ihre Nummer höher ist als die installierte und das passende ZIP samt Prüfsumme vorhanden ist. Entwürfe und Vorabversionen zählen nicht. Nummern werden als Zahlen verglichen (2.10.0 ist neuer als 2.9.0).
- **R4:** Der Tab „Aktualisierung“ steht unmittelbar vor „Meldungen“. Der Hinweis nach Schritt 1 erscheint auf jeder Seite.
- **R5:** Der Änderungstext wird als Text dargestellt; darin enthaltenes HTML wird nie ausgeführt.

### Einspielen

- **R6:** Jeder Benutzer kann das Update nach einer Rückfrage auslösen. Der Browser bestimmt weder Adresse noch Version des Downloads; installiert wird nur die vom Server ermittelte Version.
- **R7:** Es läuft höchstens ein Update gleichzeitig. Weitere Auslöser sehen den laufenden Fortschritt.
- **R8:** Der Download kommt nur per HTTPS aus dem Repository `Tauron1990/CelloManager` und muss zur SHA-256-Prüfsumme von GitHub passen. Sonst wird er gelöscht und nichts geändert.
- **R9:** Beim Entpacken darf keine Datei außerhalb des Zielordners entstehen. Vor dem Download wird geprüft, ob genug Speicherplatz frei ist.
- **R10:** Bis zum Neustart bleibt die laufende Version unverändert. Angenommene Buchungen werden vor dem Beenden vollständig gespeichert.
- **R11:** Nach dem Beenden der alten und vor dem ersten Datenbankzugriff der neuen Version werden `spools.db` und `tasks.db` aus dem verwendeten Datenbankordner gesichert. Misslingt das, startet die alte Version wieder. Die letzten drei automatischen Sicherungen bleiben erhalten.
- **R12:** Alle Startargumente, zum Beispiel `--DatabaseDirectory`, gelten auch nach dem Neustart.

### Versionen und Rückweg

- **R13:** Jede Version liegt in einem eigenen Ordner `Versionen\<Nummer>`. Welche startet, steht in einer kleinen Datei, die erst umgestellt wird, wenn die neue Version vollständig bereitliegt.
- **R14:** Das ZIP hat denselben Aufbau: `CelloManager starten.cmd` und `LIESMICH.txt` oben, das Programm unter `Versionen\<Nummer>`. Erstinstallation und Update verwenden dasselbe ZIP.
- **R15:** Nach einem erfolgreichen Start bleiben nur die laufende und die vorherige Version erhalten. Ältere und unvollständige Versionen werden automatisch gelöscht. Ein Fehler dabei wird nur protokolliert.
- **R16:** Wird die neue Version beim ersten Start nicht innerhalb von zwei Minuten bereit oder beendet sie sich vorher, startet automatisch die vorherige Version mit der Sicherung aus R11. Die gescheiterte Version wird nicht erneut von selbst gestartet.
- **R17:** Sobald die neue Version einmal bereit war, wird nie automatisch zurückgestellt, auch nicht nach einem späteren Absturz.
- **R18:** Eine `appsettings.json` neben dem Startskript gilt für alle Versionen und hat Vorrang vor der mitgelieferten. Updates ändern sie nicht. Auch der Ordner `Log` liegt dort und bleibt bestehen.

### Browser und Startskript

- **R19:** Passt die Oberfläche eines Browsers nach dem Neustart nicht zur Version des Servers, lädt sie einmal automatisch neu. Hilft das nicht, erscheint eine Aufforderung zum Neuladen statt einer Schleife.
- **R20:** Einspielen ist nur möglich, wenn der Server über `CelloManager starten.cmd` gestartet wurde. Sonst zeigt der Tab die neue Version mit einem Link zum Download und erklärt den Grund.
- **R21:** Das Update ändert das laufende Startskript nicht. Braucht eine Version ein neueres Startskript, bietet der Tab statt des Knopfs die Installation von Hand an.
- **R22:** Autostart-Verknüpfung, Firewall-Regel und Adresse funktionieren nach einem Update unverändert. Administratorrechte sind nicht nötig.
- **R23:** `LIESMICH.txt` beschreibt das Update, den einmaligen Umstieg von 2.1.0 und weiterhin die Installation von Hand.

### Linux

Alle Anforderungen gelten unter Linux ebenso, sofern hier nichts anderes steht. „Startskript“ meint dort `cellomanager-starten.sh`.

- **R24:** Jeder Release enthält zwei ZIPs, eines für Windows und eines für Linux, beide für 64-Bit-Prozessoren von Intel und AMD (x64). Es erscheinen immer beide oder keines. Jedes wurde vorher auf seinem System gestartet und geprüft.
- **R25:** Der Server bietet nur das ZIP seines eigenen Systems an. Bereits installierte Windows-Versionen finden und installieren neue Versionen unverändert.
- **R26:** Das ZIP für Linux ist wie in R14 aufgebaut, mit `cellomanager-starten.sh` statt `CelloManager starten.cmd` und zusätzlich einer Vorlage für den systemd-Dienst. Nach dem Entpacken startet `sh cellomanager-starten.sh` das Programm, ohne dass Dateirechte von Hand geändert werden.
- **R27:** Das Startskript zeigt die Adressen, macht den Server auf Port 5000 im Netzwerk erreichbar, gibt Argumente weiter und startet keinen zweiten Server, wie unter Windows ([Serverbetrieb](server-operation.md), R1 bis R4). Es wartet nie auf eine Eingabe, damit es auch ohne Terminal läuft.
- **R28:** Fehlt die Systembibliothek `libicu`, nennt das Startskript sie samt Hinweis auf die Anleitung und bricht ab.
- **R29:** CelloManager läuft wahlweise im Terminal oder als systemd-Dienst des Benutzers, der es installiert hat. Der Dienst startet nach dem Hochfahren ohne Anmeldung. Das Update funktioniert in beiden Fällen gleich; der Dienst gilt dabei durchgehend als gestartet.
- **R30:** Beim Beenden mit Strg+C, beim Schließen des Terminals und beim Anhalten des Dienstes werden angenommene Änderungen gespeichert, und es bleibt kein Prozess zurück. Ein noch nicht bestätigtes Update wird beim nächsten Start fortgesetzt.
- **R31:** Das Einspielen braucht keine Administratorrechte. Nötig sind sie nur bei der Einrichtung, um `libicu` zu installieren und je nach System die Firewall und den Start ohne Anmeldung freizugeben.
- **R32:** Meldungen der Oberfläche und des Servers nennen das Startskript des Systems, auf dem der Server läuft, nicht das des Browsers.
- **R33:** Der freie Speicherplatz (R9) wird auf den Dateisystemen geprüft, auf denen Programm und Daten tatsächlich liegen, auch wenn zum Beispiel `/home` ein eigenes ist.
- **R34:** Braucht eine Version nur auf einem der beiden Systeme ein neueres Startskript (R21), bleibt das Einspielen per Klick auf dem anderen möglich.
- **R35:** `LIESMICH.txt` beschreibt für Linux Installation, Start, Einrichtung des Dienstes, Datensicherung und Update.

### Abschalten

- **R36:** Die Einstellung `Update:Enabled` mit dem Wert `false` schaltet die Aktualisierung auf dem Server ab, über die `appsettings.json` neben dem Startskript, eine Umgebungsvariable oder ein Argument des Startskripts. Ohne diese Angabe ist sie eingeschaltet. Abgeschaltet fragt der Server nie bei GitHub nach, auch nicht über „Jetzt prüfen“, und lehnt das Einspielen ab. Der Tab „Aktualisierung“ nennt den Grund und zeigt weiterhin das Ergebnis des letzten Updates.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| GitHub ist nicht erreichbar oder begrenzt die Anfragen | CelloManager arbeitet normal weiter; der Tab zeigt, dass die Prüfung fehlschlug, und das letzte bekannte Ergebnis |
| Download bricht ab oder die Prüfsumme ist falsch | Meldung im Tab, Reste werden gelöscht, ein neuer Versuch ist möglich |
| Speicherplatz fehlt oder der Ordner ist schreibgeschützt | Abbruch vor dem Neustart mit verständlicher Meldung |
| Stromausfall vor dem Umstellen | Die alte Version startet; Reste werden beim nächsten Start entfernt |
| Stromausfall nach dem Umstellen, aber vor dem ersten bereiten Start | Der nächste Start gilt weiter als erster Start der neuen Version; die Sicherung wird nicht überschrieben |
| Virenschutz entfernt Dateien der neuen Version | Der Start scheitert und R16 greift |
| Zwei Benutzer klicken gleichzeitig | Ein Update läuft, beide sehen den Fortschritt |
| Browser war während des Updates geschlossen | Er lädt beim nächsten Öffnen die neue Oberfläche |
| Die gescheiterte Version ist weiterhin die neueste | Der Tab nennt den Fehlschlag; ein neuer Versuch beginnt nur durch einen Klick, nie automatisch |
| Auch die vorherige Version startet nicht | Das Startfenster zeigt den Fehler und den Ort der Sicherung; es gibt keine Neustart-Schleife |
| Linux: `libicu` fehlt | Verständliche Meldung und Abbruch (R28); im Dienst steht sie im Systemprotokoll |
| Linux: Das Startskript wird aufgerufen, während der Dienst läuft | Kein zweiter Server; das Skript nennt die Adresse |
| Linux: Der Dienst wird während des ersten Starts einer neuen Version angehalten | Das Update bleibt offen und geht beim nächsten Start weiter |
| Linux: Der Programmordner gehört einem anderen Benutzer | Abbruch vor dem Neustart mit Meldung zu den Schreibrechten |
| Linux: Beide Versionen starten nicht | Der Dienst gilt als fehlgeschlagen und startet nicht von selbst neu |
| Die Aktualisierung wird abgeschaltet, während ein Update auf den Neustart wartet | Der nächste Start schließt dieses Update noch ab; danach gibt es keine weiteren |
| `Update:Enabled` hat einen ungültigen Wert, zum Beispiel `nein` | Der Server startet nicht, damit Updates nicht unbemerkt eingeschaltet bleiben |

## Daten

- Installationsordner: Programmversionen, Kennzeichnung der aktiven Version, Ergebnis des letzten Updates.
- Datenbankordner: Unterordner mit den automatischen Sicherungen. Das Schema der Datenbank ändert sich nicht.
- An GitHub geht nur die Abfrage mit einer allgemeinen Programmkennung, keine Bestandsdaten.
- Unter Linux liegen die Daten normalerweise in `~/.config/Tauron/CelloManager` des Benutzers, der den Server startet.

## Abgrenzung

- Kein Update ohne Klick und keine Zeitplanung.
- Keine Auswahl älterer Versionen und kein Knopf zum Zurückstellen.
- Keine Teil-Downloads, keine Vorabversionen, keine Proxy-Einstellungen, kein Hochladen eines ZIP.
- Version 2.1.0 kann sich nicht selbst aktualisieren; der Umstieg erfolgt einmal von Hand.
- Die Prüfsumme schützt vor beschädigten Downloads, nicht vor einem übernommenen GitHub-Konto. Eine Signatur ist nicht vorgesehen.
- Linux: kein arm64, kein Paket für eine Distribution (deb, rpm, Snap), kein fertiges Docker-Image, kein macOS. `LIESMICH.txt` enthält nur Hinweise für ein eigenes Image.
- Kein Umzug der Daten zwischen Windows und Linux durch das Programm.

## Entscheidungen

- Gewählt: Hinweis und Knopf. Verworfen: Update beim Start, nachts oder nur ein Hinweis. Grund: Der Zeitpunkt bleibt beim Benutzer, die Handarbeit entfällt.
- Gewählt: Versionen in eigenen Ordnern. Verworfen: Dateien im selben Ordner austauschen. Grund: Ein Abbruch könnte dort die Installation beschädigen, und der Rückweg wäre aufwendiger.
- Verworfen: Velopack. Grund: anderer Installationsort und Release-Ablauf sowie eine weitere unsignierte Programmdatei; Datensicherung und Rückweg müssten trotzdem selbst gebaut werden.
- Gewählt: Zwei Versionen bleiben erhalten, die drittälteste wird gelöscht. Grund: Der Rückweg braucht nur die vorherige Version, und der Platzbedarf bleibt begrenzt.
- Gewählt: Jeder darf nach Rückfrage auslösen. Verworfen: nur am Server-PC. Grund: Installiert wird nur die veröffentlichte Version, möglicher Schaden ist eine kurze Unterbrechung.
- Gewählt: Rückweg nur vor dem ersten bereiten Start. Grund: Später würde die Sicherung neue Buchungen überschreiben.
- Gewählt: Die Logik liegt möglichst im testbaren Server, das Startskript bleibt eine kleine ASCII-Batchdatei. Verworfen: PowerShell. Grund: Bitdefender hat eine frühere PowerShell-Fassung in Quarantäne verschoben.
- Gewählt: nur x64. Verworfen: zusätzlich arm64. Grund: Es würde jeden Release verlängern und einen weiteren Testrechner brauchen.
- Gewählt: `libicu` wird vorausgesetzt. Verworfen: mitliefern. Grund: Das System hält die Bibliothek aktuell, und das ZIP bleibt kleiner.
- Gewählt: Skript und wahlweise systemd. Verworfen: nur das Skript. Grund: Ein Linux-Server soll nach dem Hochfahren ohne Anmeldung laufen.
- Gewählt: Dienst des Benutzers. Verworfen: systemweiter Dienst. Grund: Programm und Daten gehören diesem Benutzer, und das Update kommt ohne Administratorrechte aus.
- Gewählt: Der Dienst startet nach einem Fehler nicht von selbst neu. Verworfen: automatischer Neustart. Grund: Unter Windows geschieht das auch nicht, und eine Neustart-Schleife ist ausgeschlossen.
- Gewählt: Abschalten nur auf dem Server, die Oberfläche bleibt unverändert. Folge: „Jetzt prüfen“ bleibt sichtbar und bewirkt nichts, der Grund erscheint als Fehlermeldung. Verworfen: Tab ausblenden. Grund: Das bräuchte eine Änderung am Client.

## Offene Fragen

Keine
