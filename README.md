# CelloManager

CelloManager verwaltet Folienbestände, Preise und Bestellungen. Das Programm läuft auf einem einzigen PC, dem **Server-PC**. Alle anderen bedienen es im Browser, zum Beispiel mit Edge, Chrome oder Firefox.

Diese Anleitung erklärt Schritt für Schritt, wie Sie CelloManager unter Windows einrichten und starten. Der Server-PC kann auch unter Linux laufen; das beschreibt der Abschnitt "Linux".

## Was Sie brauchen

- einen PC mit 64-Bit-Windows 10 oder 11, der eingeschaltet bleibt, solange gearbeitet wird
- ein normales Windows-Benutzerkonto

Stattdessen ist auch ein Rechner mit Linux möglich. Was Sie dafür brauchen, steht im Abschnitt "Linux".

Weitere Programme sind nicht nötig. Administratorrechte brauchen Sie nur an einer Stelle: wenn auch andere Rechner auf CelloManager zugreifen sollen (siehe "Firewall freigeben").

## 1. Installieren

1. Öffnen Sie die Seite https://github.com/Tauron1990/CelloManager/releases/latest
2. Laden Sie unter "Assets" die Datei herunter, deren Name mit `win-x64.zip` endet.
3. Klicken Sie die Datei mit der rechten Maustaste an und wählen Sie "Eigenschaften". Falls unten "Zulassen" steht, setzen Sie dort das Häkchen und klicken Sie auf "OK".
4. Klicken Sie die Datei wieder mit der rechten Maustaste an und wählen Sie "Alle extrahieren".
5. Wählen Sie als Ziel einen Ordner, der dauerhaft dort bleibt, zum Beispiel `C:\Users\IhrName\CelloManager`. Ungeeignet sind "Programme", "Downloads" und OneDrive-Ordner.

Der entpackte Ordner enthält `CelloManager starten.cmd`, diese Anleitung als `LIESMICH.txt` und den Ordner `Versionen` mit dem Programm. Ändern Sie im Ordner `Versionen` nichts von Hand.

Haben Sie bereits mit einer älteren Version gearbeitet? CelloManager verwendet die vorhandenen Daten weiter. Legen Sie vor dem ersten Start eine Sicherung an (siehe "Daten sichern").

Hinweis: Version 2.0.0 enthält die Datei zum Starten per Doppelklick noch nicht. Sie brauchen eine neuere Version.

## 2. Starten

1. Öffnen Sie den entpackten Ordner.
2. Doppelklicken Sie auf `CelloManager starten.cmd`. Je nach Einstellung zeigt Windows nur `CelloManager starten` an.
3. Ein Fenster öffnet sich und zeigt die Adressen von CelloManager an.
4. Warten Sie einige Sekunden, öffnen Sie dann den Browser und geben Sie `http://localhost:5000` ein. Speichern Sie die Seite am besten als Lesezeichen.

**Lassen Sie das Fenster von CelloManager geöffnet.** Sie können es minimieren. Den Browser dürfen Sie jederzeit schließen.

Beim ersten Start kann Windows nachfragen:

- "Der Computer wurde durch Windows geschützt": Haben Sie die Datei von der oben genannten Seite geladen, klicken Sie auf "Weitere Informationen" und dann auf "Trotzdem ausführen".
- Eine Meldung der Windows-Firewall: Lesen Sie den Abschnitt "Firewall freigeben". Auf dem Server-PC selbst funktioniert CelloManager auch ohne Freigabe.

## 3. Beenden

Schließen Sie das Fenster von CelloManager. Danach ist das Programm auf keinem Rechner mehr erreichbar.

## 4. Automatisch starten

CelloManager kann von selbst starten, sobald Sie sich am Server-PC anmelden. Das richten Sie einmalig ein:

1. Klicken Sie im Programmordner mit der rechten Maustaste auf `CelloManager starten.cmd` und wählen Sie "Kopieren". In Windows 11 ist das ein Symbol oben im Menü.
2. Drücken Sie Windows-Taste + R, geben Sie `shell:startup` ein und drücken Sie Enter. Der Ordner "Autostart" öffnet sich.
3. Klicken Sie dort mit der rechten Maustaste auf eine freie Stelle und wählen Sie "Verknüpfung einfügen". In Windows 11 müssen Sie dafür eventuell zuerst "Weitere Optionen anzeigen" wählen.

Wichtig ist "Verknüpfung einfügen" und nicht "Einfügen". Eine Kopie der Datei funktioniert an dieser Stelle nicht.

Zum Ausschalten öffnen Sie den Ordner wie in Schritt 2 und löschen die Verknüpfung.

Bitte beachten Sie:

- Nach einem Neustart, auch nach Windows-Updates, muss sich der Benutzer erst wieder anmelden.
- Beim Abmelden wird CelloManager beendet. Den Bildschirm zu sperren (Windows-Taste + L) ist kein Problem.
- Im Energiesparmodus ist CelloManager nicht erreichbar. Stellen Sie ihn in den Windows-Einstellungen unter "System" bei den Energieoptionen auf "Nie".
- Haben Sie den Programmordner verschoben, löschen Sie die Verknüpfung und legen Sie sie neu an.

## 5. Von anderen Rechnern zugreifen

1. Lassen Sie einmalig die Firewall freigeben (nächster Abschnitt).
2. Lesen Sie im Fenster von CelloManager die Adresse hinter "An anderen Rechnern" ab, zum Beispiel `http://BUERO-PC:5000`.
3. Geben Sie diese Adresse am anderen Rechner vollständig in den Browser ein, auch das `http://` am Anfang. Speichern Sie sie am besten als Lesezeichen.

Beide Rechner müssen im selben Netzwerk sein. Der Browser kann "Nicht sicher" anzeigen, weil die Verbindung nicht verschlüsselt ist. Das ist bei CelloManager normal. Möchten Sie eine verschlüsselte Verbindung, lesen Sie den Abschnitt "Verschlüsselter Zugriff (HTTPS)".

## 6. Firewall freigeben (einmalig, mit Administratorrechten)

Windows blockiert Zugriffe von anderen Rechnern, bis sie erlaubt werden. Einen Port, der von Anfang an offen ist, gibt es nicht. Bitten Sie deshalb einmalig jemanden mit Administratorrechten um diese Schritte am Server-PC:

1. Drücken Sie Windows-Taste + R, geben Sie `wf.msc` ein und drücken Sie Enter.
2. Klicken Sie links auf "Eingehende Regeln" und dann rechts auf "Neue Regel".
3. Wählen Sie "Port" und klicken Sie auf "Weiter".
4. Wählen Sie "TCP" und "Bestimmte lokale Ports", geben Sie `5000` ein und klicken Sie auf "Weiter".
5. Wählen Sie "Verbindung zulassen" und klicken Sie auf "Weiter".
6. Lassen Sie "Domäne" und "Privat" angehakt, entfernen Sie das Häkchen bei "Öffentlich" und klicken Sie auf "Weiter".
7. Geben Sie als Namen `CelloManager` ein und klicken Sie auf "Fertig stellen".
8. Suchen Sie in der Liste "Eingehende Regeln" nach Einträgen namens `CelloManager.UI.Hosting` mit einem roten Verbotszeichen und löschen Sie diese. Windows legt sie an, wenn die Firewall-Meldung abgebrochen wurde. Sie haben Vorrang vor der neuen Regel.

Die Regel gilt für den Port und bleibt deshalb auch nach Updates gültig. Kommen andere Rechner nach einem Update nicht mehr auf CelloManager, wiederholen Sie Schritt 8 und löschen Sie neue Einträge namens `CelloManager.UI.Hosting` mit Verbotszeichen.

Die Regel gilt nur, wenn das Netzwerk in Windows als "Privates Netzwerk" eingestellt ist oder der PC zu einer Firmendomäne gehört. Prüfen können Sie das in den Windows-Einstellungen unter "Netzwerk und Internet" bei den Eigenschaften der Verbindung.

Die Schritte 1 bis 7 erledigt auch dieser Befehl in einer PowerShell, die als Administrator gestartet wurde:

```powershell
New-NetFirewallRule -DisplayName 'CelloManager' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 5000 -Profile Domain,Private
```

**Wichtig:** CelloManager hat keine Anmeldung. Jeder im Netzwerk, der die Adresse kennt, kann Daten ansehen und ändern. Verwenden Sie es nur im internen Netzwerk und richten Sie im Router keine Portfreigabe ins Internet ein.

Nur die Rückmeldungen lassen sich ausschließlich an dem PC bearbeiten, auf dem CelloManager läuft. Lesen und melden können alle.

## 7. Daten sichern

1. Beenden Sie CelloManager.
2. Drücken Sie Windows-Taste + R, geben Sie `%APPDATA%\Tauron` ein und drücken Sie Enter.
3. Kopieren Sie den Ordner `CelloManager` an einen sicheren Ort, zum Beispiel auf einen USB-Stick.
4. Starten Sie CelloManager wieder.

Die Daten gehören zu dem Windows-Benutzer, der CelloManager startet. Starten Sie es deshalb immer mit demselben Benutzerkonto, sonst erscheint ein leerer Bestand.

## 8. Aktualisieren

### Mit einem Klick

CelloManager sucht einmal am Tag selbst nach einer neuen Version. Gibt es eine, erscheint in jedem Browser oben ein Hinweis.

1. Klicken Sie im Hinweis auf "Zur Aktualisierung". Sie finden die Seite auch unter "Optionen" im Tab "Aktualisierung". Dort stehen die Änderungen der neuen Version.
2. Bitten Sie alle, ihre Eingaben zu speichern. Nicht gespeicherte Eingaben gehen verloren.
3. Klicken Sie auf "Jetzt aktualisieren" und bestätigen Sie die Rückfrage mit "Aktualisieren".
4. Warten Sie. CelloManager lädt die neue Version herunter und startet sich dann selbst neu. In dieser Zeit ist es kurz nicht erreichbar. Danach laden die Browser die neue Oberfläche von selbst.

Lassen Sie das Fenster von CelloManager am Server-PC währenddessen geöffnet. Es bleibt beim Neustart offen, Sie müssen dort nichts tun. Haben Sie es doch geschlossen, starten Sie CelloManager einfach wieder; das Update wird dann fortgesetzt.

Vor dem Wechsel sichert CelloManager die Daten von selbst. Die Sicherungen liegen neben den Daten im Ordner `Sicherungen`, normalerweise unter `%APPDATA%\Tauron\CelloManager\Sicherungen`. Die letzten drei bleiben erhalten. Sie ersetzen keine eigene Sicherung auf einem anderen Datenträger.

Startet die neue Version nicht, läuft nach spätestens einigen Minuten wieder die vorherige Version mit den Daten von vor dem Update. Der Tab "Aktualisierung" nennt dann den Grund. Einen neuen Versuch gibt es nur, wenn Sie noch einmal auf "Jetzt aktualisieren" klicken.

Das Update funktioniert nur, wenn CelloManager mit `CelloManager starten.cmd` gestartet wurde. Sonst zeigt der Tab stattdessen einen Link zum Download. Dasselbe gilt, wenn eine Version ein neueres Startskript braucht. Installieren Sie die neue Version dann von Hand.

### Einmaliger Umstieg von Version 2.1.0 oder älter

Diese Versionen können sich noch nicht selbst aktualisieren, und der Programmordner ist jetzt anders aufgebaut. Gehen Sie deshalb einmal so vor:

1. Beenden Sie CelloManager und sichern Sie die Daten (siehe "Daten sichern").
2. Laden Sie die neue Version herunter, wie unter "Installieren" beschrieben.
3. Hat jemand für Sie die Datei `appsettings.json` angepasst? Dann heben Sie eine Kopie davon auf.
4. Löschen Sie den Inhalt des Programmordners und entpacken Sie das neue ZIP in denselben Ordner. Ihre Daten liegen an einem anderen Ort und bleiben erhalten.
5. Haben Sie in Schritt 3 eine Kopie aufgehoben, legen Sie diese `appsettings.json` direkt neben `CelloManager starten.cmd`, nicht in den Ordner `Versionen`. Dort gilt sie auch für alle späteren Versionen.
6. Starten Sie CelloManager.

Bleibt der Ordner derselbe, funktionieren Autostart und Firewall-Freigabe weiter.

### Von Hand

So geht es auch ohne den Klick, zum Beispiel wenn der Server-PC keinen Zugang zum Internet hat:

1. Beenden Sie CelloManager und sichern Sie die Daten. Bei diesem Weg legt CelloManager keine automatische Sicherung an.
2. Laden Sie die neue Version herunter, wie unter "Installieren" beschrieben.
3. Entpacken Sie das ZIP in den vorhandenen Programmordner und wählen Sie "Dateien im Ziel ersetzen". Eine eigene `appsettings.json` neben `CelloManager starten.cmd` bleibt erhalten.
4. Starten Sie CelloManager.

## Verschlüsselter Zugriff (HTTPS)

Ohne weitere Einstellung überträgt CelloManager alles unverschlüsselt. Mit HTTPS kann im Netzwerk niemand mitlesen, und auch andere PCs können CelloManager als App installieren. HTTPS ist freiwillig: Solange Sie es nicht einschalten, ändert sich nichts.

HTTPS ersetzt keine Anmeldung. Auch damit kann jeder im Netzwerk CelloManager bedienen.

### HTTPS einschalten

1. Öffnen Sie CelloManager am Server-PC und dort "Optionen", Tab "HTTPS". An anderen Rechnern lässt sich nichts ändern.
2. Lassen Sie "Von CelloManager erstellen" ausgewählt und klicken Sie auf "HTTPS einschalten". Der Port ist normalerweise 5001.
3. Bitten Sie alle, ihre Eingaben zu speichern, und bestätigen Sie die Rückfrage mit "Einschalten".
4. CelloManager startet sich selbst neu. Wurde es nicht mit dem Startskript gestartet, bittet der Tab darum, es von Hand neu zu starten.
5. Der Tab zeigt danach die neue Adresse, zum Beispiel `https://BUERO-PC:5001`.
6. Geben Sie auch den neuen Port in der Firewall frei. Die Schritte stehen unter "Firewall freigeben"; geben Sie dort `5001` statt `5000` ein und als Namen `CelloManager HTTPS`.

Statt Schritt 6 genügt auch dieser Befehl in einer PowerShell, die als Administrator gestartet wurde:

```powershell
New-NetFirewallRule -DisplayName 'CelloManager HTTPS' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 5001 -Profile Domain,Private
```

Die bisherige Adresse mit `http://` funktioniert weiter. Für den Browser ist die neue Adresse eine andere Webseite: Speichern Sie ein neues Lesezeichen und wählen Sie das Theme dort einmal neu.

### Windows-PCs einrichten

CelloManager erstellt sein Zertifikat selbst. Damit der Browser ihm vertraut, richten Sie jeden PC einmalig ein. Administratorrechte sind dafür nicht nötig.

1. Öffnen Sie am jeweiligen PC in CelloManager "Optionen", Tab "HTTPS", und klicken Sie auf "Stammzertifikat herunterladen". Warnt der Browser vor der Datei, wählen Sie "Behalten".
2. Klicken Sie die heruntergeladene Datei doppelt an und wählen Sie "Öffnen".
3. Vergleichen Sie im Tab "Details" das Feld "Fingerabdruck" mit der Anzeige am Server-PC unter "Optionen", "HTTPS". Weicht er ab, brechen Sie ab und installieren Sie nichts.
4. Klicken Sie im Tab "Allgemein" auf "Zertifikat installieren", lassen Sie "Aktueller Benutzer" ausgewählt und klicken Sie auf "Weiter".
5. Wählen Sie "Alle Zertifikate in folgendem Speicher speichern", klicken Sie auf "Durchsuchen" und wählen Sie "Vertrauenswürdige Stammzertifizierungsstellen".
6. Klicken Sie auf "Weiter" und "Fertig stellen" und bestätigen Sie die Sicherheitswarnung mit "Ja".
7. Schließen Sie den Browser vollständig, öffnen Sie ihn neu und rufen Sie die Adresse mit `https://` auf.

Das Stammzertifikat gilt 10 Jahre und nur für die Namen des Server-PCs und für private IP-Adressen. Internetseiten kann es nicht bestätigen. Das eigentliche Zertifikat des Servers erneuert CelloManager von selbst; an den PCs ist dafür nichts zu tun.

### Linux und Android einrichten

Laden Sie zuerst das Stammzertifikat im Tab "HTTPS" herunter und vergleichen Sie den Fingerabdruck mit der Anzeige am Server-PC.

- **Firefox unter Linux:** Öffnen Sie "Einstellungen", "Datenschutz & Sicherheit", "Zertifikate anzeigen", "Zertifizierungsstellen", "Importieren". Wählen Sie die Datei aus und erlauben Sie ihr, Webseiten zu identifizieren.
- **Chrome und Chromium unter Linux:** Installieren Sie das Programm `certutil` (unter Debian und Ubuntu im Paket `libnss3-tools`). Führen Sie dann im Ordner der heruntergeladenen Datei diesen Befehl aus und starten Sie den Browser neu:

```sh
certutil -d sql:$HOME/.pki/nssdb -A -t "C,," -n CelloManager -i CelloManager-Stammzertifikat.crt
```

- **Android:** Suchen Sie in den Einstellungen nach "CA-Zertifikat" und installieren Sie dort die Datei. Die Bezeichnungen unterscheiden sich je nach Gerät. Firefox für Android verwendet dieses Zertifikat normalerweise nicht.

### Ohne Einrichtung

Auch ohne diese Einrichtung funktioniert die Adresse mit `https://`. Der Browser zeigt dann eine Warnung, die sich über "Erweitert" wegklicken lässt, und fragt von Zeit zu Zeit erneut. Danach arbeitet CelloManager mit allen Funktionen, und die Verbindung ist verschlüsselt.

Zwei Dinge fehlen: Der Browser prüft nicht, ob am anderen Ende wirklich Ihr Server-PC steht, und CelloManager lässt sich nicht als App installieren. Verbietet Ihre Firma das Wegklicken der Warnung, ist die Einrichtung nötig.

### HTTP für andere Rechner abschalten

Sind alle PCs umgestellt, können Sie den unverschlüsselten Zugriff schließen:

1. Öffnen Sie am Server-PC "Optionen", Tab "HTTPS".
2. Schalten Sie "Andere Rechner dürfen auch HTTP verwenden" aus und bestätigen Sie die Rückfrage mit "Abschalten".

Das wirkt sofort. Geöffnete Seiten an anderen Rechnern, die noch `http://` verwenden, verlieren die Verbindung, und nicht gespeicherte Eingaben gehen dort verloren. Wer die alte Adresse öffnet, sieht nur noch einen Hinweis mit der neuen Adresse, dem Stammzertifikat und der Anleitung.

Am Server-PC selbst funktioniert `http://localhost:5000` weiterhin. Das gilt auch, wenn HTTPS einmal gestört ist. Für andere Rechner bleibt HTTP dann geschlossen, bis Sie die Störung beheben oder den Schalter wieder einschalten.

### Eigenes Zertifikat verwenden

Hat Ihre Firma eigene Zertifikate, wählen Sie im Tab "Eigene Datei" und geben den vollständigen Pfad auf dem Server-PC an. Möglich sind:

- eine PFX- oder P12-Datei, auch mit Passwort
- eine PEM-Datei, bei Bedarf mit einer eigenen Schlüsseldatei

Die Datei bleibt an ihrem Ort. Ersetzen Sie sie rechtzeitig durch eine neue; CelloManager verwendet die neue nach spätestens einer Minute ohne Neustart. Ab 30 Tagen vor dem Ablauf steht in jedem Browser oben ein Hinweis. Vertrauen die PCs dem Zertifikat Ihrer Firma bereits, ist an ihnen nichts einzurichten.

### Einstellungen in der Konfiguration

Statt im Tab lässt sich HTTPS auch in der Datei `appsettings.json` neben dem Startskript einstellen. Ein Beispiel mit allen Einstellungen:

```json
{
  "Https": {
    "Enabled": true,
    "Port": 5001,
    "CertificateFile": "C:\\Zertifikate\\firma.pem",
    "KeyFile": "C:\\Zertifikate\\firma.key",
    "Password": "geheim",
    "AllowHttp": true
  }
}
```

- `Enabled`: schaltet HTTPS ein (`true`) oder aus (`false`, ohne Angabe)
- `Port`: Port für HTTPS, ohne Angabe 5001
- `CertificateFile`: eigene Datei; ohne Angabe erstellt CelloManager das Zertifikat
- `KeyFile`: Schlüsseldatei, nur für eine PEM-Datei ohne privaten Schlüssel
- `Password`: Passwort der PFX-Datei oder des Schlüssels
- `AllowHttp`: `false` schließt HTTP für andere Rechner, ohne Angabe `true`

Als Umgebungsvariablen heißen sie `Https__Enabled`, `Https__Port`, `Https__CertificateFile`, `Https__KeyFile`, `Https__Password` und `Https__AllowHttp`.

Sobald eine dieser Einstellungen angegeben ist, gelten nur sie. Der Tab zeigt sie dann an, lässt sich aber nicht mehr ändern. Bei einem ungültigen Wert, zum Beispiel `ja` statt `true`, startet CelloManager nicht und nennt die Einstellung.

### Hilfe zu HTTPS

- **Der Server-PC wurde umbenannt:** Der Tab nennt Namen, für die das Zertifikat nicht gilt. Klicken Sie dort auf "Neues Stammzertifikat erstellen". Danach sind alle PCs neu einzurichten.
- **Das Stammzertifikat fehlt oder ist beschädigt:** Auch dann hilft "Neues Stammzertifikat erstellen". Haben Sie am Server-PC keinen Browser, beenden Sie CelloManager, löschen den Ordner `Https` im Datenordner und starten CelloManager wieder. Dabei gehen auch die Einstellungen aus dem Tab verloren: HTTPS ist danach ausgeschaltet und HTTP für alle offen, sofern die Konfiguration nichts anderes festlegt. Nach dem Einschalten sind alle PCs neu einzurichten.
- **Sicherungen:** Der Datenordner enthält im Ordner `Https` private Schlüssel und gegebenenfalls ein Passwort. Bewahren Sie Kopien des Datenordners an einem geschützten Ort auf. Die automatischen Sicherungen vor Updates enthalten diesen Ordner nicht.
- **Ältere Version:** Installieren Sie wieder eine Version ohne diese Funktion, kennt sie die Einstellungen nicht und ist über HTTP für alle erreichbar.

## Linux

Dieser Abschnitt richtet sich an Personen, die mit dem Terminal vertraut sind. Er ersetzt für Linux die Abschnitte 1 bis 7. Im Browser bedienen Sie CelloManager genauso wie unter Windows.

### Voraussetzungen

- ein 64-Bit-Prozessor von Intel oder AMD
- die Systembibliothek `libicu`

Fehlt `libicu`, installieren Sie die Bibliothek einmalig mit Administratorrechten, zum Beispiel unter Debian und Ubuntu:

```sh
sudo apt install libicu-dev
```

Unter Fedora:

```sh
sudo dnf install libicu
```

### Installieren

1. Öffnen Sie die Seite https://github.com/Tauron1990/CelloManager/releases/latest und laden Sie unter "Assets" die Datei herunter, deren Name mit `linux-x64.zip` endet.
2. Melden Sie sich mit dem Benutzer an, der CelloManager später ausführt. Ihm muss der Programmordner gehören, sonst funktioniert das Update nicht.
3. Entpacken Sie die Datei, zum Beispiel für Version 3.1.0:

```sh
unzip CelloManager-3.1.0-linux-x64.zip -d ~/CelloManager
```

Ändern Sie im Ordner `Versionen` nichts von Hand. Dateirechte müssen Sie nicht anpassen. Eine eigene `appsettings.json` gehört neben `cellomanager-starten.sh`.

### Im Terminal starten und beenden

```sh
sh ~/CelloManager/cellomanager-starten.sh
```

Das Terminal zeigt die Adressen für diesen PC und für andere Rechner. Lassen Sie es geöffnet, solange CelloManager gebraucht wird. Mit Strg+C oder durch Schließen des Terminals beenden Sie es.

### Als Dienst einrichten

Als Dienst läuft CelloManager ohne Terminal. Der Dienst gehört Ihrem Benutzer. Läuft CelloManager noch im Terminal, beenden Sie es zuerst. Führen Sie dann diese Befehle aus:

```sh
mkdir -p ~/.config/systemd/user
cp ~/CelloManager/cellomanager.service ~/.config/systemd/user/
systemctl --user daemon-reload
systemctl --user enable --now cellomanager
```

Liegt CelloManager in einem anderen Ordner, ändern Sie vor `daemon-reload` den Pfad in der kopierten Datei.

Damit der Dienst nach dem Hochfahren auch ohne Anmeldung startet, ist einmalig dieser Befehl mit Administratorrechten nötig:

```sh
sudo loginctl enable-linger "$USER"
```

- Zustand anzeigen: `systemctl --user status cellomanager`
- Meldungen anzeigen: `journalctl --user -u cellomanager`
- Beenden: `systemctl --user stop cellomanager`
- Wieder starten: `systemctl --user start cellomanager`

Nach einem Fehler startet der Dienst nicht von selbst neu. Den Grund nennen die Meldungen.

### Firewall

Ist eine Firewall aktiv, geben Sie den Port 5000 (TCP) frei, zum Beispiel unter Ubuntu:

```sh
sudo ufw allow 5000/tcp
```

**Wichtig:** CelloManager hat auch unter Linux keine Anmeldung. Jeder im Netzwerk, der die Adresse kennt, kann Daten ansehen und ändern. Verwenden Sie es nur im internen Netzwerk und richten Sie im Router keine Portfreigabe ins Internet ein.

Nur die Rückmeldungen lassen sich ausschließlich an dem PC bearbeiten, auf dem CelloManager läuft. Lesen und melden können alle.

### Daten sichern

1. Beenden Sie CelloManager im Terminal oder den Dienst.
2. Kopieren Sie den Ordner `~/.config/Tauron/CelloManager` an einen sicheren Ort.
3. Starten Sie CelloManager wieder.

Die Daten gehören zu dem Benutzer, der CelloManager startet. Die automatischen Sicherungen vor Updates liegen darin im Ordner `Sicherungen`.

Ein Programm, das Daten zwischen Windows und Linux umzieht, gibt es nicht.

### Docker (Hinweise für die IT-Betreuung)

Ein fertiges Docker-Image gibt es nicht, und der Betrieb in Docker ist nicht getestet. Wer ein eigenes Image baut, sollte Folgendes beachten:

- **Image:** Nötig ist ein Linux für 64-Bit-Prozessoren von Intel oder AMD mit `libicu` und Zeitzonendaten (`tzdata`). Entpacken Sie das Linux-ZIP in einen eigenen Ordner, zum Beispiel `/app`. Der Startbefehl ist `["sh", "/app/cellomanager-starten.sh"]`. Verwenden Sie einen Benutzer ohne Root-Rechte, dem dieser Ordner gehört. Schriften für die PDF-Dateien sind nicht nötig.
- **Daten:** Legen Sie den Datenordner auf ein Volume und geben Sie ihn mit `DatabaseDirectory` an. Der Benutzer im Container muss dort schreiben dürfen. Ohne Volume sind die Daten weg, sobald der Container neu angelegt wird. Starten Sie nie zwei Container mit denselben Daten.
- **Aktualisieren:** Schalten Sie mit `Update__Enabled=false` die eingebaute Aktualisierung ab und tauschen Sie stattdessen das Image aus. Sonst startet ein neu angelegter Container wieder die alte Version. Halten Sie vor dem Austausch den Container an und sichern Sie den Datenordner, denn die automatische Sicherung entfällt dabei. Ein älteres Image kann mit den Daten einer neueren Version möglicherweise nicht mehr arbeiten.
- **Adresse:** CelloManager verwendet im Container den Port 5000. Tragen Sie den Namen des Docker-Rechners in `TrustedHosts__0` ein, sonst lehnt CelloManager Aufrufe über diesen Namen ab. Über die IP-Adresse geht es ohne Eintrag. Das Startskript zeigt den Namen des Containers an, nicht den des Docker-Rechners.
- **HTTPS:** Im Container lässt sich HTTPS nur über die Konfiguration einstellen, zum Beispiel mit `-e Https__Enabled=true -p 5001:5001`. Tragen Sie den Namen, den die Browser verwenden, in `TrustedHosts__0` ein, damit das Zertifikat für ihn gilt. Verwenden Sie diesen Namen und nicht die IP-Adresse: CelloManager kennt nur die Adressen des Containers, nicht die des Docker-Rechners.
- **Beenden:** Geben Sie CelloManager 90 Sekunden Zeit, um alles zu speichern. Docker bricht unter Linux sonst nach 10 Sekunden ab. In Docker Compose heißt die Einstellung `stop_grace_period: 90s`.
- **Meldungen:** `docker logs` zeigt nur die Meldungen des Startskripts. Das Protokoll liegt im Ordner `Log` neben dem Startskript; soll es erhalten bleiben, braucht es ein eigenes Volume.
- **Import:** Binden Sie den Importordner ein und tragen Sie seinen Pfad im Container in `Import__AllowedDirectories__0` ein.

Ein Beispiel; `mein-cellomanager`, der Rechnername und die Zeitzone sind anzupassen:

```sh
docker run -d --name cellomanager \
  -p 5000:5000 \
  -v cellomanager-daten:/daten \
  -e DatabaseDirectory=/daten \
  -e Update__Enabled=false \
  -e TrustedHosts__0=server-pc \
  -e TZ=Europe/Berlin \
  --stop-timeout 90 \
  mein-cellomanager
```

Auch in Docker gibt es keine Anmeldung. Rückmeldungen lassen sich in Docker nur lesen und abschicken, nicht bearbeiten. Machen Sie den Port nur im internen Netzwerk erreichbar.

### Aktualisieren

Das Update mit einem Klick funktioniert wie oben unter "Aktualisieren" beschrieben, im Terminal und als Dienst. Voraussetzung ist, dass CelloManager mit `cellomanager-starten.sh` gestartet wurde; der Dienst macht das von selbst.

So geht es von Hand:

1. Beenden Sie CelloManager und sichern Sie die Daten. Bei diesem Weg legt CelloManager keine automatische Sicherung an.
2. Laden Sie die neue Version herunter und entpacken Sie sie in den vorhandenen Ordner, zum Beispiel mit `unzip -o CelloManager-3.1.0-linux-x64.zip -d ~/CelloManager`.
3. Nutzen Sie den Dienst und enthält die neue Version eine geänderte `cellomanager.service`, kopieren Sie diese wie beim Einrichten, passen Sie bei Bedarf den Pfad an und führen Sie `systemctl --user daemon-reload` aus.
4. Starten Sie CelloManager.

## Hilfe bei Problemen

**"Das Programm fehlt im Ordner "Versionen""**
Meist wurde das ZIP nur geöffnet, aber nicht entpackt. Wiederholen Sie Schritt 4 unter "Installieren". Erscheint die Meldung danach wieder, hat vermutlich der Virenschutz Dateien entfernt.

**Ein Update ist fehlgeschlagen**
Den Grund nennt der Tab "Aktualisierung" in den Optionen. CelloManager läuft dann mit der vorherigen Version und den Daten von vor dem Update weiter. Prüfen Sie die Internetverbindung und den freien Speicherplatz und versuchen Sie es noch einmal. Bleibt der Fehler, geben Sie die Datei `update.txt` und die neueste andere Datei aus dem Ordner `Log` an Ihre IT-Betreuung weiter.

**"CelloManager wurde unerwartet beendet"**
Starten Sie den PC neu und versuchen Sie es noch einmal. Bleibt die Meldung, wenden Sie sich an Ihre IT-Betreuung.

**Am Server-PC funktioniert es, an anderen Rechnern nicht**
Prüfen Sie, ob die Firewall freigegeben ist und ob die Adresse mit `http://` beginnt. Mit `https://` und dem Port 5001 funktioniert sie nur, wenn HTTPS eingeschaltet ist (siehe "Verschlüsselter Zugriff (HTTPS)"). Hilft das nicht, verwenden Sie statt des Computernamens die IP-Adresse des Server-PCs, zum Beispiel `http://192.168.1.20:5000`. Sie steht in den Windows-Einstellungen unter "Netzwerk und Internet" bei den Eigenschaften der Verbindung als "IPv4-Adresse".

**Der Virenschutz meldet CelloManager oder Dateien fehlen plötzlich**
Schalten Sie den Virenschutz nicht ab und starten Sie das Programm nicht erneut. Notieren Sie den Namen der Meldung und wenden Sie sich an Ihre IT-Betreuung. Sie kann prüfen, ob es ein Fehlalarm ist.

**Andere Fehler**
Im Programmordner liegt der Ordner `Log`. Geben Sie die neueste Datei daraus an die Person weiter, die Ihnen hilft.

## Für IT-Betreuung und Entwicklung

- Technische Einstellungen (weitere Hostnamen, Importordner, Datenbankpfad, Aktualisierung abschalten): im ZIP die Datei `README.md` im Ordner `Versionen\<Nummer>`, im Quellcode `Src/CelloManager.UI.Hosting/README.md`
- Automatische Sicherung von Hand zurückholen: CelloManager beenden und die aktuellen Daten sichern. Im Datenordner `spools.db-wal`, `spools.db-shm`, `tasks.db-wal` und `tasks.db-shm` löschen, falls vorhanden. Dann `spools.db` und `tasks.db` aus dem gewünschten Unterordner von `Sicherungen` in den Datenordner kopieren, vorhandene Dateien ersetzen und CelloManager starten. Alles, was nach der Sicherung gebucht wurde, geht dabei verloren.
- Entwicklung: `AGENTS.md` und `Workflow.md` im Quellcode
- Änderungen je Version: `CHANGELOG.md` im Quellcode

## Lizenz

Copyright (C) Tauron1990

CelloManager ist freie Software. Sie dürfen das Programm unter den Bedingungen der GNU Affero General Public License, Version 3 (AGPL-3.0), nutzen, ändern und weitergeben. Es wird ohne jede Gewährleistung bereitgestellt, soweit das Gesetz es zulässt.

Den vollständigen Lizenztext enthält die Datei `LICENSE`, im ZIP im Ordner `Versionen\<Nummer>`. Die PDFs verwenden die mitgelieferte Schrift Liberation Sans; sie steht unter der SIL Open Font License 1.1, deren Text dort in der Datei `LICENSE-LiberationSans.txt` liegt. Der Quellcode steht unter https://github.com/Tauron1990/CelloManager.
