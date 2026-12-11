---
name: explain_page_settings_erp_drop_points
description: |
  Explains the ERP order & customer import feature in Klacks settings (section Import, only
  visible in expert mode) — the single-drop-point ("one mailbox") model for automatically importing orders
  (as unsealed, group-less OriginalOrder draft shifts) from XML files delivered by an external
  ERP system. Covers the four cards: import schedule (cron expression, time zone, enable toggle, run-now button,
  last-polled/last-error status), manual upload (drag & drop an XML file), the file list
  (Inbox/Processed/Failed tabs with import progress, per-file summary and status icon, uploader,
  retry and delete) and the ERP push access tokens for
  HTTPS delivery. Also covers the manual/handbook tab with the sample XML download. Use this
  when the user wants the cards and buttons of this page explained. Supports a level parameter:
  short (purpose only), elements (every card explained), effects (data flow, how orders
  become shifts, how tokens and the drop-zone relate).
category: Query
executionType: Skill
alwaysOn: false
triggerKeywords:
  - erp import
  - erp drop point
  - bestellungsimport
  - kunden-import
  - order import
  - xml import
  - erp anbindung
  - drop zone erp
  - xml ablegen
  - import ordner
  - where to put the xml
synonyms:
  de: [wie richte ich den erp import ein, was ist ein drop point, bestellungen automatisch importieren, xml datei hochladen erp, erp zugriffstoken, wie funktioniert der bestellungsimport, wo lege ich die xml datei physisch ab, welcher server-ordner fuer den erp import]
  en: [how do i set up erp import, what is a drop point, automatically import orders, upload xml file erp, erp access token, how does the order import work, which server folder receives the erp xml]
  fr: [comment configurer l'import erp, qu'est-ce qu'un drop point, importer des commandes automatiquement, jeton d'accès erp]
  it: [come configuro l'import erp, cos'è un drop point, importare ordini automaticamente, token di accesso erp]
---

# ERP-Bestellungsimport — Sektion "Import" in den Einstellungen

<!-- level:short -->

## Stufe 1 — Wofür ist diese Karte?

Die Karte **ERP-Übergabepunkte** (de; en: "ERP drop points", Anker-ID `erp-drop-points`) liegt unter
`/workplace/settings` in der Sektion **Import** (de/en: "Import", fr: "Importation",
it: "Importazione"), zwischen "Externe Dienste" und "Plugins", direkt unter der Karte
"Mitarbeitende importieren" (`client-import`, siehe `explain_page_import_employees`). Die
Sektion erscheint nur im Expertenmodus (Schalter oben auf der Einstellungsseite, de:
"Experten Modus", en: "Expert Mode", fr: "Mode expert", it: "Modalità esperto"). Die Karte
konfiguriert den automatischen Import von
Bestellungen aus XML-Dateien, die ein externes ERP-System liefert. Klacks folgt dem
**Ein-Briefkasten-Modell**: es gibt genau einen Drop-Point ("Default"), keine Liste zum
Anlegen mehrerer Briefkästen. Jede importierte Bestellung wird als **Dienst
(`Shift`) im Status `OriginalOrder` (Entwurf)** angelegt oder aktualisiert — es gibt kein
eigenes Bestellungs-Datenmodell. Der Import versiegelt nie von selbst und weist auch keine
Gruppe zu; erst wenn ein Planer von Hand eine Gruppe zuweist und die Bestellung versiegelt,
entsteht daraus ein planbarer Dienst. Admin-only (Seite selbst ist Admin-only, siehe
`explain_page_settings_overview`).

Der Drop-Point ist nicht nur ein Ui-Feature: das liefernde ERP-System (oder ein Admin per
Hand, z. B. bei der Ersteinrichtung) kann XML-Dateien auch direkt auf den physischen
Server-Ordner kopieren, ohne die Seite je zu öffnen — der nächste Zeitplan-Tick holt sie
genauso ab wie einen manuellen Upload. Für „Wo kopiere ich die XML hin?" den absoluten
Pfad NICHT raten, sondern per Skill `get_erp_drop_point_settings` abfragen (liefert den
aufgelösten Pfad auf der Platte und den Zeitplan; Unterordner gibt es keine — die Dateien
bleiben im Drop-Point-Ordner selbst); bei Zweifel, ob der Ordner wirklich beschreibbar ist und ob er einen Neustart
übersteht, zusätzlich `check_erp_drop_point_folder_health`.

**Drei Wege, wie ein ERP Bestellungen an Klacks übergibt:**

1. **Ordner-Ablage:** das ERP kopiert XML-Dateien in den Drop-Point-Ordner auf dem Klacks-Server;
   der Zeitplan (Standard stündlich) holt sie ab, sobald eine Datei 10 Sekunden unverändert ist.
2. **Manueller Upload:** ein Administrator lädt die XML-Datei auf der Karte hoch (Einstellungen >
   Import, Expertenmodus); der Import startet sofort, der Knopf **Jetzt importieren** löst ihn erneut aus.
3. **HTTPS-Push:** das ERP sendet die Datei per `POST /api/erp-import/upload` mit einem
   Zugriffstoken (`klacks_erp_...`); das Token wird nur in der Oberfläche erzeugt.

Es gibt kein SFTP, und es werden nur XML-Dateien im Format `<ErpOrderImport schemaVersion="1">`
importiert; sie werden als unversiegelte Entwürfe angelegt, die ein Planer versiegelt. Welcher der drei
Wege zur Installation passt, steht in Stufe 2 unter "Welcher Weg für welche Installation".

<!-- level:elements -->

## Stufe 2 — Die Elemente im Detail

**Frage "Wie kommen die Bestellungen aus dem ERP nach Klacks?" (oder ähnlich):** Das ist keine Frage nach den
Karten der Seite. Zuerst den Skill `get_erp_drop_point_settings` aufrufen (er kennt den Ordner dieser Installation),
dann kurz und vollständig in der Sprache des Nutzers antworten, höchstens sechs Sätze, keine Rundgang-Aufzählung der
Karten, keine Überschriften: (1) die drei Wege nennen: Ordner-Ablage, HTTPS-Push mit Zugriffstoken, Upload durch einen
Administrator unter Einstellungen > Import; (2) sagen, welcher Weg zu DIESER Installation passt, mit dem Ordnerpfad;
(3) darauf hinweisen, dass das Konto, unter dem der ERP-Export läuft, Schreibrecht auf genau diesen Ordner braucht;
(4) anbieten, Einstellungen > Import zu öffnen. Die Installation als "Windows-Büro-PC" oder "Docker-Server" bezeichnen,
nicht mit den technischen Wörtern aus den Skill-Daten.

Die Karte `app-erp-drop-points` (Kopftitel de: "ERP-Übergabepunkte") hat zwei Reiter:

### Reiter "Import" (de: "Import", en: "Import", fr: "Importation", it: "Importazione")

Vier auf-/zuklappbare Karten:

1. **Import-Zeitplan** (de: "Import-Zeitplan", en: "Import schedule"):
   - **Cron-Ausdruck** (`erp-drop-points-schedule-cron`): Standard-5-Feld-Cron
     (Minute Stunde Tag Monat Wochentag); leer = Standardwert `0 * * * *` (stündlich).
     Ungültige Eingabe zeigt sofort einen Fehlertext (`erp-drop-points-schedule-cron-error`).
   - **Zeitzone** (`erp-drop-points-schedule-timezone`): IANA-Zeitzonen-Auswahl.
   - **Import aktiv** (`erp-drop-points-import-enabled`): Checkbox, schaltet den
     Drop-Point ein/aus — deaktiviert werden keine Dateien mehr abgeholt.
   - **Status-Zeile**: "Letzte Abfrage" (`last-polled-at`, oder "Noch nie abgefragt")
     und, falls vorhanden, "Letzter Fehler" (`last-error`) in Rot.
   - **Ordner für ERP-Dateien** (`erp-drop-points-folder-path`, nur lesbar, Monospace): der Ordner, in den
     das ERP seine XML-Dateien schreibt - Büro-PC: der Windows-Pfad; Docker: der Server-Ordner, falls die
     Installation ihn meldet (darunter der Pfad im Container), sonst der Container-Pfad. Knopf
     **Pfad kopieren** (`erp-drop-points-copy-path-btn`) legt ihn in die Zwischenablage; darunter ein
     Einzeiler, was das ERP-Konto braucht (Schreibrecht auf genau diesen Ordner bzw. eingebundener
     Server-Ordner). Gleiche Quelle wie der Skill `get_erp_drop_point_settings`.
   - **Jetzt importieren** (`erp-drop-points-run-import-btn`): löst sofort einen
     Import-Lauf aus, statt auf den nächsten Zeitplan-Tick zu warten (Skill
     `trigger_erp_import_run`).
2. **Manueller Upload** (de: "Manueller Upload"): Drag-&-Drop-Zone
   (`erp-drop-points-upload-zone`) — XML-Datei hierher ziehen oder klicken, um die
   Dateiauswahl zu öffnen. Der Import startet danach automatisch (kein separater
   Auslöse-Klick nötig).
3. **Dateien im Übergabepunkt** (de: "Dateien im Übergabepunkt"): drei Reiter mit
   Live-Zählern. Der Dateistatus steht nur in der Datenbank; die Roh-XML bleibt im
   Drop-Point-Ordner (Audit und Wiederholung).
   - **Eingang**: empfangene Dateien und Dateien, die gerade importiert werden, mit
     Fortschritt (x/y Bestellungen).
   - **Verarbeitet** (die neuesten 200): Zusammenfassung pro Datei (neu / aktualisiert /
     unverändert / ersetzt / abgelehnt), Status-Icon (Warn-Icon, wenn einzelne
     Bestellungen abgelehnt wurden — die abgelehnten Bestellungen mit Grund lassen sich
     aufklappen), wer die Datei geliefert hat und über welchen Kanal (UI-Upload,
     Token-Push, Ordner). Eine Datei mit einzelnen abgelehnten Bestellungen ist kein
     Fehler: die gültigen Bestellungen werden importiert.
   - **Fehler**: Dateien ohne verwertbaren Inhalt (z. B. kaputtes XML), nach dem Empfang
     veränderte Dateien und abgebrochene Importe (z. B. durch Neustart; erkannt, wenn
     10 Minuten lang kein Lebenszeichen kam), jeweils mit Grund sowie **Erneut
     importieren** und **Löschen**. Erneut importieren prüft den SHA-256-Hash der
     gespeicherten Datei — wurde sie nach dem Empfang verändert, schlägt sie wieder
     fehl; eine korrigierte Datei muss neu hochgeladen werden. Löschen entfernt die
     gespeicherte Datei und blendet die Zeile aus (nur bei Fehler-Einträgen).
     Ebenfalls unter Fehler, ohne automatischen Import: zu grosse Dateien (über 50 MB)
     und gespeicherte Dateien ohne Import-Eintrag (z. B. nach einer Wiederherstellung der
     Datenbank) — Inhalt prüfen, dann erneut importieren oder löschen.

   Ist eine Datei inhaltsgleich mit einer früheren Lieferung, erscheint nur ein
   Info-Hinweis; importiert wird sie trotzdem. Ein Refresh-Icon aktualisiert die Liste
   manuell.
4. **ERP-Anbindung per Push (Zugriffstoken)** (de: "ERP-Anbindung per Push
   (Zugriffstoken)", standardmäßig eingeklappt): nur nötig, wenn ein externes
   ERP-System Dateien per HTTPS direkt anliefert (statt dass ein Mensch sie manuell
   hochlädt). Token sind ein **eigenes, isoliertes Token-Universum** (nicht die
   allgemeinen Personal-Access-Tokens) und haben immer ein Ablaufdatum.

### Reiter "Handbuch" (de: "Handbuch", en: "Manual")

Zeigt das mehrsprachige ERP-Import-Handbuch (`assets/docs/erp-import-manual/`) inklusive
XML-Referenztabelle, sowie den Knopf **Beispieldatei herunterladen**
(`erp-drop-points-download-sample-btn`) mit einer Beispiel-XML (zwei Bestellungen:
vollständig und minimal).

### Welcher Weg für welche Installation

Den Weg und den Pfad nie raten oder aus diesem Text übernehmen: Skill `get_erp_drop_point_settings`
liefert den aufgelösten Ordnerpfad, die Installationsart (`InstallationLabel`: Windows-Büro-PC oder Docker-Server)
und die passenden Wege in der Reihenfolge ihrer Eignung. Danach anbieten, zur Karte zu navigieren (Seite Einstellungen,
Ziel `erp-drop-points`; die Navigation schaltet den Expertenmodus selbst ein).

- **Büro-PC (native Windows-Installation):** die Ordner-Ablage ist der naheliegende Weg. Standardpfad
  `C:\ProgramData\Klacks\ErpImport\erp\orders` (massgeblich ist der Pfad aus dem Skill). Der Installer
  schützt den Datenordner: nur SYSTEM und Administratoren dürfen dort schreiben. Ein ERP-Export unter einem
  normalen Benutzer- oder Dienstkonto kann deshalb nicht in den Ordner schreiben, bis ein Administrator diesem
  Konto das Recht "Ändern" (Modify) genau auf den Ordner `erp\orders` gibt - nicht auf den ganzen Ordner
  `ProgramData\Klacks`. Fehlt der Ordner noch, legt ihn der erste Importlauf bzw.
  `check_erp_drop_point_folder_health` an.
- **Eigener Docker-Server:** der Ordner ist ein normaler Ordner des Servers: die Compose-Datei bindet
  `erp-import` neben `docker-compose.yml` (änderbar über `KLACKS_ERP_IMPORT_HOST_DIR`) nach `/app/ErpImport`;
  im Container heisst der Ablageordner `/app/ErpImport/erp/orders`. Meldet die Installation den Server-Pfad
  (`ErpObjectStorage__HostPathHint`, setzt der Installer), liefert der Skill ihn als `HostFolderPath` und die
  Karte zeigt ihn mit Kopier-Knopf; das ERP-Konto braucht Schreibrecht auf genau diesen Ordner. Fehlt der
  Hinweis, zeigt die Karte den Container-Pfad. Alternativ Push mit Token oder manueller Upload. Ältere
  Installationen hatten ein benanntes Volume (`api-erp-import`); das Umkopieren beschreibt das On-Prem-README.
- **Von uns gehostete Installation:** kein Zugriff auf Ordner des Servers - Push mit Token oder manueller
  Upload. Eine gehostete Installation ist technisch nicht von einem eigenen Docker-Server zu unterscheiden:
  im Zweifel fragen, wer den Server betreibt.
- **Token:** Zugriffstoken für den Push entstehen nur in der Oberfläche (Karte "ERP-Anbindung per Push");
  dafür gibt es bewusst keinen Klacksy-Skill.

<!-- level:effects -->

## Stufe 3 — Wirkungen & Zusammenspiel mit anderen Seiten

- **Datenfluss**: eine importierte Bestellung wird per externer Referenz eindeutig
  identifiziert; taucht dieselbe Referenz erneut auf, wird die bestehende Bestellung
  aktualisiert (unversiegelt) oder — falls bereits versiegelt (`SealedOrder`) — durch
  eine neue Version ersetzt (Supersession-Kette). Kunden werden dabei automatisch
  angelegt oder anhand vorhandener Daten wiedererkannt.
- **Qualifikationen werden NICHT importiert** (bewusste Entscheidung) — der Planer
  ergänzt sie beim Versiegeln; ein ERP-Hinweis kann über das `Description`-Feld
  mitgeliefert werden.
- **Dateien bleiben liegen, der Status steht in der Datenbank**: jede gelieferte Datei
  (UI-Upload, Token-Push oder vom ERP in den Drop-Point-Ordner kopiert) erhält einen
  Eintrag im Import-Protokoll; die Roh-XML bleibt im Drop-Point-Ordner (Audit,
  Wiederholung) und wird nicht verschoben. Eine vom ERP unter eigenem Namen abgelegte
  Datei bekommt beim Erfassen eine eindeutige ID als Namenspräfix, damit z. B. eine nächtliche
  orders.xml keine frühere Lieferung überschreibt. Importiert wird in Lieferreihenfolge
  (Dateizeitstempel, älteste zuerst), damit eine ältere Lieferung nie eine neuere
  überschreibt. Unveränderte Bestellungen erneut zu
  liefern ist kein Fehler (sie zählen als unverändert). Dateien aus den früheren
  Unterordnern processed, error und processing werden beim nächsten Import-Lauf
  automatisch übernommen (als Verarbeitet, Fehler bzw. abgebrochen unter Fehler) und in
  den Drop-Point-Ordner zurückgelegt. Erfolgreich verarbeitete Dateien (Reiter Verarbeitet,
  auch mit Warnung) werden 90 Tage nach dem Import automatisch gelöscht (Roh-XML und Eintrag);
  Dateien unter Fehler bleiben, bis sie erneut importiert oder über **Löschen** entfernt werden.
- **Zeitplan wirkt global**, nicht pro Datei: ein ungültiger Cron-Ausdruck lässt den
  Import komplett stillstehen (kein automatischer Lauf mehr), deshalb validiert die
  Oberfläche den Ausdruck sofort.
- **Zielort der importierten Bestellungen**: Bestellungseingang / Dienstverwaltung (nicht
  diese Settings-Seite) — dort erscheinen sie als **Entwurf ohne Gruppe**. Erst wenn der
  Planer von Hand eine Gruppe zuweist und die Bestellung versiegelt, existiert daraus ein
  planbarer Dienst.
- **Berechtigung**: wie die gesamte Einstellungen-Seite Admin-only; die
  Zugriffstoken-Sektion ist zusätzlich sicherheitssensibel (Klartext-Token nur bei
  Erzeugung sichtbar).
- **Auf der öffentlichen Demo (Playground) lassen sich keine Dateien anliefern**: der manuelle
  Upload, der Push per HTTPS und das Ausstellen eines Zugriffstokens sind dort gesperrt, weil
  der Ablage-Ordner beim nächtlichen Zurücksetzen nicht geleert wird. Auch die Einstellungen des
  Drop Points (Name, Quellsystem, Ordner-Präfix, aktiv/inaktiv) lassen sich dort nicht speichern, weder über die Seite
  noch über Klacksy (`update_erp_drop_point_settings`): jeder Besucher ist derselbe Demo-Admin, und
  eine Änderung gälte für alle nach ihm. Ebenfalls gesperrt sind dort: eine Datei erneut einlesen
  ("Erneut importieren") oder löschen, den Import von Hand starten ("Jetzt importieren", auch über Klacksy
  `trigger_erp_import_run`) und ein Zugriffstoken widerrufen ("Token widerrufen"). Über Klacksy gilt dasselbe für das Ausstellen
  (`create_erp_import_token`) und das Widerrufen (`revoke_erp_import_token`) eines Zugriffstokens.
  Ansehen (Zeitplan, Dateiliste, Tokenliste, Handbuch) funktioniert weiter.
  Auf einer eigenen Installation gibt es diese Grenzen nicht.

### Typische Aufgaben

- Physischen Ablage-Pfad für die ERP-XML erfragen ("Wo kopiere ich die XML hin?") oder wissen, auf welchem
  Weg das ERP liefern soll — Skill `get_erp_drop_point_settings` (aufgelöster absoluter Pfad, Zeitplan,
  Installationsart und passende Wege)
- Prüfen, ob der Ablage-Ordner selbst erreichbar/beschreibbar ist (fehlt er, wird er
  angelegt; Unterordner gibt es keine) — Skill `check_erp_drop_point_folder_health`
- Status abfragen (aktiv, Zeitplan, nächster Lauf, Anzahl Dateien im Eingang / im Import /
  verarbeitet / mit Fehler, Zusammenfassung der zuletzt abgeschlossenen Datei) — Skill
  `get_erp_import_status`
- Import sofort auslösen, statt auf den Zeitplan zu warten — Skill
  `trigger_erp_import_run`
- Zeitplan (Cron-Ausdruck/Zeitzone) ändern — Skill `set_erp_import_schedule`
- Manuellen Upload, Zugriffstoken erzeugen/widerrufen und einzelne Dateien
  erneut importieren/löschen bedient der Benutzer direkt auf der Seite — dafür gibt
  es (bewusst, aus Sicherheitsgründen bei Token-Erzeugung) keine Klacksy-Skills.

### Verwandte Seiten

- **Einstellungen-Übersicht** (`/workplace/settings`) — siehe
  `explain_page_settings_overview` für die anderen zwölf Sektionen.
- **Bestellungseingang / Dienstverwaltung** — hier landen die importierten Bestellungen
  als Entwurf ohne Gruppe; Gruppen-Zuweisung und Versiegeln erfolgen von Hand.

### Trigger-Phrasen

- "Wie richte ich den ERP-Import ein?"
- "Was ist ein Drop-Point?"
- "Wie importiere ich Bestellungen automatisch?"
- "How do I upload an ERP order XML file?"
- "Läuft der ERP-Import gerade?" / "Importiere jetzt"
- "Wo muss ich die ERP-Bestell-XML hinkopieren?" / "Where do I copy the order XML to?"
