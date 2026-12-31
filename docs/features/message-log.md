# Meldungen

**Status:** implemented

## Ziel

Warnungen und Fehler sind bisher nur kurz als Einblendung oder in der Logdatei des Servers zu sehen. Die Optionen sammeln sie an einer Stelle, damit sich Probleme auch später nachvollziehen lassen.

## Verhalten

Der letzte Tab der Optionen heißt „Meldungen“ und ist über `options/messages` direkt erreichbar. Er zeigt eine gemeinsame Liste der Meldungen dieses Browsers und des Servers, die neuesten zuerst. Neue Meldungen erscheinen ohne Neuladen. Ohne Meldungen steht dort ein Hinweis.

## Anforderungen

- **R1:** Der Tab „Meldungen“ ist der letzte Tab und hat die Adresse `options/messages`.
- **R2:** Alle Fehler und Warnungen, die der Browser einblendet, werden ab dem Start der Anwendung gesammelt, auch wenn die Optionen nie geöffnet wurden.
- **R3:** Log-Einträge des Servers ab der Stufe Warnung erscheinen in jedem geöffneten Browser. Frühere Einträge erscheinen nach dem Verbinden.
- **R4:** Jede Meldung zeigt Zeit (Ortszeit des Browsers), Art („Warnung“ oder „Fehler“), Herkunft („Browser“ oder „Server“), Bereich und Text.
- **R5:** Je Herkunft bleiben höchstens 100 Meldungen erhalten; die ältesten entfallen.
- **R6:** Eine unterbrochene Verbindung zum Server ist eine Warnung, in der Liste und in der Einblendung. Ausnahme: Läuft die Oberfläche auf dem Server, erscheint stattdessen ein Dialog; siehe [Live-Aktualisierung](live-updates.md), R9.
- **R7:** Servermeldungen enthalten den Text sowie Art und Text einer Ausnahme, zusammen höchstens 2000 Zeichen, aber nie einen Stacktrace.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Die Verbindung bricht ab und wird wiederhergestellt | Die Servermeldungen werden ersetzt und nicht verdoppelt; die des Browsers bleiben |
| Viele Meldungen in kurzer Zeit | Sie werden zusammengefasst übertragen; das Limit aus R5 gilt |
| Neuladen der Seite | Die Meldungen des Browsers sind weg, die des Servers erscheinen wieder |
| Neustart des Servers | Die Meldungen des Servers sind weg; die Logdatei bleibt |

## Daten

Die Meldungen liegen nur im Arbeitsspeicher. Alle Benutzer im Intranet können die Servermeldungen sehen.

## Abgrenzung

Kein Löschen, Filtern oder Exportieren, keine Anzeige alter Logdateien und keine dauerhafte Speicherung.

## Entscheidungen

- Gewählt: Browser und Server. Verworfen: nur der Browser. Grund: Probleme des Servers wären weiterhin nur in der Logdatei zu sehen.
- Gewählt: nur im Arbeitsspeicher. Verworfen: Datenbank und lokaler Speicher. Grund: Die Logdatei bewahrt die Einträge des Servers bereits auf.

## Offene Fragen

Keine
