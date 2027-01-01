# Serverbetrieb und Zugriff

**Status:** implemented

## Ziel

CelloManager läuft ohne Administratorrechte auf einem PC mit Windows oder Linux und ist im ganzen Intranet per Browser erreichbar. Fremde Webseiten können es dabei nicht über den Browser eines Benutzers bedienen.

## Verhalten

Ein Doppelklick auf `CelloManager starten.cmd` öffnet ein Fenster mit den Adressen für diesen PC und für andere Rechner. Solange das Fenster offen ist, läuft der Server; wird es geschlossen, endet er. Unter Linux zeigt `cellomanager-starten.sh` die Adressen im Terminal; der Server läuft, bis das Skript mit Strg+C oder durch Schließen des Terminals beendet wird. Dort kann das Skript auch als Dienst des Benutzers laufen. Installation, Autostart, Firewall und Datensicherung beschreibt die Anleitung `LIESMICH.txt`, Versionen und Updates die [Automatische Aktualisierung](auto-update.md).

## Anforderungen

### Starten und Beenden

- **R1:** Das Startskript (`CelloManager starten.cmd`, unter Linux `cellomanager-starten.sh`) macht den Server auf Port 5000 im ganzen Netzwerk erreichbar. Direkt gestartet ist er ohne `--urls` nur am selben PC erreichbar.
- **R2:** Läuft CelloManager bereits, startet das Skript keinen zweiten Server, sondern nennt die Adresse. Im Dienst unter Linux gilt ein solcher Start als fehlgeschlagen.
- **R3:** Fehlt das Programm oder endet es unerwartet, bleibt das Fenster mit einer verständlichen Meldung offen. Unter Linux endet das Skript, ohne auf eine Eingabe zu warten; die Meldung steht im Terminal oder beim Dienst im Systemprotokoll.
- **R4:** Zusätzliche Argumente des Skripts gehen auf beiden Systemen an den Server.
- **R5:** Beim Beenden speichert der Server alle bereits angenommenen Änderungen.

### Zugriff

- **R6:** Alle Funktionen arbeiten über einfaches HTTP von anderen Rechnern, ohne Zertifikat.
- **R7:** Der Server antwortet nur unter IP-Adressen, `localhost`, dem Rechnernamen und `<Rechnername>.local`. Weitere Namen werden in `TrustedHosts` eingetragen, ohne `http://`, Port oder Platzhalter; ein ungültiger Eintrag verhindert den Start.
- **R8:** Ändernde Anfragen von fremden Webseiten werden abgelehnt. Ein anderer Port gilt als fremd. Lesende Aufrufe ändern nie etwas.
- **R9:** Andere Webseiten können die Anwendung verlinken, aber nicht einbetten.
- **R10:** Hinter einem Reverse Proxy kann die Anwendung unter einem Unterpfad laufen (`PathBase`).
- **R11:** `/health` meldet, ob der Server läuft.
- **R19:** Zusätzlich lässt sich HTTPS einschalten; siehe [Verschlüsselter Zugriff](https.md). Ohne diese Einstellung ändert sich nichts.

### Start der Oberfläche

- **R16:** Hat ein Browser die Programmdateien dieser Version noch nicht, läuft die Oberfläche zunächst auf dem Server und ist dadurch früher bedienbar. Währenddessen lädt der Browser die Dateien im Hintergrund. Ab dem nächsten Laden der Seite läuft die Oberfläche im Browser. Eine geöffnete Seite wechselt nicht.
- **R17:** Beide Arten verhalten sich gleich. Meldungen und Eingaben eines Browsers erscheinen nie in einem anderen.
- **R18:** Fremde Webseiten können keine Verbindung zu einer Oberfläche auf dem Server öffnen.

### Daten und Protokoll

- **R12:** Die Daten liegen beim Benutzer, der den Server startet: unter Windows in `%APPDATA%\Tauron\CelloManager`, unter Linux normalerweise in `~/.config/Tauron/CelloManager`. `DatabaseDirectory` wählt einen anderen Ordner, der bei Bedarf angelegt wird.
- **R13:** Ältere Datenbanken werden beim Start automatisch auf das aktuelle Schema gebracht.
- **R14:** Der Server pflegt seine Datenbankdateien jede Nacht und verkleinert sie bei Bedarf; siehe [Datenbankpflege](database-care.md).
- **R15:** Der Ordner `Log` enthält eine Datei je Tag; die letzten drei bleiben erhalten.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Aufruf unter einem nicht eingetragenen Namen | Abweisung mit Status 400 und Hinweis auf `TrustedHosts`; Warnung in den [Meldungen](message-log.md) |
| Ändernde Anfrage einer fremden Webseite | Abweisung mit Status 403 und Warnung in den Meldungen |
| Port 5000 ist belegt | Der Start scheitert; die Meldung des Startskripts nennt den Port als mögliche Ursache |
| Ein anderer Benutzer des PCs startet den Server | Er sieht einen eigenen, zunächst leeren Bestand |
| Unbekannte Adresse unter `/api` | Status 404 statt der Oberfläche |

## Abgrenzung

Keine Anmeldung: Jeder im Netzwerk, der die Adresse kennt, kann alles sehen und ändern. Ausnahme: [Rückmeldungen](feedback.md) lassen sich nur am Server-PC bearbeiten. Der Schutz vor fremden Webseiten ist keine Zugriffskontrolle; andere Programme können die Schnittstelle direkt nutzen. HTTPS ist freiwillig und keine Anmeldung (siehe [Verschlüsselter Zugriff](https.md)). Kein Betrieb im Internet, kein Windows-Dienst und nicht mehrere Server mit denselben Daten. Den Dienst des Benutzers unter Linux beschreibt die [Automatische Aktualisierung](auto-update.md).

## Entscheidungen

- Gewählt: einfaches HTTP als Standard, [HTTPS](https.md) nur als Zusatz. Verworfen: HTTPS als Pflicht. Grund: Im Intranet ist meist kein Zertifikat erhältlich, dem alle PCs ohne Einrichtung vertrauen.
- Gewählt: Start auf dem Server, danach im Browser (`InteractiveAuto`). Verworfen: nur im Browser, weil der erste Aufruf auf den ganzen Download wartet; nur auf dem Server, weil dann jede Eingabe eine Verbindung braucht und jede offene Seite den Server belastet.
- Gewählt: Die Seite wird nicht vorab auf dem Server gezeichnet. Grund: Theme und Browserfunktionen stehen dort noch nicht bereit, und alle Daten würden doppelt geladen.
- Gewählt: Startskript als Batchdatei. Verworfen: PowerShell. Grund: Bitdefender hat eine frühere PowerShell-Fassung in Quarantäne verschoben.

## Offene Fragen

Keine
