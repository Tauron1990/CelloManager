# Verschlüsselter Zugriff (HTTPS)

**Status:** implemented

## Ziel

Wer CelloManager betreibt, kann HTTPS einschalten. Dann kann im Netzwerk niemand mitlesen, und auch andere PCs können CelloManager als App installieren und in die Zwischenablage kopieren. Ohne diese Einstellung bleibt alles wie bisher: HTTP ohne Zertifikat.

## Verhalten

Der Tab „HTTPS“ in den Optionen (`options/https`) steht vor „Aktualisierung“. Ändern lässt er sich nur am [Server-PC](feedback.md#server-pc); alle anderen sehen Zustand, Adresse und Anleitung.

### Einschalten

1. Am Server-PC wählt man im Tab „Von CelloManager erstellen“ oder „Eigene Datei“ und klickt auf „HTTPS einschalten“.
2. Nach einer Rückfrage startet CelloManager kurz neu.
3. Der Tab zeigt die neue Adresse, zum Beispiel `https://BUERO-PC:5001`. Der Port muss wie bisher Port 5000 in der Firewall freigegeben werden.
4. An jedem anderen PC lädt man im Tab das Stammzertifikat herunter und trägt es nach der Anleitung einmalig als vertrauenswürdig ein. Bei einer eigenen Datei entfällt das, wenn die PCs ihr bereits vertrauen.
5. Sind alle PCs umgestellt, kann man am Server-PC HTTP für andere Rechner abschalten.

```text
┌ HTTPS ───────────────────────────────────────────────┐
│ Eingeschaltet                                        │
│ Adresse   https://BUERO-PC:5001                      │
│ Zertifikat  von CelloManager erstellt, gültig bis    │
│             01.04.2027, erneuert sich von selbst     │
│                                                      │
│ Diesen PC einrichten                                 │
│ [Stammzertifikat herunterladen]  ▸ Anleitung         │
│ Fingerabdruck  3A:91:…:C4                            │
│                                                      │
│ Nur am Server-PC:                                    │
│ [x] Andere Rechner dürfen auch HTTP verwenden        │
│ [Zertifikat ändern]  [HTTPS ausschalten]             │
└──────────────────────────────────────────────────────┘
```

### Altes Lesezeichen nach dem Abschalten von HTTP

```text
┌──────────────────────────────────────────────────────┐
│ CelloManager ist nur noch verschlüsselt erreichbar   │
│ Neue Adresse:  https://BUERO-PC:5001                 │
│ Zeigt der Browser dort eine Warnung, richten Sie     │
│ diesen PC einmalig ein:                              │
│ [Stammzertifikat herunterladen]   Anleitung …        │
└──────────────────────────────────────────────────────┘
```

## Anforderungen

### Grundsätze

- **R1:** HTTPS ist ausgeschaltet, bis es jemand einschaltet. Ausgeschaltet verhält sich CelloManager genau wie bisher.
- **R2:** Jede Funktion arbeitet auch über HTTP. HTTPS bringt nur die Verschlüsselung und die Browserfunktionen, die eine sichere Verbindung verlangen.
- **R3:** HTTPS läuft zusätzlich zu HTTP auf einem eigenen Port, normalerweise 5001, und ist im selben Netzwerk erreichbar wie HTTP. CelloManager leitet nie automatisch von HTTP zu HTTPS um und weist Browser nicht an, sich HTTPS zu merken (kein HSTS).
- **R4:** Über HTTPS gelten dieselben Schutzregeln wie über HTTP: erlaubte Rechnernamen, Abwehr fremder Webseiten einschließlich der Verbindung zur Oberfläche auf dem Server und die Erkennung des Server-PCs.
- **R28:** Vertraut ein Browser dem Zertifikat nicht und der Benutzer übergeht die Warnung, arbeitet CelloManager über HTTPS mit allen Funktionen, die es auch über HTTP hat, einschließlich Live-Meldungen und der Oberfläche auf dem Server.
- **R5:** Ein Problem mit HTTPS verhindert nie den Start und führt nie dazu, dass ein Update zurückgenommen wird. Am Server-PC bleibt CelloManager immer über HTTP erreichbar.

### Zertifikat von CelloManager

- **R6:** CelloManager erstellt ein Stammzertifikat (10 Jahre gültig) und damit das Zertifikat des Servers (90 Tage gültig). Letzteres gilt für `localhost`, den Rechnernamen, `<Rechnername>.local`, die Namen aus `TrustedHosts` und die privaten IP-Adressen des Servers.
- **R7:** Das Stammzertifikat ist technisch auf diese Namen und auf private IP-Adressen beschränkt. Es kann keine Internetseiten bestätigen.
- **R8:** Das Zertifikat des Servers wird 30 Tage vor dem Ablauf und bei einer neuen IP-Adresse ohne Neustart erneuert. An den PCs ist dafür nichts zu tun.
- **R9:** Ändert sich der Rechnername oder kommt ein Name in `TrustedHosts` dazu, den das Stammzertifikat nicht abdeckt, nennt der Tab das. Die übrigen Adressen funktionieren weiter.
- **R10:** „Neues Stammzertifikat erstellen“ am Server-PC ersetzt es nach einer Rückfrage. Sie sagt, dass danach alle PCs neu einzurichten sind.
- **R11:** Das Stammzertifikat lässt sich im Tab und auf der Hinweisseite (R18) herunterladen, immer ohne privaten Schlüssel. Beide zeigen den Fingerabdruck. Die Anleitung erklärt die Einrichtung für Windows ohne Administratorrechte und fordert auf, den Fingerabdruck mit der Anzeige am Server-PC zu vergleichen.

### Eigene Datei

- **R12:** Möglich sind eine PFX-Datei (`.pfx`, `.p12`), auch mit Passwort, oder eine PEM-Datei mit eigener Schlüsseldatei. Angegeben wird der Pfad auf dem Server-PC; die Datei bleibt dort liegen.
- **R13:** Vor dem Speichern prüft der Server, ob die Datei lesbar ist, einen privaten Schlüssel enthält, für einen Server bestimmt ist und nicht abgelaufen ist. Sonst wird nichts geändert, und der Grund steht am Feld. Deckt das Zertifikat den Rechnernamen nicht ab, erscheint nur ein Hinweis.
- **R14:** Wird die Datei durch eine neue ersetzt, gilt sie spätestens nach einer Minute ohne Neustart. Ist die neue unbrauchbar, gilt die bisherige bis zum nächsten Neustart weiter, und der Tab nennt den Grund.
- **R15:** Ab 30 Tagen vor dem Ablauf steht in allen Browsern oben auf jeder Seite ein Hinweis mit dem Datum. Ein abgelaufenes Zertifikat wird weiter verwendet: Die Verbindung bleibt verschlüsselt, aber die Browser warnen. Der Hinweis gilt ebenso, wenn die Erneuerung nach R8 nicht gelingt oder das Stammzertifikat abläuft.

### HTTP für andere Rechner abschalten

- **R16:** Der Schalter „Andere Rechner dürfen auch HTTP verwenden“ ist anfangs an. Er lässt sich nur ausschalten, während HTTPS läuft, wirkt sofort und lässt sich am Server-PC jederzeit wieder einschalten.
- **R17:** Ist er aus, antwortet der Server anderen Rechnern über HTTP nur noch mit der Hinweisseite, dem Stammzertifikat und `/health`. Alles andere wird abgelehnt, auch die Schnittstelle, Live-Meldungen und die Oberfläche auf dem Server. Zugriffe über einen Proxy gelten als andere Rechner.
- **R18:** Die Hinweisseite nennt die neue Adresse, bietet das Stammzertifikat samt Anleitung an und enthält keine Daten aus CelloManager.
- **R19:** Ist HTTPS gestört, bleibt HTTP für andere Rechner abgeschaltet. Die Hinweisseite sagt dann, dass die Störung am Server-PC zu beheben ist.
- **R20:** Wird HTTPS ausgeschaltet, ist HTTP wieder für alle erlaubt. Die Rückfrage sagt das.

### Einstellungen

- **R21:** HTTPS einschalten oder ausschalten und den Port ändern wirkt nach einem Neustart. Wurde CelloManager mit dem Startskript gestartet, startet es nach der Rückfrage selbst neu; sonst bittet der Tab darum, es von Hand neu zu starten. Alles andere wirkt ohne Neustart.
- **R22:** Dieselben Einstellungen gibt es wie üblich in der `appsettings.json` neben dem Startskript, als Umgebungsvariable und als Argument: `Https:Enabled`, `Https:Port`, `Https:CertificateFile`, `Https:KeyFile`, `Https:Password` und `Https:AllowHttp`. Ohne `Https:CertificateFile` erstellt CelloManager das Zertifikat selbst.
- **R23:** Ist dort mindestens eine dieser Einstellungen angegeben, gelten nur sie. Der Tab zeigt sie ohne Passwort, lässt sich nicht ändern und sagt, warum. Die Angaben aus dem Tab bleiben gespeichert.
- **R24:** Zertifikate und Einstellungen aus dem Tab liegen im Datenordner und überstehen Updates.
- **R25:** Private Schlüssel und Passwörter erscheinen nie in einer Antwort an einen Browser oder im Protokoll. Ein gespeichertes Passwort zeigt der Tab nur als „gesetzt“. Auf dem Server kann sie nur der Benutzer lesen, der CelloManager betreibt (und Administratoren).
- **R26:** Der Server lehnt Änderungen ab, die nicht vom Server-PC kommen. Im Container gibt es keinen Server-PC; dort gelten nur die Einstellungen nach R22.
- **R27:** `LIESMICH.txt` beschreibt Einschalten, Firewall, Einrichtung der PCs unter Windows, Linux und Android, das Abschalten von HTTP, eine eigene Datei und den Betrieb im Container.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Datei fehlt, Passwort falsch oder kein privater Schlüssel beim Start | Der Server startet nur mit HTTP; Grund im Tab und als Fehler in den [Meldungen](message-log.md); es gilt R19 |
| Der HTTPS-Port ist belegt | Ebenso |
| `Https:Enabled` oder eine andere Angabe nach R22 hat einen ungültigen Wert, zum Beispiel `ja` | Der Server startet nicht, damit niemand HTTPS irrtümlich für eingeschaltet hält |
| Der PC vertraut dem Zertifikat nicht | Der Browser warnt, und es gilt R28. Die Verbindung ist verschlüsselt, aber der Browser prüft nicht, ob am anderen Ende wirklich der Server steht. Die Installation als App mit Offline-Start fehlt, das Laden kann länger dauern, und der Browser fragt von Zeit zu Zeit erneut. Verbietet die Firma das Übergehen der Warnung, geht HTTPS erst mit vertrautem Zertifikat |
| Das Stammzertifikat fehlt oder ist beschädigt | Es wird nicht stillschweigend ersetzt: HTTPS gilt als gestört, der Tab bietet R10 an. Ohne Browser am Server-PC hilft es, den Ordner `Https` im Datenordner zu löschen |
| Zwei Browser am Server-PC ändern die Einstellungen | Der letzte Speichervorgang gilt; beide zeigen danach denselben Stand |
| HTTP wird abgeschaltet, während andere darüber arbeiten | Geöffnete Seiten verlieren die Verbindung, nicht gespeicherte Eingaben gehen verloren. Die Rückfrage sagt das |
| Eine Version ohne diese Funktion wird wieder installiert | Sie kennt die Einstellungen nicht und ist über HTTP für alle erreichbar |

## Daten

- Unterordner `Https` im Datenordner: Stammzertifikat, Zertifikat des Servers, private Schlüssel und die Einstellungen aus dem Tab. Die automatischen Sicherungen vor Updates enthalten ihn nicht. Eine von Hand kopierte Sicherung des Datenordners enthält private Schlüssel und gehört an einen geschützten Ort.
- Der Browser behandelt die HTTPS-Adresse als neue Webseite. Die Auswahl des [Themes](theme-selection.md) ist dort einmal neu zu treffen.

## Abgrenzung

- Kein Bezug von Zertifikaten aus dem Internet (zum Beispiel Let's Encrypt) und keine automatische Verteilung an die PCs.
- HTTPS ist keine Anmeldung: Jeder im Netzwerk kann CelloManager weiterhin bedienen. Der Betrieb im Internet bleibt ausgeschlossen.
- Die Startskripte zeigen weiterhin nur die HTTP-Adressen. Die HTTPS-Adresse steht im Tab und auf der Hinweisseite.

## Entscheidungen

- Gewählt: HTTPS als Zusatz. Verworfen: HTTPS als Pflicht. Grund: Im Intranet ist meist kein Zertifikat zu bekommen, dem alle PCs ohne Einrichtung vertrauen.
- Gewählt: eigene Datei oder ein von CelloManager erstelltes Zertifikat. Verworfen: nur eine eigene Datei. Grund: Ohne Firmenzertifikat bräuchte man ein weiteres Werkzeug.
- Gewählt: Stammzertifikat mit kurzlebigem Serverzertifikat. Verworfen: ein einzelnes langlebiges Zertifikat. Grund: Sonst müsste bei jeder neuen IP-Adresse und bei jedem Ablauf jeder PC neu eingerichtet werden. Die Beschränkung nach R7 begrenzt den Schaden durch einen gestohlenen Schlüssel auf das eigene Netzwerk.
- Gewählt: HTTP bleibt und lässt sich für andere Rechner abschalten. Verworfen: HTTP entfällt sofort. Grund: PCs können nach und nach umsteigen.
- Gewählt: Bei gestörtem HTTPS bleibt abgeschaltetes HTTP abgeschaltet. Verworfen: ersatzweise wieder öffnen. Grund: Niemand soll unbemerkt unverschlüsselt arbeiten.
- Gewählt: Ein abgelaufenes eigenes Zertifikat wird weiter verwendet. Verworfen: HTTPS abschalten. Grund: Die Verbindung bleibt verschlüsselt, und Lesezeichen und installierte Apps funktionieren weiter.
- Gewählt: Einstellung im Tab am Server-PC und in der Datei. Grund: Der Tab ist bequem, die Datei geht auch ohne Browser am Server.
- Gewählt: Hinweisseite auf der alten Adresse. Verworfen: keine Antwort. Grund: Ratlose Kollegen und neue PCs finden so den Weg.

## Offene Fragen

Keine
