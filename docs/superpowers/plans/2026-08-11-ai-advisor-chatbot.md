# AI Advisor Chatbot — Implementation Plan

**Goal:** Travel advisor chatbot with persistent conversations, live tool-calling, cross-conversation memory, a structured trip plan, and an editable system prompt. Single `docker compose up` startup.

---

## 1. Architecture

Two containers via Docker Compose:
- **backend** — ASP.NET Core 9 Web API on port 8080
- **frontend** — React SPA served by nginx on port 80; nginx proxies `/api/*` to backend (eliminates CORS)

SQLite is a file stored in a named Docker volume mounted into the backend container — no separate DB container needed.

No auth, no user accounts. Single-user design.

```
Browser → nginx:80 → /api/* → backend:8080 → OpenRouter API → model provider
                   → /* → SPA (index.html)
```

---

## 2. Database / Data Model (SQLite + EF Core 9)

Five entities:

| Entity | Key fields |
|---|---|
| `Conversation` | `Id (Guid)`, `Title`, `CreatedAt`, `UpdatedAt` |
| `Message` | `Id`, `ConversationId`, `Role` (user/assistant), `ContentJson` (full content block array as JSON), `IsHidden` (bool — hides tool-result messages from UI), `CreatedAt` |
| `TripPlan` | `Id`, `ConversationId`, `Destination`, `StartDate`, `EndDate`, `BudgetUsd`, `Interests` (JSON), `DayPlans` (JSON), `Notes`, `UpdatedAt` |
| `ConversationSummary` | `Id`, `ConversationId`, `Text`, `GeneratedAt` |
| `SystemPromptConfig` | `Id=1` (singleton), `Content`, `UpdatedAt` |

**Message.ContentJson** stores the message in OpenAI chat format so the conversation history can be reconstructed exactly for the API. Assistant messages include a `tool_calls` array when tools were used; tool result messages have `role = "tool"` and are stored with `IsHidden = true` so they don't appear in the UI. The UI renders messages where `IsHidden = false`, extracting the text content for display.

EF Core migrations manage schema. DB is seeded with a default system prompt on first run.

---

## 3. ASP.NET Core API

### Endpoints

| Method | Path | Purpose |
|---|---|---|
| `GET` | `/api/conversations` | List all conversations |
| `POST` | `/api/conversations` | Create new conversation |
| `DELETE` | `/api/conversations/{id}` | Delete conversation + messages + plan |
| `GET` | `/api/conversations/{id}/messages` | Get all (non-hidden) messages |
| `POST` | `/api/conversations/{id}/chat` | Send message, stream response (SSE) |
| `GET` | `/api/conversations/{id}/trip-plan` | Get trip plan |
| `PUT` | `/api/conversations/{id}/trip-plan` | Update trip plan |
| `GET` | `/api/system-prompt` | Get current system prompt |
| `PUT` | `/api/system-prompt` | Update system prompt |

### SSE streaming protocol

The `/chat` endpoint sets `Content-Type: text/event-stream` and writes newline-delimited JSON objects:

```
data: {"type":"text","content":"Let me check..."}\n\n
data: {"type":"tool_start","name":"get_weather"}\n\n
data: {"type":"tool_end","name":"get_weather","result":"22°C, sunny"}\n\n
data: {"type":"text","content":"The weather in Paris is..."}\n\n
data: {"type":"done"}\n\n
```

This lets the frontend show real-time text and tool activity indicators.

### Services

- **`ConversationService`** — DB CRUD, message persistence
- **`LlmService`** — builds OpenAI-format params, runs streaming tool loop against OpenRouter, yields `StreamChunk` objects
- **`SummaryService`** — generates conversation summaries via OpenRouter (cheap model) and returns memory context for injection
- **`ToolExecutor`** — dispatches tool calls by name to the right tool implementation

---

## 4. React Frontend

### Tech
React 18 + TypeScript 5, Vite 6, React Router 6, TanStack Query v5, no component library (plain CSS).

### Pages & layout

```
/ (ChatPage)
  ├── Left panel: ConversationList + New button
  ├── Center: ChatWindow (messages + input)
  └── Right panel: TripPlanPanel (collapsible)

/settings (SettingsPage)
  └── Textarea for system prompt + Save button
```

### Key components

| Component | Responsibility |
|---|---|
| `ConversationList` | List + delete + create |
| `ChatWindow` | Message history + text input |
| `MessageBubble` | Renders text content; handles assistant/user styles |
| `ToolCallIndicator` | Shows spinner while tool is running |
| `StreamingMessage` | Accumulates streaming text chunks in real time |
| `TripPlanPanel` | Shows/edits trip plan fields |

### Streaming hook (`useChat`)

Uses `fetch` with `ReadableStream` reader to consume SSE. Parses `data:` lines, dispatches on `type`: appends text chunks to the current message, shows/hides tool indicators, marks done.

---

## 5. LLM Integration (OpenRouter via OpenAI C# SDK)

**API:** OpenRouter (`https://openrouter.ai/api/v1`) — OpenAI-compatible endpoint, no Anthropic SDK needed.

**Package:** `dotnet add package OpenAI` (the official Microsoft/OpenAI .NET client; supports custom base URLs).

**Configuration:**
```
Base URL : https://openrouter.ai/api/v1
Auth     : Authorization: Bearer $OPENROUTER_API_KEY   (injected from env, never hardcoded)
Headers  : HTTP-Referer: http://localhost:3000, X-Title: AI Travel Advisor
```

**Models (verify exact IDs at openrouter.ai/models before implementing):**
- Main chat: `anthropic/claude-sonnet-4-5` — good quality/cost, supports streaming + tool calling
- Summaries: `anthropic/claude-haiku-4-5` — fast, cheap non-streaming call

**Tool calling format:** OpenAI function-calling format (`tools` array with `type: "function"` objects; assistant responses carry `tool_calls`; tool results are sent as `role: "tool"` messages).

**`LlmService.StreamChatAsync(conversationId, userMessage)`** returns `IAsyncEnumerable<StreamChunk>`:

1. Load messages from DB → reconstruct OpenAI `ChatMessage` list (user/assistant/tool roles)
2. Load system prompt from DB + prepend memory context from `SummaryService` as a system message
3. Save the user message to DB
4. Call the OpenAI client's streaming chat completions endpoint with all tools registered
5. Yield `StreamChunk("text", delta)` as text deltas arrive
6. Accumulate the full response; when the stream ends, check `finish_reason`
7. If `finish_reason == "tool_calls"`: execute tools via `ToolExecutor`, yield `tool_start`/`tool_end` chunks, send tool results as `role: "tool"` messages, loop back to step 4
8. If `finish_reason == "stop"`: save the assembled assistant message (with any `tool_calls`) to DB, yield `done`

**Security:** `OPENROUTER_API_KEY` is read server-side from environment only. It is never returned by any API endpoint, never included in frontend builds, and never logged.

---

## 6. Tool Calling for Live Data

Three tools registered in every chat request:

### `get_weather`
- **Input:** `location` (string), `date` (string, optional — defaults to today)
- **Implementation:** Geocode via Open-Meteo geocoding API, then fetch current/forecast weather from Open-Meteo forecast API
- **No API key required**

### `get_exchange_rate`
- **Input:** `from` (ISO 4217 code), `to` (ISO 4217 code), `amount` (number, optional)
- **Implementation:** `GET https://api.frankfurter.app/latest?from={from}&to={to}&amount={amount}`
- **No API key required**

### `get_visa_requirements`
- **Input:** `passport_country` (ISO 3166-1 alpha-2), `destination_country` (ISO 3166-1 alpha-2)
- **Implementation:** Static JSON lookup table covering ~50 common passport/destination pairs; returns generic advisory for uncovered pairs
- **Note in README:** Static data is illustrative; always check official government sources

### `update_trip_plan`
- **Input:** `destination`, `start_date`, `end_date`, `budget_usd`, `interests[]`, `day_plans[]`, `notes` (all optional)
- **Implementation:** Upserts the `TripPlan` record in DB for this conversation
- **Returns:** `"Trip plan updated."` — Claude continues the response

The system prompt instructs Claude to call `update_trip_plan` proactively whenever trip details surface.

---

## 7. Conversation Memory (Cross-Conversation)

**Goal:** The advisor knows what was discussed in past conversations.

**Approach:**
1. `ConversationSummary` stores a one-paragraph summary of each conversation
2. Generated lazily: when `ClaudeService` builds context for a request, it calls `SummaryService.EnsureSummaryAsync()` on recent conversations (not the current one) that have ≥ 4 messages and no summary yet
3. Summary call to `anthropic/claude-haiku-4-5` via OpenRouter (non-streaming, single call): "Summarize this travel planning conversation in 2–3 sentences: what destination was discussed, what was decided, what the traveler shared about themselves."
4. The summaries of the last 5 conversations are prepended to the system prompt as a "Context from previous conversations:" block

**Tradeoff:** Summary generation adds ~1–2s latency when a new conversation starts for the first time. Acceptable for a take-home; a real app would generate summaries asynchronously after each conversation.

---

## 8. Trip Plan

A `TripPlan` is created/upserted per conversation when Claude calls `update_trip_plan`. It is:
- **Viewable** in the right panel of the chat UI
- **Editable** via the frontend panel (PUT `/api/conversations/{id}/trip-plan`)
- **Persistent** in SQLite; survives page refreshes and session restarts

`DayPlans` is stored as JSON: `[{day: 1, title: "Arrival", activities: ["Check in", "Explore Old Town"]}, ...]`

The panel shows destination, date range, budget, interests as editable fields, and day plans as a collapsible list. Changes from the UI are saved immediately via PUT.

---

## 9. Docker Compose

**docker-compose.yml** with two services:

```yaml
services:
  backend:
    build: ./backend
    environment:
      - OPENROUTER_API_KEY=${OPENROUTER_API_KEY}
      - ConnectionStrings__Default=Data Source=/data/advisor.db
    volumes:
      - sqlite_data:/data

  frontend:
    build: ./frontend
    ports:
      - "3000:80"
    depends_on:
      - backend

volumes:
  sqlite_data:
```

`OPENROUTER_API_KEY` is passed to the backend container via Docker Compose env substitution from the host's `.env` file. It never touches the frontend build or image.

**Backend Dockerfile:** multi-stage — `sdk:9.0` build stage → `aspnet:9.0` runtime image. Runs EF Core migrations on startup (`Database.MigrateAsync()` in `Program.cs`).

**Frontend Dockerfile:** multi-stage — `node:22-alpine` build stage (`npm ci && npm run build`) → `nginx:alpine` serving `/dist`. nginx config proxies `/api` to `http://backend:8080`.

**.env.example** (committed): `OPENROUTER_API_KEY=sk-or-replace-with-your-key`. The real `.env` is gitignored.

---

## 10. Testing

**Backend (xUnit):**
- `ConversationServiceTests` — in-memory SQLite via EF Core; test create/list/delete/message persistence
- `ToolExecutorTests` — unit test each tool with mocked `HttpClient` (MockHttpMessageHandler); verify correct URL construction and response parsing
- `ConversationsApiTests` (integration) — `WebApplicationFactory<Program>` with in-memory SQLite; test CRUD endpoints return correct status codes and shapes

**Frontend:**
- TypeScript strict mode serves as the primary correctness check
- No automated browser tests for the take-home (noted as a limitation in README)

**Manual smoke test checklist** (included in README under "Setup & run"):
1. Start a new conversation, ask about Paris → expect a coherent travel response
2. Ask for current weather in Paris → expect tool call and real data
3. Ask for USD → EUR rate → expect tool call and real rate
4. Ask about US passport in Japan → expect visa info
5. Ask about flight dates → expect trip plan to update in the panel
6. Create a second conversation, ask "what did we discuss before?" → expect memory reference
7. Edit system prompt → send a message → verify changed behavior
8. Delete a conversation → verify it disappears from list

---

## Implementation Order

1. Project scaffold (sln, API project, test project, Vite frontend, Docker Compose skeletons)
2. Data layer (entities, DbContext, migration, seed)
3. Conversations CRUD API + tests
4. LlmService streaming chat via OpenRouter + tool loop + tool implementations
5. Cross-conversation memory (SummaryService)
6. Trip plan (update_trip_plan tool + controller)
7. System prompt controller
8. Frontend (all React code: layout, chat, trip panel, settings)
9. README + final polish
