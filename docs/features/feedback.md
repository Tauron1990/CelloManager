# Rückmeldungen

**Status:** implemented

## Ziel

Kollegen melden Fehler und Wünsche direkt in CelloManager, statt sie mündlich weiterzugeben. Alle sehen, was schon gemeldet ist und wie es damit steht. Wer CelloManager betreut, bearbeitet die Rückmeldungen am PC, auf dem der Server läuft (im Folgenden „Server-PC“), und gibt ihren Text bei Bedarf an Claude weiter.

## Verhalten

### Melden

Im Menü steht auf jeder Seite „Melden“. Es öffnet ein Formular über der aktuellen Seite; Eingaben auf der Seite bleiben erhalten.

```text
┌ Melden ──────────────────────────────────────┐
│ ( • ) Fehler   (   ) Wunsch                  │
│ Was ist passiert?                            │
│ [                                          ] │
│ Name (freiwillig)  [                       ] │
│ Alle im Netzwerk können die Rückmeldung      │
│ lesen. Bitte keine Kundendaten eintragen.    │
│ ▸ Technische Angaben, die mitgehen           │
│ [Abschicken]  [Abbrechen]                    │
└──────────────────────────────────────────────┘
```

Nach „Abschicken“ schließt sich das Formular, und eine Einblendung bestätigt den Eingang.

### Ansehen

Der Menüpunkt „Rückmeldungen“ steht vor „Optionen“ und zeigt daneben die Zahl der neuen Rückmeldungen, zum Beispiel „Rückmeldungen (2)“. Die Seite hat die Tabs „Offen“ und „Abgeschlossen“. Ohne Einträge steht dort ein Hinweis.

```text
┌ Fehler · Neu ───────────────── 01.01.2027 07:40 ┐
│ „Bestellen“ bleibt grau, obwohl Folien fehlen.  │
│ Petra                                           │
│ ▸ Technische Angaben                            │
│ [Bearbeiten]  [Text anzeigen]  [Löschen]        │  ← nur am Server-PC
└─────────────────────────────────────────────────┘
┌ Wunsch · Angenommen ────────── 28.12.2026 11:05 ┐
│ Größere Schrift auf der Folienkarte             │
│ Antwort: Kommt mit der nächsten Version.        │
└─────────────────────────────────────────────────┘
```

### Bearbeiten und weitergeben

Am Server-PC öffnet „Bearbeiten“ ein Formular mit Stand und Antwort. „Text anzeigen“ zeigt die Rückmeldung groß an, damit sie sich mit der Claude-App fotografieren lässt:

```text
┌──────────────────────────────────────────────┐
│ FEHLER · Version 3.2.0 · Seite Bestellungen  │
│                                              │
│ „Bestellen“ bleibt grau, obwohl Folien       │
│ fehlen.                                      │
│                                              │
│ Letzte Meldungen:                            │
│ 07:38 Server, Warnung: …                     │
│                                              │
│ [Text bearbeiten]  [Kopieren]  [Schließen]   │
└──────────────────────────────────────────────┘
```

## Anforderungen

### Melden

- **R1:** „Melden“ ist auf jeder Seite über das Menü erreichbar und öffnet das Formular, ohne die Seite zu verlassen. In schmalen Fenstern schließt sich dabei das Menü.
- **R2:** Art („Fehler“ oder „Wunsch“, vorbelegt mit „Fehler“) und Text sind Pflicht. Der Text hat höchstens 4000 Zeichen, der freiwillige Name höchstens 50. Fehler stehen am Feld und sperren „Abschicken“. Der Server prüft erneut.
- **R3:** Mit der Rückmeldung gehen automatisch mit: Zeitpunkt, Version, Titel und Adresse der Seite ohne den Namen des Servers, Browser und Betriebssystem sowie die fünf neuesten [Meldungen](message-log.md) von Browser und Server, je höchstens 200 Zeichen. Das Formular zeigt sie vor dem Abschicken vollständig an.
- **R4:** Das Formular weist darauf hin, dass alle im Netzwerk die Rückmeldung lesen können.
- **R5:** Eine abgeschickte Rückmeldung hat den Stand „Neu“. Art, Text, Name und technische Angaben lassen sich danach nicht mehr ändern.

### Liste

- **R6:** Die Seite „Rückmeldungen“ hat die Adresse `feedback`. „Offen“ enthält die Stände „Neu“ und „Angenommen“, „Abgeschlossen“ die Stände „Erledigt“ und „Abgelehnt“. Sortiert wird nach dem Eingang, die neuesten zuerst.
- **R7:** Jede Rückmeldung zeigt Art, Stand, Zeitpunkt, Text, Name und Antwort, soweit vorhanden. Die technischen Angaben lassen sich aufklappen.
- **R8:** Das Menü zeigt in allen Browsern die Zahl der Rückmeldungen mit dem Stand „Neu“. Bei 0 entfällt sie.
- **R9:** Neue, geänderte und gelöschte Rückmeldungen erscheinen in allen Browsern ohne Neuladen.

### Server-PC

- **R10:** Nur am Server-PC lassen sich Stand und Antwort ändern, Rückmeldungen löschen, der Text groß anzeigen und die Frist (R18) ändern. In allen anderen Browsern fehlen die Knöpfe dafür; die Frist ist dort nur lesbar.
- **R11:** Als Server-PC gilt ein Zugriff, dessen Verbindung vom selben Rechner kommt, gleich ob über `localhost`, den Rechnernamen oder eine eigene IP-Adresse. Angaben des Browsers, zum Beispiel der Name in der Adresszeile, zählen nicht.
- **R12:** Zugriffe, die ein Proxy weitergeleitet hat, gelten nie als Server-PC, auch wenn der Proxy auf demselben Rechner läuft.
- **R13:** Der Server prüft R10 bei jeder Änderung selbst, unabhängig davon, ob die Oberfläche im Browser oder auf dem Server läuft ([Serverbetrieb](server-operation.md), R16). Ein unerlaubter Versuch ändert nichts, wird mit dem Status 403 abgelehnt und im Serverprotokoll vermerkt.

### Bearbeiten und weitergeben

- **R14:** Jeder Stand lässt sich in jeden anderen ändern. Die Antwort ist freiwillig, hat höchstens 1000 Zeichen und lässt sich später ändern oder leeren.
- **R15:** „Löschen“ fragt vorher nach und ist endgültig.
- **R16:** „Text anzeigen“ zeigt Art, Version, Seite, Text und die letzten Meldungen in großer schwarzer Schrift auf weißem Grund, auch im dunklen Design. Der Name des Kollegen ist nie enthalten. Der Text lässt sich dort vor dem Fotografieren oder Kopieren ändern; die Rückmeldung selbst bleibt unverändert, und die Änderung geht beim Schließen verloren.
- **R17:** „Kopieren“ legt genau den angezeigten Text in die Zwischenablage und bestätigt das. Steht sie nicht zur Verfügung, fehlt der Knopf; der Text lässt sich dann markieren.

### Aufbewahrung

- **R18:** Abgeschlossene Rückmeldungen werden nach einer Frist automatisch gelöscht. Sie steht in den Optionen im Tab „Cello Manager“, ist eine ganze Zahl von 1 bis 120 Monaten und beträgt ohne gespeicherten Wert 24 Monate. Offene Rückmeldungen werden nie automatisch gelöscht.
- **R19:** Die Frist beginnt, wenn eine offene Rückmeldung abgeschlossen wird. Ein Wechsel zwischen „Erledigt“ und „Abgelehnt“ oder eine neue Antwort ändert sie nicht. Wird die Rückmeldung wieder geöffnet, beginnt die Frist erst mit dem nächsten Abschluss neu.
- **R20:** Der Server löscht einmal täglich, was nach der dann gespeicherten Frist abgelaufen ist. War er zur vorgesehenen Zeit aus, holt er den Lauf nach dem Start einmal nach.
- **R21:** Würden durch eine kürzere Frist vorhandene Rückmeldungen ablaufen, nennt „Speichern“ zuerst ihre Zahl und fragt nach.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Das Abschicken scheitert, zum Beispiel ohne Verbindung | Eine Einblendung meldet es; das Formular bleibt mit allen Eingaben offen |
| Doppelter Klick auf „Abschicken“ | Es entsteht nur eine Rückmeldung |
| Eine Rückmeldung wird gelöscht, während sie am Server-PC in einem anderen Browser bearbeitet wird | „Speichern“ meldet, dass es sie nicht mehr gibt; sie entsteht nicht neu |
| Zwei Browser am Server-PC ändern dieselbe Rückmeldung | Der letzte Speichervorgang gilt |
| Text mit Zeilenumbrüchen, HTML oder Sonderzeichen | Er erscheint überall genau wie eingegeben und wird nie ausgeführt |
| Der Text passt in der großen Anzeige nicht auf den Bildschirm | Die Anzeige lässt sich scrollen; zum Fotografieren kann der Text gekürzt werden |
| Betrieb im Container oder hinter einem Proxy | Lesen und Melden funktionieren; Ändern ist gesperrt, und ein Hinweis auf der Seite nennt den Grund |
| Ältere Datenbank ohne Rückmeldungen | Sie wird beim Start erweitert; vorhandene Daten bleiben unverändert |

## Daten

Gespeichert werden je Rückmeldung Art, Text, Name, Zeitpunkt, technische Angaben, Stand, Antwort und Zeitpunkt des Abschlusses, dazu die Frist. Alles liegt in der Datenbank auf dem Server und ist für alle im Netzwerk lesbar. CelloManager sendet nichts davon nach außen; erst wer den Text fotografiert oder kopiert, gibt ihn weiter.

## Abgrenzung

Keine Anmeldung, keine Screenshots oder andere Anhänge, keine Kommentare der Kollegen zu einer Rückmeldung und kein Zurückziehen durch sie. Keine Übergabe an GitHub oder per E-Mail. Keine Suche und keine Filter. Die Rückmeldungen gehören nicht zum [Datenexport](data-transfer.md). Weitere PCs lassen sich nicht zum Bearbeiten freigeben.

Der Schutz gilt für den PC, nicht für die Person: Wer am Server-PC sitzt, kann alles ändern.

## Entscheidungen

- Gewählt: Rückmeldungen bleiben in CelloManager. Verworfen: GitHub-Issues, vom Server oder über eine ausgefüllte Seite angelegt. Grund: Das Repository ist öffentlich, die Kollegen haben kein Konto, und der Server bräuchte einen geheimen Schlüssel.
- Gewählt: Ändern nur am Server-PC. Verworfen: Passwort. Grund: Die Verbindung ist unverschlüsselt, es ließe sich mitlesen. Verworfen: weitere PCs nach ihrer Adresse freigeben. Grund: Am Server-PC wird ohnehin gearbeitet.
- Gewählt: Alle sehen Stand und Antwort. Verworfen: nur eine Bestätigung. Grund: Doppelte Meldungen und Nachfragen entfallen.
- Gewählt: große Anzeige zum Fotografieren und „Kopieren“. Verworfen: QR-Code. Grund: Claude liest Text auf einem Foto zuverlässiger.
- Gewählt: „Rückmeldungen“. Verworfen: „Meldungen“. Grund: So heißt schon die Seite mit Warnungen und Fehlern.
- Gewählt: einstellbare Frist. Verworfen: unbegrenzt aufbewahren oder von Hand löschen. Grund: Die Liste soll ohne Pflege übersichtlich bleiben.
- Gewählt: EverTask für das tägliche Löschen, als eine Aufgabe, die später auch erledigte Aufträge der geplanten Auftragsplanung übernimmt; deren Frist bleibt getrennt. Verworfen: eigener Hintergrunddienst. Grund: EverTask speichert den Zeitplan und holt verpasste Läufe nach.

## Offene Fragen

Keine
