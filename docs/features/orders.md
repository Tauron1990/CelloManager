# Bestellungen

**Status:** implemented

## Ziel

Fehlende Rollen werden mit einem Klick bestellt, ohne den Bedarf von Hand auszurechnen. Bei der Lieferung wird genau das eingebucht, was wirklich angekommen ist. Daneben lassen sich eigene Bestellungen über frei gewählte Folien und Mengen anlegen.

## Verhalten

1. „Bestellen“ auf der Seite „Folien“ legt eine Bestellung über alle fehlenden Rollen an. Eine Rückfrage gibt es nicht; das Ergebnis erscheint als Einblendung.
2. Die Seite „Bestellungen“ (`Orders`) zeigt jede offene Bestellung als Karte mit Datum, Gesamtzahl der Rollen und den Folien je Kategorie. Ohne offene Bestellungen steht dort ein Hinweis.
3. „Eigene Bestellung“ auf der Seite „Bestellungen“ öffnet einen Dialog, in dem Folien und Mengen zusammengestellt werden. „Bedarf übernehmen“ ergänzt darin, was fehlt, und „Bestellen“ legt die Bestellung an.
4. „Abschließen“ öffnet den Dialog „Lieferschein prüfen“. Er enthält je Folie ein Feld, vorbelegt mit der bestellten Menge. Abweichungen vom Lieferschein werden dort korrigiert.
5. „Lieferung buchen“ erhöht den Bestand um die gelieferten Mengen und entfernt die Bestellung. „Abbrechen“ bucht nichts und verwirft die Eingaben.

Der Button „E-Mail“ auf der Karte ist in [Bestell-E-Mail](order-mail.md) beschrieben. Den Button „PDF“ auf der Karte und den Button „Alle als PDF“ beschreibt [PDF-Download](pdf-download.md).

## Anforderungen

### Bestellen

- **R1:** Für jede Folie zählt der Bestand zuzüglich aller offenen Bestellungen. Bestellt wird erst, wenn davon genug fehlt:

  | Benötigte Menge | Bestellt wird ab |
  | --- | --- |
  | nicht gesetzt oder 0 | nie |
  | 1 bis 2 | 1 fehlenden Rolle |
  | 3 bis 6 | 2 fehlenden Rollen |
  | 7 bis 9 | 3 fehlenden Rollen |
  | ab 10 | 5 fehlenden Rollen |

- **R1 (approved):** Für jede Folie zählt der Bestand zuzüglich aller offenen Bestellungen. Es gilt die Bestellstufe mit dem höchsten „Ab Bedarf“, das die benötigte Menge nicht übersteigt. Bestellt wird, wenn mindestens so viele Rollen fehlen, wie diese Stufe angibt. Ist die benötigte Menge nicht gesetzt oder 0, wird nie bestellt. Ohne gespeicherte Werte gelten diese Standardwerte; sie entsprechen der Tabelle oben:

  | Ab Bedarf | Bestellen ab fehlenden |
  | --- | --- |
  | 1 | 1 |
  | 3 | 2 |
  | 7 | 3 |
  | 10 | 5 |

- **R2:** Bestellt wird immer bis zur vollen benötigten Menge.
- **R3:** „Bestellen“ ist nur aktiv, wenn nach R1 mindestens eine Folie zu bestellen ist. Alle Browser sehen denselben Zustand.
- **R4:** Derselbe Bedarf wird nur einmal bestellt, auch bei einem Doppelklick oder wenn mehrere Browser gleichzeitig bestellen. Steigt der Bedarf danach, enthält die nächste Bestellung nur die Differenz. Das gilt nur für die berechnete Bestellung. Eine eigene Bestellung enthält immer genau die eingetragenen Mengen.

### Anzeigen

- **R5:** Die neueste Bestellung steht zuerst. Der Titel nennt Datum und Uhrzeit in der Ortszeit des Browsers.
- **R6:** Kategorien und Folien sind wie in der [Folienansicht](foil-viewer.md) sortiert.
- **R7:** Neue und abgeschlossene Bestellungen erscheinen in allen Browsern ohne Neuladen.

### Lieferung buchen

- **R8:** Jede Menge ist Pflicht und eine ganze Zahl von 0 bis 32766; 0 bedeutet „nicht geliefert“. Solange eine Menge ungültig ist, ist das Buchen gesperrt.
- **R9:** Eine Abweichung wird am Feld angezeigt und darunter zusammengefasst. Der Button heißt dann „Mit Abweichungen buchen“. Eine zweite Rückfrage gibt es nicht.
- **R10:** Gebucht werden die gelieferten Mengen. Danach ist die Bestellung abgeschlossen, auch wenn etwas fehlt; fehlende Rollen können nach R1 erneut bestellt werden.
- **R11:** Buchung und Abschluss gelingen nur gemeinsam. Eine Bestellung wird höchstens einmal gebucht.
- **R12:** Eine gelieferte Folie, die es nicht mehr gibt, wird mit der gelieferten Menge und ohne benötigte Menge neu angelegt. Bei Menge 0 geschieht das nicht.
- **R13:** Wird eine Folie umbenannt oder in eine andere Kategorie verschoben, ändern sich alle offenen Bestellungen mit. Der Bedarf gilt weiter als bestellt, und die Lieferung wird auf die umbenannte Folie gebucht.

### Eigene Bestellung

Der Benutzer legt selbst fest, was bestellt wird, zum Beispiel einzelne Folien für einen Auftrag oder eine Bestellung, die schon telefonisch aufgegeben wurde.

```text
┌ Eigene Bestellung ───────────────────────┐
│ [Bedarf übernehmen]                      │
│ Folie [ Matt 50        ▾]  Menge [ 3 ]   │
│ Neue Folie eingeben          [Hinzufügen]│
│ Matt 50                    [ 3 ]  Entf.  │
│ Glanz 100  (neu)           [ 2 ]  Entf.  │
│ Gesamt: 5 Rollen                         │
│ [x] E-Mail danach öffnen                 │
│              [Abbrechen]  [Bestellen]    │
└──────────────────────────────────────────┘
```

- **R14:** „Eigene Bestellung“ steht immer auf der Seite „Bestellungen“, auch ohne offene Bestellungen, und öffnet einen leeren Dialog. „Bestellen“ auf der Seite „Folien“ bleibt unverändert.
- **R15:** Eine Position besteht aus Folie und Menge. Die Folie wird aus einer durchsuchbaren Liste gewählt oder über „Neue Folie eingeben“ mit Name und Kategorie eingetragen. Für Namen und Kategorien gelten die Regeln des [Folien-Editors](foil-editor.md).
- **R16:** Jede Menge ist Pflicht und eine ganze Zahl von 1 bis 32766. Wird eine schon eingetragene Folie erneut hinzugefügt, werden die Mengen addiert. Überschreitet die Summe 32766, erscheint eine Meldung und nichts ändert sich.
- **R17:** Mengen in der Liste lassen sich ändern und Positionen entfernen. Folien, die es im Bestand nicht gibt, sind mit „neu“ gekennzeichnet. Die Kennzeichnung folgt Änderungen aus anderen Browsern.
- **R18:** „Bedarf übernehmen“ ergänzt alle nach R1 und R2 fehlenden Rollen. Schon eingetragene Folien behalten ihre Menge. Der Knopf ist nur aktiv, wenn es Bedarf gibt.
- **R19:** „Bestellen“ ist gesperrt, solange die Liste leer oder eine Menge ungültig ist oder eine angefangene Eingabe noch nicht hinzugefügt wurde. Auf Letzteres weist ein Text hin, damit keine Position verloren geht.
- **R20:** Eine eigene Bestellung verhält sich danach wie jede andere: Karte, E-Mail, „Abschließen“, Umbenennen. Ihre Mengen zählen nach R1 als bestellt. Eine neue Folie kommt erst mit der Lieferung in den Bestand (R12).
- **R21:** „E-Mail danach öffnen“ ist beim Öffnen des Dialogs wie die Option „E-Mail direkt beim Bestellen öffnen“ eingestellt. Der Schalter gilt nur für diese Bestellung.

### Bestellstufen

Die Stufen aus R1 lassen sich ohne neue Programmversion ändern. Sie gelten gemeinsam für alle Folien.

```text
┌ Bestellstufen ─────────────────────────┐
│ Ab Bedarf   Bestellen ab fehlenden     │
│ [  1 ]      [ 1 ]                      │
│ [  3 ]      [ 2 ]            Entfernen │
│ [  7 ]      [ 3 ]            Entfernen │
│ [ 10 ]      [ 5 ]            Entfernen │
│ [Stufe hinzufügen]                     │
│ [Speichern]  [Standardwerte]           │
└────────────────────────────────────────┘
```

- **R22 (approved):** Verlangt eine Stufe mehr fehlende Rollen, als die Folie überhaupt benötigt, wird bestellt, sobald keine Rolle mehr vorhanden oder bestellt ist. So fällt keine Folie aus der Bestellung.
- **R23 (approved):** Der Tab „Cello Manager“ der Optionen zeigt über der [Bestell-E-Mail](order-mail.md) einen eigenen Rahmen „Bestellstufen“. Stufen lassen sich dort ändern, hinzufügen und entfernen. Die Stufe ab Bedarf 1 bleibt immer bestehen; nur ihre fehlende Menge ist änderbar.
- **R24 (approved):** Beide Werte einer Stufe sind Pflicht und ganze Zahlen von 1 bis 32766. Jedes „Ab Bedarf“ kommt nur einmal vor, und es gibt höchstens 20 Stufen. Fehler stehen am Feld und sperren „Speichern“. Der Server prüft erneut.
- **R25 (approved):** Erst „Speichern“ übernimmt die Änderungen. Sie gelten dann ohne Neuladen in allen Browsern, auch für den Zustand von „Bestellen“ (R3) und für „Bedarf übernehmen“ (R18). Es wird nichts automatisch bestellt, und offene Bestellungen bleiben unverändert. Danach sind die Stufen nach „Ab Bedarf“ sortiert.
- **R26 (approved):** „Standardwerte“ trägt die Standardwerte aus R1 in das Formular ein. Gespeichert werden sie erst mit „Speichern“.
- **R27 (approved):** Speichert ein anderer Browser, während hier getippt wird, bleiben die ungespeicherten Eingaben erhalten; der letzte Speichervorgang gilt.

## Fehler- und Grenzfälle

| Fall | Erwartetes Verhalten |
| --- | --- |
| Es gibt nichts mehr zu bestellen, weil ein anderer Browser schneller war | Einblendung „Es gibt nichts zu bestellen.“ |
| Das Anlegen schlägt fehl | Einblendung; es entsteht keine Bestellung, ein neuer Versuch ist möglich |
| Die Bestellung wurde inzwischen in einem anderen Browser abgeschlossen | Meldung im Dialog, es wird nichts gebucht |
| Das Buchen schlägt fehl | Einblendung; Bestellung, Dialog und Eingaben bleiben für einen neuen Versuch erhalten |
| Die Antwort kommt erst, wenn schon der Dialog einer anderen Bestellung offen ist | Dieser Dialog bleibt offen |
| Eine Lieferung hebt den Bestand über 32766 | Bekannter Fehler: Der Bestand wird auf 32767 begrenzt. Dieser Wert gilt sonst als ungültig, die Folie lässt sich danach weder buchen noch löschen |
| Eine bestellte Folie wird umbenannt, während der Dialog offen ist | Beim Buchen erscheint eine Meldung im Dialog, es wird nichts gebucht. Nach „Abbrechen“ und erneutem „Abschließen“ zeigt er den neuen Namen |
| Eine Bestell-E-Mail wurde vor dem Umbenennen verschickt | Sie enthält den alten Namen; die Bestellung zeigt nur noch den neuen |
| Eigene Bestellung: Das Anlegen schlägt fehl | Einblendung; Dialog und Eingaben bleiben. Ob die Bestellung doch angelegt wurde, zeigt die Liste der Bestellungen |
| Eigene Bestellung: Eine gewählte Folie wird inzwischen gelöscht oder umbenannt | Die Position zeigt „neu“. Bestellt wird der eingetragene Name |
| Eigene Bestellung: Ein anderer Browser bestellt nach „Bedarf übernehmen“ denselben Bedarf | Keine Sperre: Bestellt wird, was im Dialog steht |
| Eigene Bestellung: Die E-Mail schlägt fehl | Die Bestellung bleibt angelegt, der Grund wird gemeldet |
| Bestellstufen (approved): Der gespeicherte Eintrag ist unlesbar oder ungültig | Es gelten die Standardwerte, das Serverprotokoll enthält eine Warnung |
| Bestellstufen (approved): Der Server lehnt die Eingaben ab | Der Grund steht am Formular; der alte Stand bleibt gespeichert |
| Bestellstufen (approved): Das Speichern schlägt fehl | Einblendung; die Eingaben bleiben für einen neuen Versuch erhalten |

## Daten

Eine offene Bestellung speichert Zeitpunkt sowie Name, Kategorie und Menge jeder Folie. Mit dem Abschluss wird sie gelöscht; ein Archiv und die Abweichungen werden nicht gespeichert.

(approved) Die Bestellstufen liegen zentral in der vorhandenen Tabelle `Options`.

## Abgrenzung

Kein Ändern oder Stornieren von Bestellungen, keine anderen Artikel als Folien, keine Notiz oder Auftragsnummer, kein abweichendes Bestelldatum, keine Teillieferungen mit offenem Rest, kein Buchen nicht bestellter Folien (das geschieht in der Folienansicht oder im Editor), kein Einlesen von Lieferscheinen und keine Unterscheidung mehrerer Lieferanten. Auch eigene Bestellstufen je Folie gibt es nicht.

## Entscheidungen

- Gewählt: vorbelegte Mengen, die korrigiert werden; danach ist die Bestellung geschlossen. Verworfen: ein offener Rest. Grund: Fehlende Rollen erfasst die nächste Bestellung.
- Gewählt: Bestellen ohne Rückfrage. Grund: Der Server berechnet die Mengen und verhindert Dopplungen.
- Gewählt: Dialog für die eigene Bestellung. Verworfen: eine eigene Seite. Grund: Meist sind es wenige Positionen, und der Dialog passt zu „Lieferschein prüfen“.
- Gewählt: ein Schalter für die E-Mail je eigener Bestellung. Verworfen: nie automatisch oder immer wie in den Optionen. Grund: Eine telefonisch aufgegebene Bestellung braucht keine E-Mail, eine neue schon.
- Gewählt: Der Server berechnet den Bedarf für „Bedarf übernehmen“. Verworfen: Berechnung im Browser. Grund: Die Regel aus R1 gibt es so nur einmal.
- Gewählt: gemeinsame, einstellbare Bestellstufen. Verworfen: eine eigene Grenze je Folie. Grund: Die bisherigen Werte passen und sollen nur ohne neue Version änderbar sein.
- Gewählt: eine feste Stufe ab Bedarf 1. Verworfen: Folien unter der niedrigsten Stufe nie bestellen. Grund: Sonst könnte eine Folie unbemerkt aus der Bestellung fallen.
- Gewählt: R22. Verworfen: Stufen verbieten, die mehr fehlende Rollen verlangen als ihr „Ab Bedarf“. Grund: Die Stufe ab Bedarf 1 wäre dann gar nicht änderbar.
- Gewählt: ein eigener Rahmen im Tab „Cello Manager“. Verworfen: ein eigener Tab. Grund: Es sind nur wenige Zeilen.

## Offene Fragen

Keine
