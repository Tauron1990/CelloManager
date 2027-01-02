# Live-Aktualisierung

**Status:** implemented

## Ziel

Alle Benutzer sehen denselben aktuellen Stand, ohne die Seite neu zu laden, auch nach einer Unterbrechung der Verbindung.

## Verhalten

Jede geöffnete Anwendung hält eine Verbindung zum Server. Ändert jemand etwas, erscheint das sofort in allen Browsern. Reißt die Verbindung ab, erscheint eine Warnung; der letzte Stand bleibt sichtbar. Die Anwendung verbindet sich selbst wieder und zeigt danach den aktuellen Stand. Beim ersten Aufruf läuft die Oberfläche noch auf dem Server ([Serverbetrieb](server-operation.md), R16); dann gelten R9 und R10.

## Anforderungen

- **R1:** Live übertragen werden Folien, Kategorien, Anzahl der Folien, Gesamtwert, offene Bestellungen, die Möglichkeit zu bestellen, die Einstellungen der Bestell-E-Mail, die E-Mail-Vorlagen, Servermeldungen und der Stand der Aktualisierung.
- **R2:** Nach dem Verbinden erhält der Browser den vollständigen aktuellen Stand, danach nur Änderungen.
- **R3:** Auch die eigenen Änderungen erscheinen erst, wenn der Server sie gespeichert hat. Die Oberfläche nimmt kein Ergebnis vorweg.
- **R4:** Der Server sendet alle 10 Sekunden ein Lebenszeichen. Kommt 30 Sekunden lang nichts an, gilt die Verbindung als unterbrochen.
- **R5:** Neue Versuche folgen nach 1, 2, 4, 8 und 16 Sekunden, danach alle 30 Sekunden ohne Obergrenze.
- **R6:** Je Unterbrechung gibt es genau eine Warnung, auch wenn viele Versuche scheitern. Die Wiederherstellung wird nicht gemeldet.
- **R7:** Während der Unterbrechung bleiben die Daten sichtbar. Mit der neuen Verbindung werden sie ersetzt; inzwischen Gelöschtes verschwindet dann.
- **R8:** Die Verbindung funktioniert über einfaches HTTP von anderen Rechnern.
- **R9:** Läuft die Oberfläche auf dem Server, sperrt ein Dialog bei einer Unterbrechung die Bedienung und nennt die Zeit bis zum nächsten Versuch. Er ersetzt die Warnung aus R6 und erscheint nicht unter „Meldungen“. Die Daten dahinter bleiben sichtbar, die Versuche folgen R5; der erste kommt sofort.
- **R10:** Kennt der Server die Oberfläche nach der Unterbrechung noch, geht es ohne Verlust von Eingaben weiter. Andernfalls, etwa nach einem Neustart, lädt sich die Seite selbst neu; nicht gespeicherte Eingaben entfallen.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Der Benutzer bucht oder speichert während der Unterbrechung | Die Aktion schlägt mit einer Einblendung fehl; sie wird nicht nachgeholt |
| Der Server antwortet nicht auf eine Anfrage | Nach 10 Sekunden wird sie als Fehler gemeldet. Der Server kann sie trotzdem ausgeführt haben |
| Der Server sendet unlesbare Daten | Sie werden gemeldet und übersprungen; die Verbindung bleibt bestehen |
| Der Server wird beendet | Die Verbindungen enden sofort und verzögern das Beenden nicht |
| Der Server läuft nach dem Verbinden in einer anderen Version | Siehe [Automatische Aktualisierung](auto-update.md), R19 |
| Die Anwendung ist in vielen Tabs desselben Browsers geöffnet | Jeder Tab belegt dauerhaft eine der wenigen Verbindungen, die ein Browser je Server zulässt. Sind alle belegt, laden weitere Tabs nicht |

## Daten

Übertragen wird nur vom Server zum Browser. Der Browser speichert den Stand nicht über das Neuladen hinaus.

## Abgrenzung

Kein Arbeiten ohne Verbindung, kein Nachholen von Aktionen, keine Anzeige anderer Benutzer. Einzelne Preise werden nicht live übertragen, nur der Gesamtwert und die Rollenlängen, siehe [Preise und Gesamtwert](foil-prices.md).

## Entscheidungen

- Gewählt: unbegrenzte Versuche. Auch nach Stunden verbindet sich die Anwendung ohne Neuladen wieder.

## Offene Fragen

Keine
