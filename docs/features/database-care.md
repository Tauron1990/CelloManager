# Datenbankpflege

**Status:** implemented

## Ziel

Gelöschte Daten lassen in den Datenbankdateien leeren Platz zurück, und ohne Pflege werden Abfragen mit der Zeit langsamer. Der Server kümmert sich darum jede Nacht selbst und schreibt eine Datei nur dann neu, wenn es sich lohnt. Wer nicht warten will, sieht in den Optionen den möglichen Gewinn und verkleinert die Dateien mit einem Klick.

## Verhalten

Jede Nacht um 3 Uhr löscht der Server zuerst abgelaufene Daten ([Rückmeldungen](feedback.md), R20, und [Aufträge](jobs.md), R27). Danach aktualisiert er die Statistik, mit der SQLite schnelle Abfragen plant (`PRAGMA optimize`), und prüft, ob sich das Verkleinern (`VACUUM`) lohnt. Davon ist in der Oberfläche nichts zu sehen.

In den Optionen steht im Tab „Allgemein“ unter den Angaben zum Programm ein eigener Rahmen:

```text
┌──────────────────────────────────────────────┐
│ Datenbankpflege                              │
│ Der Server prüft jede Nacht, ob sich das     │
│ Verkleinern der Datenbanken lohnt.           │
│                                              │
│ Größe aller Datenbanken: 4,2 MB              │
│ Davon leer: etwa 0,9 MB (21 %)               │
│                                              │
│ [Jetzt verkleinern]                          │
│                                              │
│ ✓ Die Datenbanken sind jetzt 0,9 MB kleiner. │
└──────────────────────────────────────────────┘
```

1. Beim Öffnen der Optionen misst der Server die Dateien. Bis das Ergebnis da ist, ist der Knopf gesperrt.
2. „Jetzt verkleinern“ startet sofort und ohne Rückfrage, weil keine Daten verloren gehen. Solange es läuft, ist der Knopf in allen Browsern gesperrt und der Rahmen sagt, dass verkleinert wird.
3. Danach zeigen alle offenen Browser die neuen Werte. Der Browser, in dem geklickt wurde, nennt zusätzlich den Gewinn oder den Grund, warum es nicht ging.

## Anforderungen

### Umfang

- **R1:** Die Pflege gilt für alle Datenbanken des Servers, heute `spools.db` und `tasks.db`. Kommt später eine Datenbank hinzu, gehört sie ohne weitere Entscheidung dazu.
- **R2:** Jede Datenbank wird einzeln geprüft und behandelt. Ein Fehler bei einer verhindert die Pflege der anderen nicht.

### Nächtlicher Lauf

- **R3:** Einmal täglich um 3 Uhr, nach dem Löschen abgelaufener Daten, läuft für jede Datenbank `PRAGMA optimize`. War der Server zu dieser Zeit aus, holt er den Lauf nach dem Start einmal nach.
- **R4:** Im selben Lauf wird eine Datenbank verkleinert, wenn mehr als ein Viertel ihrer Datei leer ist. Bei genau einem Viertel geschieht nichts.
- **R5:** Scheitert das Löschen abgelaufener Daten, läuft die Pflege trotzdem.

### Verkleinern

- **R6:** Verkleinert wird nur, wenn auf dem Laufwerk der Datenbank mindestens doppelt so viel Platz frei ist, wie die Datei groß ist. Das gilt auch für den Knopf.
- **R7:** Verkleinert wird nur, wenn keine andere Hintergrundarbeit läuft. Dazu zählen das Löschen abgelaufener Daten, das Einspielen eines Updates und eine bereits laufende Pflege. Der nächtliche Lauf lässt das Verkleinern dann bis zur nächsten Nacht aus; der Knopf nennt den Grund.
- **R8:** Buchungen und andere Änderungen während des Verkleinerns warten, bis es fertig ist. Sie gehen nicht verloren und melden keinen Fehler.
- **R9:** Nach dem Verkleinern ist die Datei auf der Platte tatsächlich kleiner, nicht erst nach einem Neustart.

### Anzeige und Knopf

- **R10:** Der Rahmen „Datenbankpflege“ steht in den Optionen im Tab „Allgemein“ unter den Angaben zum Programm. Jeder Benutzer kann den Knopf bedienen.
- **R11:** Angezeigt werden die Größe aller Datenbanken zusammen und der leere Platz darin als Größe und in Prozent. Der leere Platz ist als ungefährer Wert gekennzeichnet, weil der wirkliche Gewinn etwas höher sein kann.
- **R12:** Der Knopf verkleinert alle Datenbanken, auch wenn höchstens ein Viertel leer ist. Ist gar nichts leer, sagt der Rahmen, dass sich das Verkleinern nicht lohnt; der Knopf bleibt bedienbar.
- **R13:** Nach dem Klick nennt der Rahmen den erreichten Gewinn. Ging es bei einer Datenbank nicht, nennt er sie und den Grund.
- **R14:** Die Werte werden beim Öffnen der Optionen und nach jeder Pflege neu gemessen, nicht laufend.

### Bisheriger Jahreslauf

- **R15:** Der jährliche Termin entfällt. In bestehenden Installationen wird er beim ersten Start der neuen Version entfernt, ohne noch einmal zu laufen und ohne eine Fehlermeldung zu hinterlassen.

### Protokoll

- **R16:** Der Server protokolliert jedes Verkleinern mit der Datenbank und dem Gewinn. Fehler und ein nächtliches Verkleinern, das wegen Platzmangels ausfällt, erscheinen als Fehler oder Warnung in den [Meldungen](message-log.md).

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Zwei Browser klicken fast gleichzeitig | Es läuft nur ein Verkleinern; der zweite Browser erfährt, dass es schon läuft |
| Zu wenig freier Platz nach dem Klick | Nichts ändert sich; der Rahmen nennt den benötigten und den freien Platz |
| Der freie Platz lässt sich nicht ermitteln, zum Beispiel auf einem Netzlaufwerk | Er gilt als ausreichend, wie beim Update; reicht er doch nicht, bleibt die Datenbank unverändert und der Fehler wird gemeldet |
| Der Server wird während des Verkleinerns beendet oder stürzt ab | Die Daten bleiben vollständig; die nächste Pflege beginnt von vorn |
| Die Verbindung bricht nach dem Klick ab | Das Verkleinern läuft auf dem Server zu Ende; nach der Wiederverbindung stehen die neuen Werte da |
| Die Dateien lassen sich nicht messen | Der Rahmen sagt das statt falsche Werte zu zeigen; der Knopf bleibt gesperrt |

## Abgrenzung

Keine Einstellung für Uhrzeit, Häufigkeit oder Grenze. Keine Sicherung und keine Prüfung auf beschädigte Dateien. Die Sicherungen des Updates und die alte Datenbank `App.db` werden nicht gepflegt. Welche Daten gelöscht werden, regeln die jeweiligen Funktionen.

## Entscheidungen

- Gewählt: Verkleinern nach Bedarf. Verworfen: fester Termin einmal im Jahr. Grund: Er schreibt die Dateien auch ohne Gewinn neu und kommt nach großen Löschungen zu spät.
- Gewählt: täglich, zusammen mit dem Löschen abgelaufener Daten. Verworfen: wöchentlich. Grund: Ohne Bedarf kostet der Lauf fast nichts, und nach dem Löschen ist am ehesten Platz frei.
- Gewählt: Der Knopf übergeht die Grenze von einem Viertel. Verworfen: dieselbe Grenze wie nachts. Grund: Der Knopf wäre fast immer gesperrt, weil der nächtliche Lauf vorher aufräumt.
- Gewählt: Tab „Allgemein“. Verworfen: Tab „Cello Manager“ und ein eigener Tab.
- Gewählt: Jeder Benutzer darf verkleinern. Verworfen: nur am PC des Servers wie bei den Rückmeldungen. Grund: Es gehen keine Daten verloren, und auch das folgenreichere Update darf jeder auslösen.
- Gewählt: `VACUUM`. Verworfen: das automatische Verkleinern von SQLite (`auto_vacuum`). Grund: Es kostet bei jedem Löschen Zeit, und vorhandene Dateien müssten dafür trotzdem einmal neu geschrieben werden.

## Offene Fragen

Keine
