---
name: explain_oauth_connections
---

# Connecting an AI tool to Klacks: administrators only, trusted tools only, read only unless chosen otherwise

An AI tool such as Claude or ChatGPT can work with Klacks through the address of the Klacks MCP interface. Only an administrator may connect a tool, each with their own account. The tool signs in through the Klacks sign-in page (OAuth) or with an access token.

<!-- level:short -->

## What it is and who may do it

One settings card: Settings (Admin only), expert mode on, section "System", card (de: "KI-Werkzeuge", en: "AI tools"), headline (de: "KI-Werkzeuge verbinden", en: "Connect AI tools"). Three tabs: (de: "Verbinden", en: "Connect"; opens first) with the address to enter in the tool, (de: "Verbundene Werkzeuge", en: "Connected tools") with the access tokens, and (de: "Regeln", en: "Rules") with the switches. Supervisors and planners do not see the card.

Connecting is administrator work (owner decision 2026-11-22): a connected tool sends personnel data to the tool's provider, a data-flow decision of the responsible person. The tool acts under the administrator's name and rights (tool use is capped at Supervisor level, yet an Admin token sees all groups). A Supervisor or planner who tries is refused on the sign-in page with the message that only an administrator account may connect a tool. Access tokens a Supervisor received earlier stop working at once with this rule; they are not deleted and run out on their own.

Flow: the tool asks for a connection, Klacks shows the sign-in page, the administrator signs in and confirms, the tool receives an access token. It is valid 30 days (24 hours on the public demo), appears in "Connected tools" under the tool's name and can be revoked there at any time.

## Which address to enter

The tab "Connect" shows the address with a copy button, for example `https://klacks.example.com/mcp`: the configured public address of the installation plus `/mcp`, the same one the tool discovers by itself.

- **Tools on the internet** such as Claude or ChatGPT: create an own connection (connector, MCP server) in the tool and enter the address. The tool opens the sign-in page. Klacks must be reachable from the internet over https.
- **Programs on this computer** such as Claude Code, Cursor or VS Code: enter the address in the program; sign in through the sign-in page or with an access token from "Connected tools".
- **Office PC installation** (Windows without Docker): reachable only on the same computer (address `localhost`). Tools on the internet cannot reach it, programs on the same computer can. The card says so.

## What the sign-in page shows

Title "Connect an external AI tool to Klacks", the tool's name and, large beneath it, the address the access is handed to: always from the list of trusted targets, never from a name the tool announces. For a local program a warning adds host and port and says anyone who can run programs on this computer could receive the access. Then **Read only** (preselected) or **Read and change**, the validity, and the sign-in with email and password. The page uses the browser language, else the installation language, else English.

<!-- level:elements -->

## Which tools are trusted from the start

- **Claude** (claude.ai and claude.com) and **ChatGPT**: always.
- **Programs on the same computer**: while the switch for programs on this computer is on (default). Shown as "Program on this computer" with the port.
- **Every other tool** is refused until an administrator adds its return address as an own trusted target (tab "Rules", collapsed advanced area). A target is the full https return address of the tool including its path, exactly as the tool uses it.

## Why a tool is refused

When the tool registers with an untrusted address, Klacks answers "Redirect target '…' is not trusted". The quoted part is only scheme and host (for example `https://example.com`), and the tool decides whether it shows the text. Scheme and host are not enough as an own target: the full return address with its path is needed, usually from the tool's documentation. Other causes: a local program while the switch for programs on this computer is off, or the sign-in page switched off. A tool that sends several return addresses is connected through the trusted ones; only when none is trusted is it refused.

<!-- level:effects -->

## Read only or also change data

Read only is preselected: the tool can look things up but not change anything. Read and change must be chosen on purpose and is offered only while "allow changes" is on (default). If that switch is turned off after the user confirmed but before the tool collected its token, the connection is refused and must be started again. Tokens already issued keep their mode.

## What the switches in the tab "Rules" do

- **Allow sign-in through the sign-in page** (default on). Off: no tool can connect through the sign-in page, and tools connected that way lose access until it is switched on again. Access tokens created by hand in "Connected tools" keep working.
- **Allow changes**: off offers only "Read only".
- **Allow programs on this computer**: switch off on a terminal server, because another user on the same machine could intercept the connection.
- **Own trusted targets** for further tools, in the collapsed advanced area; only administrators change them.

## Trigger phrases

- "Why is my AI tool refused when it tries to connect?"
- "Wie verbinde ich Claude oder ChatGPT mit Klacks?"
- "Welche Adresse trage ich im KI-Werkzeug ein?"
- "Kann ein Supervisor ein KI-Werkzeug verbinden?"
- "Can the tool change my data after connecting?"
