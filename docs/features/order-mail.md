# Bestell-E-Mail

**Status:** implemented

## Ziel

Offene Bestellungen gehen per E-Mail an den einen Lieferanten. Die Anwendung bereitet diese E-Mail vor, damit die Liste nicht von Hand übertragen werden muss.

## Verhalten

Jede Karte auf der Seite „Bestellungen“ hat den Button „E-Mail“. Er öffnet das Mailprogramm des Arbeitsplatzes mit Empfänger, Betreff und fertigem Text; gesendet wird dort von Hand. Auf Wunsch geschieht das schon direkt nach „Bestellen“. Bei einer eigenen Bestellung entscheidet darüber ein Schalter im Dialog. Passt der Text nicht in den Link, zeigt ein Dialog ihn zum Kopieren.

Empfänger, Betreff, Anrede, Textvorlage und das automatische Öffnen werden im Tab „Cello Manager“ der Optionen eingestellt (`options/cellomanager`).

## Anforderungen

- **R1:** Jede Karte unter „Bestellungen“ hat nach „Abschließen“ einen Button „E-Mail“, der beliebig oft nutzbar ist. Er ändert nichts an der Bestellung.
- **R2:** Der Klick öffnet das Mailprogramm per `mailto:` mit Empfänger, Betreff und gerendertem Text.
- **R3:** Ist der gesamte Link länger als 2000 Zeichen, öffnet sich stattdessen ein Dialog. Er zeigt den Text schreibgeschützt zum Markieren und Kopieren und bietet den Link „E-Mail ohne Text öffnen“, der nur Empfänger und Betreff enthält.
- **R4:** Der Tab „Cello Manager“ der Optionen enthält Empfänger, Betreff, Anrede, Textvorlage und „Speichern“. Die Werte gelten für alle Browser und erscheinen dort ohne Neuladen.
- **R5:** Die Vorlage wird mit Scriban gerendert. Eine Hilfe beim Feld verlinkt die englische Dokumentation von Scriban in einem neuen Tab und nennt diese Variablen:

  | Variable | Inhalt |
  | --- | --- |
  | `anrede` | Anrede aus den Optionen |
  | `datum` | Bestelldatum als `TT.MM.JJJJ` |
  | `gesamt` | Anzahl aller Rollen |
  | `kategorien` | Liste mit `name` und `folien`; jede Folie hat `name` und `menge`. Sortiert wie auf der Karte |

- **R6:** Ohne gespeicherte Werte gelten: kein Empfänger, Betreff `Folienbestellung`, Anrede `Guten Tag,` und diese Vorlage:

  ```text
  {{ anrede }}

  bitte liefern Sie:
  {{~ for kategorie in kategorien ~}}

  {{ kategorie.name }}
  {{~ for folie in kategorie.folien ~}}
    {{ folie.name }}: {{ folie.menge }}
  {{~ end ~}}
  {{~ end ~}}

  Mit freundlichen Grüßen
  ```

- **R7:** Beim Speichern prüft der Server die Vorlage: Syntax und Proberendern mit einer Beispielbestellung. Unbekannte Variablen und Felder sind Fehler; die Meldung nennt den Namen und die an dieser Stelle möglichen. Fehler stehen mit Zeile und Spalte am Formular; der alte Stand bleibt gespeichert.
- **R8:** Der Empfänger darf leer sein, dann wird er im Mailprogramm ergänzt. Sonst muss er genau eine gültige Adresse sein. Der Betreff ist Pflicht und einzeilig (höchstens 200 Zeichen), die Anrede darf leer sein (höchstens 200), die Vorlage ist Pflicht (höchstens 10.000).
- **R9:** Der Schalter „E-Mail direkt beim Bestellen öffnen“ in den Optionen ist zu Beginn aus und gilt für alle Browser. Ist er an, legt „Bestellen“ die Bestellung an und öffnet danach sofort deren E-Mail nach R2 und R3. Das geschieht nur in dem Browser, in dem bestellt wurde. Der Button aus R1 bleibt immer erhalten. Bei einer eigenen Bestellung ([Bestellungen](orders.md), R21) ist der Schalter nur die Vorgabe und lässt sich im Dialog für diese Bestellung umstellen.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Die automatische E-Mail schlägt fehl | Die Bestellung bleibt angelegt und wird so gemeldet; dazu erscheint der Grund. Der Button auf der Karte ist der zweite Versuch |
| Es gibt nichts zu bestellen | Nur der Hinweis, keine E-Mail |
| Der Browser fragt nach oder blockiert das Öffnen | Für die Anwendung nicht erkennbar; der Button auf der Karte bleibt der Ersatz |
| Die Bestellung ist inzwischen abgeschlossen | Meldung, es öffnet sich keine E-Mail |
| Die Vorlage scheitert erst bei einer echten Bestellung | Meldung mit dem Grund |
| Ein anderer Browser speichert, während hier getippt wird | Ungespeicherte Eingaben bleiben; der letzte Speichervorgang gilt |
| Der gespeicherte Eintrag ist unlesbar | Es gelten die Standardwerte, das Serverprotokoll enthält eine Warnung |

## Daten

Die Einstellungen liegen zentral in der vorhandenen Tabelle `Options`. Bestellungen speichern nichts über die E-Mail.

## Abgrenzung

Kein Versand durch den Server, kein Status „gesendet“, kein Bearbeiten oder Stornieren von Bestellungen, keine Vorschau in den Optionen, kein Scriban im Betreff, keine Anhänge.

## Entscheidungen

- Gewählt: Öffnen im Mailprogramm. Verworfen: Versand per SMTP. Grund: Er braucht einen erreichbaren Mailserver und Zugangsdaten.
- Gewählt: Text zum Markieren im Dialog. Verworfen: Kopieren-Button. Grund: Die Zwischenablage steht über HTTP nicht zur Verfügung.
- Gewählt: Rendern auf dem Server. Verworfen: Rendern im Browser. Grund: Der Client müsste Scriban zusätzlich laden, und der Server prüft die Vorlage ohnehin.

## Offene Fragen

Keine
