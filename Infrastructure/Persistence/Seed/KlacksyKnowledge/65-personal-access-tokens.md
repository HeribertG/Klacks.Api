---
name: explain_personal_access_tokens
description: |
  Explains what a personal access token is for and how it differs from signing in directly: it
  carries the rights of the account that created it, but in one of two modes: read only (default
  for a manually created token) or read and change. One exception is deliberate — a token can never be used to mint a further token for itself, only an
  actual sign-in can do that, so a leaked token cannot multiply itself. Also covers the default and
  allowed length of its validity. Use this when asked what a token can do or how long it lasts.
category: Query
executionType: Skill
alwaysOn: false
triggerKeywords:
  mul:
    - token
  de:
    - persönliches token
    - token gültigkeit
  en:
    - personal token
    - token validity
synonyms:
  de: [token hat dieselben rechte wie login, mit token weitere token erstellen, wie lange ist ein zugriffstoken gültig, gültigkeitsdauer eines zugriffstokens, maximale laufzeit eines tokens]
  en: [token carries the same rights as login, create a new token using a token itself, how long is a personal access token valid, validity period of an access token, maximum lifetime of a token]
  fr: [le jeton a les mêmes droits que la connexion, durée de validité maximale d'un jeton]
  it: [il token ha gli stessi diritti del login, durata massima di validità di un token]
---

# Personal access tokens — the owner's rights, read only or read and change

## Core idea (one sentence)

A personal access token acts like the person who created it, in one of two modes, with a
deliberate carve-out: it cannot be used to create a further token for itself.

## Two modes: read only or read and change

When a request arrives carrying a token instead of a normal sign-in, the system rebuilds the roles
and permissions the token's owner would have from a fresh login. The mode then limits what the token
may do. **Read only** (the default for a token created by hand) lets a tool look things up but not
change anything. **Read and change** allows tool use that changes data, within the rights of the
owner. Tokens that an AI tool received by connecting through the sign-in page (OAuth, see
`explain_oauth_connections`) are valid for 30 days, are read only unless the user chose read and
change on the consent page, and are named after the connected tool.

## The one thing a token cannot do

Creating a new personal access token always requires an actual sign-in — presenting a token to mint
another one is refused. This is a deliberate choice: if a token could create further tokens, a
single leaked one could multiply itself indefinitely, and revoking the original would no longer
contain the damage. Requiring a real sign-in for this one step puts a hard ceiling on what a stolen
token can do.

## Who may have tokens

Only Admin accounts can have working personal access tokens (owner decision 2026-11-22: connecting an
external tool sends personnel data to its provider, a decision of the responsible person). A Supervisor
or planner account cannot create one, cannot connect an external application such as an AI assistant
through its sign-in page either, and any token it still holds is refused when used. Tokens a Supervisor
created earlier stop working as soon as the installation runs a version with this rule; they are not
deleted and expire on their own.

## Where tokens are managed

In Settings (Admin only), expert mode, section "System", card (de: "KI-Werkzeuge", en: "AI tools"; headline de: "KI-Werkzeuge verbinden", en: "Connect AI tools"): the tab (de: "Verbundene Werkzeuge", en: "Connected tools") lists the own tokens, creates a new
one (its value is shown once with a copy button) and revokes one. Tokens an AI tool received through the
sign-in page appear there too, named after the tool. The tab (de: "Verbinden", en: "Connect") shows the
address to enter in the tool. Switching the sign-in page off in the tab (de: "Regeln", en: "Rules") stops only the tokens of
tools connected through the sign-in page; tokens created by hand keep working.

## How long a token lasts

A newly created token is valid for 365 days unless a different length is chosen, and the chosen
length must fall between 1 and 730 days. There is no option for a token that never expires.

## Related skills

- `create_personal_access_token` — issue a new token, choosing its validity within the allowed range
  (always requires an actual sign-in)
- `explain_oauth_connections` — how an AI tool connects by itself and which tools are trusted
- `list_personal_access_tokens` / `revoke_personal_access_token` — manage existing tokens

## Trigger phrases

- "Kann ich mit einem Token einen weiteren Token erstellen?"
- "Wie lange ist mein Zugriffstoken gültig?"
- "Can a personal access token only read, or also change data?"
- "Can I use a token to create another token?"
