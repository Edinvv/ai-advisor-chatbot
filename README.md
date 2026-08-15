# AI Advisor Chatbot — Edin Vodopic

## 1. Setup & run

**Prerequisites**

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) installed and running
- An [OpenRouter](https://openrouter.ai/) API key

**Steps**

```bash
# 1. Clone / unzip the project, then enter the directory
cd ai-advisor-chatbot



# 2. Create the environment file with your API key
cp .env.example .env
# Open .env and replace the placeholder with your real key:
# OPENROUTER_API_KEY=sk-or-...

# 3. Start the application
docker compose up
```

Open **http://localhost** in your browser. The backend runs migrations automatically on first start — no manual database setup needed.

To stop: `Ctrl+C`, then `docker compose down`.
Data persists across restarts via a named Docker volume. To wipe it: `docker compose down -v`.

---

## 2. Architecture overview

```
Browser
  └── http://localhost (nginx, port 80)
        ├── /            → React SPA (static files served by nginx)
        └── /api/*       → proxied to backend:8080 (SSE streaming kept unbuffered)

Backend (ASP.NET Core 10, port 8080)
  ├── Api layer          Controllers, SSE streaming endpoint
  ├── Application layer  MediatR commands/queries (CQRS), no framework dependencies
  ├── Infrastructure     EF Core 10 + SQLite, OpenRouter via OpenAI SDK, tool implementations
  └── Domain             Entities: Conversation, Message, TripPlan, SystemPromptConfig

Storage
  └── SQLite file in a named Docker volume (/app/data/advisor.db)
```

**Request flow for a chat message:**

1. Frontend POSTs to `/api/conversations/{id}/messages`
2. nginx proxies it to the backend with `proxy_buffering off`
3. Backend loads conversation history from SQLite, sends to OpenRouter with tool definitions
4. Streamed text chunks are forwarded as SSE events; tool calls are executed server-side and injected back into the model context
5. On `done`, the frontend refreshes the trip plan panel

**Tools available to the model:**

| Tool | What it does |
|---|---|
| `get_weather` | Current conditions via Open-Meteo (free, no key needed) |
| `get_exchange_rate` | Live rates via Open-Meteo's companion FX API |
| `get_visa_requirements` | Stub returning realistic advice based on passport/destination |
| `update_trip_plan` | Upserts a structured `TripPlan` row in SQLite for this conversation |

---

## 3. Key decisions

**Clean Architecture on the backend**

Domain → Application → Infrastructure / Api. Application layer has zero framework dependencies — it knows nothing about HTTP or EF Core. This keeps business logic testable and the boundaries explicit. The added boilerplate is worth it for a codebase that's meant to be read and evaluated.

**SQLite over PostgreSQL**

A single file database is a perfect fit here: no extra Docker service, no connection pooling concerns, trivial backup (copy the file), and EF Core + WAL mode makes it production-capable for low concurrency. The volume mount means data survives container restarts.

**OpenRouter instead of calling OpenAI directly**

OpenRouter lets the model be swapped without changing code — just set a different model string. It also means the same integration works with Claude, GPT, Gemini, or open-source models. The OpenAI-compatible SDK works unchanged.

**SSE streaming over WebSockets**

Server-Sent Events are HTTP-native, work through nginx with one config line (`proxy_buffering off`), require no handshake protocol, and are unidirectional by design — exactly what a streaming chat response needs. WebSockets would add complexity for no benefit here.

**Trip plan as a DB entity, not just a message**

The spec asked for "a distinct, structured thing the traveler can see, come back to, and change." Storing it as a JSON blob in the message thread would make it hard to read back and display. Instead `TripPlan` is its own row, updated via a tool call using a partial-update pattern (only provided fields are overwritten), so the model can refine one field without resetting the rest.

**`useContext` over TanStack Query**

TanStack Query would be the right choice if the app needed cache invalidation, background refetching, optimistic updates, or pagination. For this scope — a handful of API calls, one active conversation at a time — a single context with local state is simpler and easier to follow. Adding a library that does more than you need makes the code harder to read, not easier.

**API key via `.env`, not embedded**

The task says "single command" but also that the key must not be committed. These are in tension. I chose to treat `.env` as a documented prerequisite (one manual step before `docker compose up`) rather than baking a key into the image or using a secrets manager. The `.env.example` file makes the step obvious, and the README spells it out explicitly.

---

## 4. Ambiguities

**"Single command on a clean machine" vs. API key security**

The spec says the app must start with a single command, but also that the API key must not be committed. These are contradictory if taken literally. Options I considered:

- Hardcode a key → ruled out (security violation, explicitly forbidden)
- Prompt for the key at `docker compose up` time → Docker Compose doesn't support interactive prompts cleanly
- Require a `.env` file as a documented prerequisite → chosen. TASK.md says "plus any prerequisites" in the setup section, and an API key is a legitimate prerequisite on any clean machine.

**"Continuity across conversations"**

The spec says: *"The advisor should draw on those earlier conversations when it's relevant — bringing in what it already knows about the traveler."* This describes cross-conversation memory: the model in conversation #3 should know what was said in conversations #1 and #2.

I did not implement full cross-conversation retrieval. What I built instead: the `TripPlan` entity persists per conversation and is visible in the UI, so the traveler can refer back to their plan. The `ConversationSummary` table exists in the schema (with a unique index per conversation) but summary generation was not wired up in time.

The correct implementation would be: after each conversation, generate a summary with the LLM and store it; prepend relevant summaries to the system prompt in new conversations. I document this in Known Limitations.

**Visa requirements tool**

The spec asks the advisor to fetch fresh visa information rather than guess. There is no free, reliable, machine-readable visa requirements API. I implemented a stub that returns structured advice based on passport/destination country rather than calling a real external service. In production this would be replaced with a real data source (e.g. Sherpa, iVisa API).

---

## 5. AI usage

I used Claude Code as the primary development tool throughout, which is what the spec requires. The PROMPTS.jsonl log in the repo captures every prompt and a truncated copy of each response.

**How I worked with it:**

- **Architecture first** — before writing any code, I described what I wanted to build and asked for a review of the approach. Claude flagged things I hadn't thought about (WAL mode for SQLite under Docker, the SSE buffering nginx config, the `min-width: 0` flex fix that prevents overflow).

- **Step-by-step with review stops** — for the frontend I explicitly asked Claude to stop after each logical step so I could review before continuing. This caught a few issues early (a stale IDE language server cache showing false errors, a Vite build that was clean while the editor showed red).

- **Explaining, not just generating** — the Docker setup session was done as a teaching exercise: I asked Claude to explain each Dockerfile instruction and docker-compose option as we wrote them. I understand every line we shipped.

- **Debugging** — when the Docker build failed with a DNS error, Claude diagnosed it correctly (Docker Desktop standby network reset) and identified the root cause of the second failure (missing `.slnx` copy in the Dockerfile) from the error output.

- **I reviewed every generated file** — nothing was accepted without reading it. Several times I asked for reverts when the output wasn't clean (a 12-error frontend step that was rewritten more carefully on the second attempt).

---

## 6. Known limitations

**No cross-conversation memory**

The LLM only sees the current conversation's message history. If a traveler mentions their passport in conversation #1 and asks a visa question in conversation #3, the advisor won't connect them. The `ConversationSummary` entity is in the schema but summary generation was not implemented. Fix: after each conversation, run a summarization prompt and prepend relevant summaries to future system messages.

**Visa tool is a stub**

`get_visa_requirements` returns reasonable-sounding advice but does not call a real API. There is no production-quality free visa requirements service I could integrate without an account and key. The tool interface is in place — swapping in a real provider is a one-file change.

**No delete confirmation**

Clicking × on a conversation deletes it immediately with no undo. Fine for a prototype, not acceptable in a real product.

**No mobile layout**

The three-panel layout (sidebar + chat + trip plan) assumes a wide screen. On mobile it overflows. A responsive design would collapse the sidebar and trip plan panel into togglable drawers.

**Package vulnerability warnings**

`dotnet restore` emits high-severity advisories for `Microsoft.OpenApi 2.0.0` and `SQLitePCLRaw.lib.e_sqlite3 2.1.11`. These are transitive dependencies pulled in by ASP.NET Core and EF Core respectively — not packages I chose directly. Updating them requires waiting for the framework packages to ship patched versions.

**No rate limiting or authentication**

The API is completely open. In production: add rate limiting per IP, and consider at minimum a shared secret for the settings endpoint (anyone can change the system prompt).

**Conversation titles set only on first message**

The title is derived from the first user message. There is no LLM-generated title (e.g. "Weekend in Tokyo"), which would be more descriptive. The infrastructure is there — a one-line change to call the LLM for a short title after the first exchange.

---

## 7. Beyond the spec

**Structured trip plan panel**

The spec asked for "a distinct, structured thing the traveler can see." I went further than a text summary: the panel shows destination, dates, budget, interest tags, and day-by-day itinerary cards with activity lists — all parsed from the structured JSON the model writes via the `update_trip_plan` tool. The plan updates live as the conversation progresses.

**Real-time SSE streaming with cursor animation**

Responses stream token-by-token with a blinking cursor while the model is generating, matching the feel of modern chat interfaces.

**Auto-naming conversations**

New conversations are named from the first message (up to 50 characters) so the sidebar is readable without the user having to label anything.

**Three live tools**

Weather (Open-Meteo), exchange rates, and visa requirements — the advisor actively calls these rather than guessing, which is what the spec required but also what makes it actually useful for trip planning.
