---
name: explain_roles_and_permissions
description: |
  Explains the two permission levels a login account can be given — Supervisor and Admin — what each
  one may do, and that an account without either is a planner: it reads and plans. Covers the boundary that settings,
  user administration and closing a period are administrator-only, that a login account is separate
  from a person's staff record, and what a personal access token is for. Use this when the user asks
  who may do what, why an action is refused, or how to give somebody more rights.
category: Query
executionType: Skill
alwaysOn: false
triggerKeywords:
  - rechte
  - berechtigung
  - rolle
  - supervisor
  - darf nicht
  - keine berechtigung
  - zugriffstoken
synonyms:
  de: [rechte, berechtigung, rolle, supervisor, administrator, darf das nicht, keine berechtigung, benutzer anlegen, mehr rechte geben, zugriffstoken, benutzerkonto]
  en: [permissions, rights, role, supervisor, administrator, not allowed, no permission, create a user, grant more rights, access token, login account]
  fr: [droits, autorisation, rôle, superviseur, administrateur, non autorisé, créer un utilisateur, jeton d accès]
  it: [diritti, autorizzazione, ruolo, supervisore, amministratore, non autorizzato, creare un utente, token di accesso]
---

# Who may do what

## Core idea (one sentence)

There are exactly two permission levels that can be granted to a login account, and everything else
that sounds like a role is a job description, not a permission.

## Roles are work areas

Each level stands for a work area, and every right follows from it:

- **Planner** (no role): creates and maintains the plan — placing, changing and removing entries,
  autofill, recording absences.
- **Supervisor**: orders and shifts (create, edit, seal, cut and delete them, containers included),
  creating and maintaining employees (their contract assignments and group memberships included),
  creating subgroups inside the groups he sees, plus all planner work.
- **Admin**: all settings — among them the contract templates and the group structure (creating root
  groups, moving, locating and deleting groups, and each group's payment interval and holiday calendar), the scheduling rules, the absence types with their extended
  absences, the monthly target hours, the individual periods, the countries and states, and user
  administration — plus deleting employees and other master data, plus everything a Supervisor and a
  planner may do. Everybody still sees the absence types, countries and states, because planning and
  addresses need them.

So assigning a contract to a person or putting a person into a group is employee maintenance
(Supervisor), while creating or changing the contract template or the group structure is a setting (Admin).
The one exception (owner decision 2026-11-08): a Supervisor may create a subgroup under any group he
sees — for example one subgroup only with placeholders and provisional shifts for a large event — and
may change name, description and validity of the groups below his root group, and their members. He may
not create a new root group, not rename or end his own root group, not move, locate or delete a group,
and not change payment interval or holiday calendar: a subgroup he creates takes both from its parent
group, so it can be planned at once (an Admin gets them pre-filled and may change them).

## The two levels

**Supervisor** may create and edit employees and addresses — assigning their contracts and putting
them into groups or taking them out included — and may create, edit and delete orders and shifts
(a sealed order only while nothing is planned on it), but may not delete employees. Contract
templates, the group structure (apart from creating and editing subgroups, see above), the scheduling rules, the absence types and their extended absences,
the monthly target hours, the individual periods and the countries and states are settings and stay
with Admin (owner decision 2026-11-08: all settings are Admin work); a Supervisor cannot create,
change or delete them, neither on a page nor through Klacksy. He still sees the absence types (to book
absences) and the countries and states (in addresses). A
Supervisor may approve a day or a group in the schedule as well as withdraw that approval again.

**Admin** may do everything a Supervisor may, plus: all settings including user administration
itself, the contract templates, the group structure, the scheduling rules, the absence types and
their extended absences, the monthly target hours, the individual periods, the countries and states,
deleting employees,
groups and contracts, closing and reopening payroll periods, and the specially protected areas such
as identity providers, reports and calendar rules.

An account with **neither** is a planner: it can read everything it is allowed to see and can still
plan — place, change and remove entries in the schedule, let the automatic planning (autofill) fill a
group it sees and accept or reject the resulting scenario, record absences, record, change and delete
expenses, plan notes and planning commands (the day keywords such as FREE or EARLY), write client
notes and work with Klacksy. It cannot create or edit master data (employees, orders and
shifts, contract templates, groups) and has no settings. Confirming individual working times needs no particular level either.

Levels are granted in user administration (Settings, Admin only). Every account row has ONE dropdown in the column (de: "RECHTE", en: "RIGHTS", fr: "DROITS", it: "DIRITTI") with exactly three choices: (de: "Planer", en: "Planner", fr: "Planificateur", it: "Pianificatore") = no role, (de: "Supervisor", en: "Supervisor") = role Supervisor only, and (de: "Admin", en: "Admin") = role Admin only. Choosing Admin makes the account an administrator and withdraws the separate Supervisor role, because Admin includes everything a Supervisor may do; an account that happens to hold both roles is shown as Admin. A change takes effect immediately, without a separate save. If the server refuses a change (for example the last active administrator may not lose the Admin role), an error is shown and the row afterwards shows the level that is really stored (when the Admin role is the refused part, nothing has changed). The row of the account that is signed in is read-only.

## The planner is the level without a role

There is no separate "planner" role to grant: an account without Supervisor or Admin is the planner
level described above — it reads and plans. Supervisor adds orders, shifts, employees and
approvals on top; Admin adds the settings.

## Only Supervisor and Admin

The following belong to Supervisor and Admin only, never to a planner account: changing Klacksy's
autonomy level, recurring tasks and starting or approving multi-step plans. A planner may still look at the
multi-step plans of their own account and abort one that is still running.

The inbox (received e-mails) is also for Supervisor and Admin only; deleting e-mails for good, mail
folders and spam rules are for the Admin alone. Proactive governance is Admin-only, and the messaging
page needs Supervisor or Admin and an active messaging add-on.

## Only Admin: AI tools and access tokens

Connecting an external AI tool (Claude, ChatGPT, Claude Code and others) and creating personal access tokens
are Admin only (owner decision 2026-11-22), on the sign-in page, in the settings card (de: "KI-Werkzeuge", en: "AI tools") and through Klacksy. Reason: a connected tool sends personnel data to its provider,
a data-flow decision of the responsible person. A Supervisor or planner who tries to connect a tool is
refused; tokens a Supervisor held before no longer work.

## Placeholders and provisional shifts

Creating placeholders (rows for people who are not in the system yet) and converting one into an employee
or an external employee are Supervisor and Admin work, like creating and editing any staff record. A
planner plans on the placeholders that exist; deleting one is Admin-only (`explain_placeholder_employees`).

Placeholders and provisional shifts (`explain_scenario_variant_keys`, formerly called keys) are prepared in the
menu ⋮ (de: "Weitere Aktionen", en: "More actions") of the schedule toolbar, which only a Supervisor or an Admin
sees. Each entry needs its own right: (de: "Platzhalter anlegen", en: "Create placeholders") the right to create
employees, (de: "Vorläufige Dienste verwalten", en: "Manage provisional shifts") the right to edit shifts. An account
without either right sees no menu. A planner without a role still chooses existing provisional shifts when creating
a scenario.

## Where the boundary sits

The dividing line that matters in practice: **settings, user administration and closing a period are
administrator-only.** A Supervisor can approve every day of a month and still not be able to close
it. If an action is refused despite the person "being allowed to plan", this boundary is almost
always the reason. Example: a planner may recalculate the hours of open periods, but recalculating a frozen (closed
and exported) period is administrator-only and needs a reason.

## The assistant's own configuration

Creating or changing an assistant agent (its name, display name and description) is **Admin-only**. Everybody
may use the assistant; only an administrator may change how it is configured.

## Login account and staff record are separate

A login account does not have to be linked to a person's staff record, and a member of staff does not
automatically have a login. User administration and people administration are two different areas —
creating somebody as staff does not give them a way in.

The account currently signed in is shown in user administration but cannot edit itself there, change
its own rights, or delete itself.

## Personal access tokens

A token lets an external program sign in to Klacks on the user's behalf — for connecting other AI
tools, for instance. Only an Admin can have working tokens. It is shown **once, in plain text, at
creation** and cannot be retrieved afterwards; it can only be revoked and replaced. A token carries the
rights of the account that created it (`explain_personal_access_tokens`, `explain_oauth_connections`).

## Related skills

- `list_system_users` / `create_user` / `delete_system_user` — login accounts
- `get_user_permissions` / `assign_user_permissions` — read and grant a level
- `update_my_account` — one's own account
- `create_personal_access_token` / `list_personal_access_tokens` / `revoke_personal_access_token`
- `explain_oauth_connections` — connecting an AI tool, Admin only

## Trigger phrases

- "Why am I not allowed to do that?"
- "Give this person the right to close periods."
- "What is the difference between Supervisor and Admin?"
- "Create a login for the new colleague."
- "Wozu brauche ich ein Zugriffstoken?"
