# E-Mail-Vorlagen

**Status:** implemented

## Ziel

Auch andere Verbrauchsmaterialien als Folien werden per E-Mail bestellt, bei verschiedenen Lieferanten. Mit eigenen Vorlagen entsteht eine solche E-Mail aus einem kurzen Formular, statt jedes Mal von Hand geschrieben zu werden.

## Verhalten

Im Menü steht zwischen „Cello Manager“ und „Optionen“ der Eintrag „E-Mails“. Die Seite (`emails`) zeigt alle Vorlagen als Karten:

```text
                  [ Neue Vorlage ]

+----------------------+  +----------------------+
| Büromaterial         |  | Reinigungsmittel     |
| buero@example.com    |  | kein Empfänger       |
|                      |  |                      |
| [Verwenden]          |  | [Verwenden]          |
| [Bearbeiten]  [Lö.]  |  | [Bearbeiten]  [Lö.]  |
+----------------------+  +----------------------+
```

**Verwenden** öffnet einen Dialog mit den Feldern der Vorlage. „E-Mail erstellen“ öffnet das Mailprogramm des Arbeitsplatzes mit Empfänger, Betreff und fertigem Text; gesendet wird dort von Hand.

```text
Büromaterial
  Kostenstelle [ 4711                ]
  Wunschtermin [ 15.01.2027          ]

  Positionen
  Produkt [ Druckerpapier A4 ]  Menge [ 10 ]  x
  Produkt [ Toner schwarz    ]  Menge [  2 ]  x
  [ Position hinzufügen ]

             [Schließen]  [E-Mail erstellen]
```

**Neue Vorlage** und **Bearbeiten** ersetzen die Karten durch den Editor:

```text
  Name      [ Büromaterial            ]
  Empfänger [ buero@example.com       ]
  Betreff   [ Bestellung {{ datum }}  ]

  Allgemeine Felder
  Bezeichnung    Platzhalter    Art     Pflicht  Vorgabe
  Kostenstelle   kostenstelle   Text    ja       4711      ^ v x
  [ Feld hinzufügen ]

  Felder je Position
  Bezeichnung    Platzhalter    Art     Pflicht  Vorgabe
  Produkt        produkt        Text    ja                 ^ v x
  Menge          menge          Zahl    ja       1         ^ v x
  [ Feld hinzufügen ]

  Zeile je Position  [ {{ menge }} x {{ produkt }} ]

  Text
  [ Guten Tag,                                 ]
  [                                            ]
  [ bitte liefern Sie:                         ]
  [ {{ positionen }}                           ]
  [                                            ]
  [ Kostenstelle: {{ kostenstelle }}           ]
  [                                            ]
  [ Mit freundlichen Grüßen                    ]

  [Speichern]  [Vorschau]  [Abbrechen]
```

Die Vorlagen gelten für alle Browser. Änderungen erscheinen dort ohne Neuladen. Die Bestell-E-Mail der Folien ([Bestell-E-Mail](order-mail.md)) bleibt davon unberührt. Der neue Menüpunkt ergänzt die Tabelle in [app-layout.md](app-layout.md), die Vorlagen ergänzen [live-updates.md](live-updates.md), R1.

## Anforderungen

### Übersicht

- **R1:** Die Seite „E-Mails“ zeigt je Vorlage eine Karte mit Name und Empfänger, sortiert nach dem Namen. Ohne Vorlagen erklärt ein Hinweis, wie die erste angelegt wird. Es gibt keine mitgelieferten Vorlagen.
- **R2:** „Löschen“ fragt nach und entfernt die Vorlage danach endgültig.

### E-Mail erstellen

- **R3:** „Verwenden“ öffnet das Formular mit den Vorgabewerten. Zuerst kommen die allgemeinen Felder, dann die Positionen, jeweils in der Reihenfolge der Vorlage.
- **R4:** Hat die Vorlage Felder je Position, beginnt das Formular mit einer Position. Weitere lassen sich hinzufügen und entfernen; eine bis 100 sind erlaubt. Ohne solche Felder entfällt der Abschnitt „Positionen“.
- **R5:** „E-Mail erstellen“ ist erst möglich, wenn alle Eingaben gültig sind. Der Server prüft sie erneut.
- **R6:** Die E-Mail öffnet sich per `mailto:`. Ist der gesamte Link länger als 2000 Zeichen, erscheint stattdessen der Dialog mit dem Text zum Kopieren und „E-Mail ohne Text öffnen“, wie in [Bestell-E-Mail](order-mail.md), R3.
- **R7:** Nach dem Erstellen bleibt das Formular mit den Eingaben offen, bis der Benutzer es schließt. So geht nichts verloren, wenn sich das Mailprogramm nicht öffnet. Gespeichert werden die Eingaben nicht.

### Felder

- **R8:** Ein Feld hat Bezeichnung, Platzhalter, Art, Pflicht und einen freiwilligen Vorgabewert. Es gibt diese Arten:

  | Art | Eingabe | Im Text |
  | --- | --- | --- |
  | Text | einzeilig, höchstens 200 Zeichen | wie eingegeben |
  | Mehrzeiliger Text | höchstens 2000 Zeichen | wie eingegeben, mit Zeilenumbrüchen |
  | Zahl | 0 bis 999.999, höchstens zwei Nachkommastellen | deutsch, ohne Tausenderpunkt und überflüssige Nullen, zum Beispiel `2,5` |
  | Auswahl | ein Eintrag der Liste, die zum Feld gehört | der gewählte Eintrag |
  | Datum | mit Kalender; als Vorgabe ist nur „heute“ möglich | `TT.MM.JJJJ` |
  | Ja/Nein | Schalter, ohne „Pflicht“; Vorgabe ist „Nein“, wenn nichts anderes eingestellt ist | `Ja` oder `Nein` |

- **R9:** Ein freiwilliges Feld ohne Eingabe ergibt einen leeren Text.
- **R10:** Den Platzhalter schlägt der Editor aus der Bezeichnung vor, zum Beispiel `liefer_adresse` für „Liefer-Adresse“; Umlaute werden umgeschrieben (`ä` zu `ae`). Er lässt sich ändern. Erlaubt sind Kleinbuchstaben von a bis z, Ziffern und Unterstriche, am Anfang ein Buchstabe, höchstens 50 Zeichen. Er ist in der ganzen Vorlage eindeutig und darf weder ein Name aus R12 noch ein Schlüsselwort von Scriban sein.
- **R11:** Felder lassen sich hinzufügen, entfernen und in der Reihenfolge verschieben. Ändert sich ein Platzhalter, passt der Editor Betreff, „Zeile je Position“ und Text an, sobald der Benutzer das Feld verlässt und der neue Name gültig und eindeutig ist. Wird ein Feld entfernt, das ein Text noch verwendet, nennt ein Hinweis unter den Feldern den Platzhalter und die betroffenen Texte. Er verschwindet, sobald sie passen, und verhindert weder das Bearbeiten noch den Versuch zu speichern.

### Texte der Vorlage

- **R12:** Betreff, „Zeile je Position“ und Text werden mit Scriban gerendert. Ein „?“ neben jedem dieser Felder öffnet eine Hilfe. Sie nennt genau die Platzhalter, die dort mit den aktuellen Feldern des Editors möglich sind:

  | Platzhalter | Inhalt | Betreff | Zeile je Position | Text |
  | --- | --- | --- | --- | --- |
  | `datum` | heutiges Datum als `TT.MM.JJJJ` | ja | ja | ja |
  | allgemeine Felder | Wert des Feldes | ja | ja | ja |
  | Felder je Position | Wert in dieser Position | nein | ja | nein |
  | `positionen` | die Zeilen aller Positionen untereinander | nein | nein | ja |
  | `positionsliste` | Liste der Positionen für eigene Schleifen; jede enthält ihre Felder | nein | nein | ja |

- **R13:** Alle Werte sind Texte. Eine Bedingung lautet deshalb zum Beispiel `{{ if express == "Ja" }}` oder `{{ if hinweis != "" }}`; die Hilfe zeigt je ein Beispiel. Für aufwendigere Vorlagen verlinkt sie die englische Dokumentation von Scriban, in einem neuen Tab; dafür braucht der Browser Internet.
- **R14:** Eingaben werden nie als Vorlage ausgeführt. Wer `{{ datum }}` in ein Feld tippt, findet genau diesen Text in der E-Mail.
- **R15:** Der fertige Betreff ist einzeilig; Zeilenumbrüche aus Eingaben werden zu Leerzeichen. Ist er leer oder länger als 200 Zeichen, entsteht keine E-Mail, sondern eine Meldung mit dem Grund.

### Bearbeiten

- **R16:** Eine neue Vorlage beginnt mit einem Beispiel: die Felder „Produkt“ (Text, Pflicht) und „Menge“ (Zahl, Pflicht, Vorgabe 1) je Position, die Zeile `{{ menge }} x {{ produkt }}`, der Betreff `Bestellung` und dieser Text:

  ```text
  Guten Tag,

  bitte liefern Sie:
  {{ positionen }}

  Mit freundlichen Grüßen
  ```

- **R17:** Beim Speichern gelten diese Regeln:

  | Angabe | Regel |
  | --- | --- |
  | Name | Pflicht, höchstens 100 Zeichen, eindeutig ohne Beachtung der Groß- und Kleinschreibung |
  | Empfänger | leer oder genau eine gültige Adresse |
  | Betreff | Pflicht, einzeilig, höchstens 200 Zeichen |
  | Allgemeine Felder | höchstens 20 |
  | Felder je Position | höchstens 10 |
  | Bezeichnung | Pflicht, höchstens 100 Zeichen |
  | Auswahl | 1 bis 50 verschiedene Einträge mit je 1 bis 200 Zeichen; die Vorgabe ist einer davon |
  | Vorgabewert | erfüllt die Regeln seiner Art |
  | Zeile je Position | Pflicht, wenn es Felder je Position gibt, sonst nicht vorhanden; einzeilig, höchstens 500 Zeichen |
  | Text | Pflicht, höchstens 10.000 Zeichen; enthält `positionen` oder `positionsliste`, wenn es Felder je Position gibt |
  | Anzahl Vorlagen | höchstens 100 |

- **R18:** Der Server prüft beim Speichern außerdem die drei Texte: Syntax und Proberendern mit Beispielwerten, einmal mit allen Feldern und einmal ohne die freiwilligen. Unbekannte Platzhalter sind Fehler; die Meldung nennt den Namen und die an dieser Stelle möglichen Platzhalter. Die Meldung am Formular nennt den betroffenen Text mit Zeile und Spalte; der alte Stand bleibt gespeichert.
- **R19:** „Vorschau“ prüft den aktuellen Stand des Editors wie beim Speichern, ohne zu speichern, und zeigt Betreff und Text mit Beispielwerten und zwei Positionen. Vorgabewerte dienen als Beispielwerte, wo es sie gibt.
- **R20:** Nach dem Speichern erscheinen wieder die Karten. „Abbrechen“ fragt nach, wenn es ungespeicherte Änderungen gibt.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Der Browser fragt nach oder blockiert das Öffnen | Für die Anwendung nicht erkennbar; das Formular bleibt offen und „E-Mail erstellen“ ist erneut möglich |
| Die Vorlage wird geändert, während ihr Formular offen ist | Das Formular bleibt unverändert. Passen die Eingaben noch zu den Feldern, gilt der neue Text; sonst fordert eine Meldung auf, das Formular neu zu öffnen |
| Die Vorlage wird gelöscht, während ihr Formular offen ist | Meldung beim Erstellen, es öffnet sich keine E-Mail |
| Zwei Browser bearbeiten dieselbe Vorlage | Ungespeicherte Eingaben bleiben; der letzte Speichervorgang gilt |
| Zwei Browser bearbeiten verschiedene Vorlagen | Beide Änderungen bleiben erhalten |
| Die Vorlage wird gelöscht, während sie bearbeitet wird | Das Speichern legt sie wieder an |
| Die Vorlage scheitert erst bei echten Eingaben | Meldung mit dem Grund; die Eingaben bleiben |
| Der Benutzer verlässt die Seite über das Menü oder lädt sie neu | Ungespeicherte Eingaben gehen ohne Nachfrage verloren |
| Die gespeicherten Vorlagen sind unlesbar | Die Seite zeigt keine Vorlagen und meldet den Fehler. Anlegen ist gesperrt, damit der alte Stand nicht überschrieben wird; das Serverprotokoll enthält eine Warnung |

## Daten

Die Vorlagen liegen zentral in der vorhandenen Tabelle `Options`. Die Datenbank bekommt keine neue Tabelle, vorhandene Daten bleiben unverändert. Ausgefüllte Werte und erstellte E-Mails werden nicht gespeichert, Adressen und Texte nicht protokolliert.

## Abgrenzung

Kein Versand durch den Server, keine Anhänge, kein CC oder BCC, kein Verlauf und kein Status „gesendet“, kein Merken der letzten Eingaben, kein Duplizieren, kein Import oder Export von Vorlagen, keine Berechnungen wie Summen über Positionen, keine Verbindung zu Folien, Beständen oder Bestellungen.

## Entscheidungen

- Gewählt: mehrere Positionen in einer E-Mail. Verworfen: nur einzelne Felder. Grund: Drei Artikel bräuchten drei E-Mails.
- Gewählt: Felder in der Vorlage definieren. Verworfen: Felder aus den Platzhaltern im Text ableiten. Grund: Dabei gäbe es keine Arten, Auswahllisten, Vorgaben und Prüfungen.
- Gewählt: eigenes Feld „Zeile je Position“. Verworfen: nur eine Schleife im Text. Grund: Die Schleife ist schwer zu schreiben; mit `positionsliste` bleibt sie möglich.
- Gewählt: Vorlagen auf derselben Seite verwalten. Verworfen: eigener Tab oder Bereich in den Optionen. Grund: Alles zu den E-Mails liegt an einem Ort.
- Gewählt: Vorschau nur im Editor. Verworfen: Vorschau auch beim Ausfüllen. Grund: Das Mailprogramm zeigt die E-Mail vor dem Senden ohnehin.
- Gewählt: nichts speichern. Verworfen: letzte Eingaben oder ein Verlauf. Grund: Die gesendete E-Mail liegt im Mailprogramm, und ob sie gesendet wurde, kann die Anwendung nicht wissen.
- Gewählt: Tabelle `Options`. Verworfen: eigene Tabelle mit Migration. Grund: Die wenigen Vorlagen werden immer vollständig geladen und nie einzeln abgefragt.

- Gewählt: Hilfe je Textfeld mit den Platzhaltern der eigenen Vorlage. Verworfen: eine allgemeine Tabelle unter dem Text. Grund: Sie wurde leicht übersehen und nannte die eigenen Felder nicht.

- Gewählt: Texte erst nach dem Verlassen des Feldes anpassen. Verworfen: bei jedem Tastendruck. Grund: Ein halb getippter Name kann kurz dem eines anderen Platzhalters gleichen und ließe sich danach nicht mehr unterscheiden.
- Gewählt: bleibender Hinweis nach dem Entfernen. Verworfen: Rückfrage vor dem Entfernen. Grund: Der Hinweis unterbricht nicht und zeigt beim Anpassen, was noch fehlt.

## Offene Fragen

Keine
