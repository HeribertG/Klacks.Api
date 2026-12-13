---
name: explain_klara_payroll_connector
description: |
  Explains the KLARA payroll connector (period-closing page, admins): hours and days of whole closed
  months go as quantities onto open KLARA payslips after a dry run and explicit confirmation. Covers
  the settings, why a line is blocked, uncertain sends to check in KLARA and clear, why supplements
  are never sent, and that it was never verified against a real KLARA. Use when asked how to send
  payroll to KLARA or why a KLARA line is blocked or uncertain.
category: Query
executionType: Skill
alwaysOn: false
parameters:
  - name: level
    type: enum
    required: false
    enumValues: [short, elements, effects]
triggerKeywords:
  mul:
    - klara
  de:
    - an klara senden
    - klara schnittstelle
  en:
    - send to klara
    - klara connector
synonyms:
  de: [lohndaten an klara senden, klara lohn schnittstelle, warum ist die klara zeile gesperrt, klara versand unsicher, klara api schlüssel]
  en: [send payroll hours to klara, klara payroll connector, why is the klara line blocked, klara send uncertain, klara api key]
  fr: [envoyer les heures à klara, connecteur de paie klara, ligne klara bloquée, envoi klara incertain, clé api klara]
  it: [inviare le ore a klara, connettore paghe klara, riga klara bloccata, invio klara incerto, chiave api klara]
---

# KLARA payroll connector — sending hours to KLARA Lohn

<!-- level:short -->

## Stage 1 — What this is for

An administrator sends the quantities of whole, complete calendar months (hours and days, never
money) as salary items directly onto the open KLARA payslips. Only after a dry run and an explicit
confirmation; never automatically.

**Not live verified:** built from KLARA's public documentation only. KLARA has no test environment,
and the connector has never been tested against a real KLARA account. Every KLARA view shows this
warning. Every sent item lands in the real payroll at once: check the payslips in KLARA before the
payroll run.

<!-- level:elements -->

## Stage 2 — How it works

Where: page Period closing, card (de: "KLARA Lohn – direkt senden", en: "KLARA payroll – send directly",
fr: "Paie KLARA – envoi direct", it: "Paghe KLARA – invio diretto"). Administrators only.

1. **Set up once**, tab (de: "Einstellungen", en: "Settings", fr: "Paramètres", it: "Impostazioni"):
   the KLARA API key (only "stored / not stored" is shown, never the key), the KLARA field holding
   the Klacks staff number (employee number or personnel number), and a KLARA code with its unit
   (hours or days) for worked hours, surcharge hours (one code for all surcharges) and each absence.
   (de: "Verbindung testen", en: "Test connection") only reads the KLARA employee list.
2. Tab (de: "Monat senden", en: "Send month", fr: "Envoyer un mois", it: "Invia mese"): pick the
   month, then (de: "Trockenlauf", en: "Dry run", fr: "Essai à blanc", it: "Prova a vuoto"). It only
   reads, but KLARA may create the current payslip when it is read. The list shows every line per
   person with its reason when blocked, and marks lines whose CSV list was already exported.
3. **Confirm and send:** each line once. Klacks writes every line to its send ledger first. The
   result lists each line as sent, refused, uncertain or not sent; if the request itself fails, the
   state is read back from the ledger. A dry run is valid for a short time only.

A line is blocked when: the period is not complete; there is no KLARA code or the unit differs; the
person is not found, found twice (the number must match exactly, never the name) or not active;
there is no payslip for the month or it is already paid; the code is not addable or takes no
quantity; it was already sent; an earlier send is uncertain; or it is a supplement.

<!-- level:effects -->

## Stage 3 — What actually happens

- A timeout or server error leaves the line **uncertain**: it may or may not be in KLARA. It blocks
  a new send. Tab (de: "Offene Sendungen", en: "Open sends", fr: "Envois en suspens", it: "Invii in
  sospeso"): first check the payslip in KLARA (the remark names the run), then record the finding
  with a note: (de: "In KLARA vorhanden", en: "Found in KLARA") keeps it blocked, (de: "Nicht in
  KLARA", en: "Not in KLARA") lets the next send post it again.
- Klacks only knows what Klacks sent: changes made by hand in KLARA stay invisible.
- **Supplements** are never sent: once the figures or the mapping of a person's month changed after
  a send, nothing more goes to KLARA for that month. Use the CSV list `klara-ch` and correct the
  payslip in KLARA by hand. Lines of an unchanged month that were not sent yet can still be sent.
- If the CSV list was already exported for the month, sending as well books the hours twice.
- On the public playground the connector is switched off.

## Related skills

- `explain_payroll_export_handoff`, `explain_export_formats_model`
