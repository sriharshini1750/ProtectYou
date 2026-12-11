# ProtectYou Claims Workbench

A workbench for claims adjusters at ProtectYou Insurance to manage their caseload, review claim details, update claim status, attach documents and communicate with partner repairers, across motor and property claims.

- **Backend:** ASP.NET Core Web API on .NET 10, EF Core, SQLite (`backend/ClaimsWorkbench.Api`)
- **Frontend:** Angular 21 with Angular Material (`frontend`)
- **AI Working Journal:** [`docs/AI_WORKING_JOURNAL.md`](docs/AI_WORKING_JOURNAL.md)

---

## Running locally

### Prerequisites

- .NET SDK 10 (`dotnet --version`)
- Node.js 20+ and npm

### 1. Start the API (port 5033)

```bash
cd backend/ClaimsWorkbench.Api
dotnet run --launch-profile http
```

On first start the API creates `claims.db` (SQLite) in the project folder and fills it with demo data: one adjuster (`1750`), 10 repairers and 110 claims with their history. The data comes from `ClaimsDbSeeder` with a fixed random seed, so every machine gets the same claims. The database file itself is git-ignored.

To reset to the demo data, stop the API, delete `claims.db` and the `uploads/` folder, and start it again.

The OpenAPI document is served at `http://localhost:5033/openapi/v1.json` in Development.

### 2. Start the frontend (port 4200)

```bash
cd frontend
npm install
npm start
```

Open `http://localhost:4200`. The dev server proxies `/api/*` to `http://localhost:5033` (`frontend/proxy.conf.json`), so there is no CORS setup to manage.

> After changing C# code, restart the API, or run `dotnet watch run --launch-profile http` so it restarts on save. `ng serve` reloads frontend changes on its own.

---

## Running the tests

```bash
cd backend
dotnet test
```

43 tests in `backend/ClaimsWorkbench.Tests`, in two layers:

| Layer | What it covers |
|---|---|
| **Unit** (`Unit/`, NSubstitute stand-ins for repositories) | `ClaimService`: allowed and blocked status changes, repairer required and type-matched, empty name and negative estimate rejected, PATCH changes only the fields sent, which history events are recorded, exposure per currency excluding revoked claims. `ClaimFileService`: rejected types (including SVG) and sizes, and the stored file deleted when saving its record fails. `ClaimMessageService`: repairer required, empty messages rejected, recorded replies attributed to the repairer. |
| **Integration** (`Integration/`, `WebApplicationFactory`) | The real API in memory against a throwaway, seeded SQLite database: filtered paging, 400 for an invalid page or status change with its message, PATCH plus its history entry, file upload, list and download round trip, SVG rejected, summary totals, 404s for unknown claims. |

The tests never touch your local `claims.db`: each run uses its own temporary database and upload folder.

---

## What an adjuster can do

| Need | How it works |
|---|---|
| See their workload at a glance | Summary tiles above the caseload: open claims, outstanding exposure, high-priority open claims, counts by status |
| Work through the caseload | Claims assigned to them, most recently updated first, loaded 10 at a time as they scroll |
| Find a claim quickly | Search by claim number or claimant name; filter by type, status, priority; sort by incident date |
| Review a claim | A claim opens in its own workspace with a side nav: **Summary**, **Files**, **Messages**, **History**. The claim number and status/priority badges stay visible on every tab. |
| Update a claim | On Summary, each card has its own **Edit** button. Only that card's editable fields become inputs; the rest stay read-only. Save sends only those fields. |
| Keep notes | The description is always editable and saves 800 ms after typing stops, or immediately on leaving the field |
| Assign a repairer | Dropdown of repairers who handle the claim's type (motor or property) |
| Move a claim through its lifecycle | Status changes are validated on the server; an invalid move shows the reason |
| Attach evidence | Files tab: upload photos or PDFs (several at once), see image previews, open or download them |
| Talk to the repairer | Messages tab: a thread with the assigned repairer and their contact details; send a message, or log a reply the repairer gave by phone or email |
| See what happened | History tab: a timeline of every status, priority, repairer, estimate and claimant change, upload and message |

---

## API contract

The backend owns the contract: it publishes an OpenAPI document at `/openapi/v1.json`, and the frontend's TypeScript models (`frontend/src/app/models/claim.ts`) mirror it. Generating those models from the OpenAPI document would remove the manual step.

| Method | Route | Purpose |
|---|---|---|
| `GET` | `/api/claims/adjuster/{adjusterId}` | Caseload. Query: `search`, `status`, `priority`, `type`, `market`, `sortBy` (`UpdatedAt`, `CreatedAt`, `IncidentDate`, `ClaimNumber`, `Priority`), `descending`, `page`, `pageSize` (max 100). Returns `{ items, page, pageSize, totalCount, totalPages }`. |
| `GET` | `/api/claims/adjuster/{adjusterId}/summary` | Open and total claims, high-priority open, open claims without an estimate, counts by status, outstanding exposure per currency. |
| `GET` | `/api/claims/{claimId}` | One claim. |
| `PATCH` | `/api/claims/{claimId}` | Partial update: only fields present in the body change. Records history events for real changes. |
| `GET` | `/api/claims/{claimId}/events` | The claim's history, newest first. |
| `GET` | `/api/claims/{claimId}/files` | The claim's files (metadata and a `contentUrl`, never the disk path). |
| `POST` | `/api/claims/{claimId}/files` | Upload one file as multipart form field `file`. JPEG, PNG, WebP, GIF or PDF, up to 10 MB. Returns `201`. |
| `GET` | `/api/claims/{claimId}/files/{fileId}/content` | The file itself, inline; add `?download=true` to download. |
| `GET` | `/api/claims/{claimId}/messages` | The repairer thread, oldest first. |
| `POST` | `/api/claims/{claimId}/messages` | `{ "body": "...", "direction": "ToRepairer" \| "FromRepairer" }`. Needs an assigned repairer; up to 2000 characters. |
| `GET` | `/api/repairers?type=Motor` | Repairers, optionally filtered by claim type, sorted by name. |

Conventions:
- Broken business rules and invalid input return `400` as ProblemDetails with a readable `detail` message, which the UI shows as is. Unknown claims or files return `404`.
- Enums travel as strings (`"AssignedToRepairer"`, not `1`). Invalid query values (`page=0`, `status=Foo`) return `400` automatically.
- Timestamps are UTC and always carry a `Z`.

Example requests are in `backend/ClaimsWorkbench.Api/ClaimsWorkbench.Api.http`.

---

## Architecture

```
Angular
  claims-list (caseload + summary)
  claim-shell ── summary | files | messages | history     ClaimStore: the open claim
   │  HTTP/JSON via /api proxy
   ▼
Controllers ──► Services (business rules) ──► Repositories (EF Core) ──► SQLite
                     │                                                 └─► IFileStorage ──► uploads/ on disk
                     └─ ClaimEventFactory (history entries)
```

- **Controllers** handle HTTP only: binding, status codes, mapping `ClaimValidationException` to `400`.
- **Services** hold the rules: which fields an update may change, the status lifecycle, repairer/claim type matching, what counts as outstanding exposure, file type and size limits, and which changes become history events.
- **Repositories** only query and save. Filtering, sorting and paging run in SQLite. A claim and its history events, a file record and its upload event, a message and its event are each saved in one `SaveChanges`, so in one transaction.
- **File storage** is behind `IFileStorage` (local disk today), so moving to blob storage means one new implementation.
- Every layer depends on an interface. Services and repositories are **scoped**, matching the per-request `DbContext`; file storage is a singleton.

### Domain model

| Entity | Key fields |
|---|---|
| `Claim` | claim number, type (Motor/Property), status, priority, market, currency, policy number, claimant name/email, incident date, description, estimated amount, assigned adjuster, repairer, created/updated |
| `ClaimEvent` | the claim's history: type (status, priority, repairer, estimate, claimant, file, message), description, from/to values, who, when. Only ever added, never edited. |
| `ClaimFile` | document metadata: original name, MIME type, size, storage path, uploader, time |
| `ClaimMessage` | repairer thread: direction (to or from the repairer), body, sender, time |
| `Repairer` | name, type it handles, market, contact details |
| `User` (adjuster) | name, username, market |

Claimant and policy are fields on the claim rather than their own entities: in this scope the workbench never edits a claimant or policy independently of a claim. They would become entities once one claimant or policy spans several claims.

### Claim status lifecycle

| From | Allowed to |
|---|---|
| New | AssignedToRepairer, Revoked |
| AssignedToRepairer | Approved, Revoked |
| Approved | Revoked |
| Revoked | — (final) |

Moving to `AssignedToRepairer` requires a repairer, and a repairer must handle the claim's type.

### Frontend state

- Each page keeps its own state in **signals**; **RxJS** handles request timing: debounced search and autosave, and `switchMap` so a slow older response never overwrites a newer one.
- **`ClaimStore`** is provided by the claim workspace, so every open claim gets its own instance, dropped when you leave. The shell loads the claim once; the tabs read it, and Summary writes saved changes back, so the header badges update without a refetch. Child tabs render only after the claim has loaded.

---

## Key design decisions

| Decision | Why | Alternatives considered |
|---|---|---|
| **One API service** (modular monolith) | One team, one data store, a small domain. Clear internal layers keep a later split possible. | Separate claims / documents / messaging services: more operational cost than value at this size. Messaging is the first candidate to split (see below). |
| **.NET Web API with controllers** | Familiar, strongly typed, built-in model validation and ProblemDetails. | Minimal APIs: less ceremony, but controllers keep the layering obvious for reviewers. |
| **SQLite + EF Core** | Zero setup for anyone running it locally; EF Core lets the provider be swapped. | PostgreSQL / SQL Server: better for concurrency and production, but needs a server or Docker. MongoDB was also considered; claims, repairers, files and events are relational, and SQLite needs no hosted instance. |
| **Seed data in code, not a committed database** | Every clone and test run starts from the same, reviewable data. A binary database in git can't be reviewed or merged. | Committing `claims.db`: simpler, but it carries whatever test edits were made last. |
| **Angular + Angular Material** | Form-heavy, data-dense internal tool: typed reactive forms, built-in DI and HTTP, consistent accessible components. | React: more freedom, but more decisions (forms, state, data fetching) to make and justify for the same result. |
| **PATCH with an input DTO** (`ClaimsInput`) | Clients can't overwrite `ClaimNumber`, `AssignedAdjusterId`, `CreatedAt`. Null means "unchanged", so each card sends only its own fields. | PUT with the whole claim: simpler, but invites over-posting and accidental resets. |
| **Server-side filtering and paging** | A caseload grows; the database should filter, not the browser. Count + stable sort (`ThenBy(Id)`) keeps pages consistent. | Load everything and filter in the browser: fine for 10 claims, not for thousands. |
| **Infinite scroll** in the UI | Adjusters work down a list; scrolling suits that better than page numbers. The API stays paged. | Numbered pages: better for "jump to page 7", which adjusters rarely need. |
| **Per-card inline editing** | Adjusters usually change one thing at a time; editing in place keeps context and avoids a separate edit screen. | One big edit form: more clicks, and easy to change something by accident. |
| **Debounced autosave for notes** | Notes are written in bursts; one save per pause, latest text wins (`switchMap`). | A Save button: one more step for the most frequent edit. |
| **History in the same transaction as the change** | The history can never disagree with the claim: both commit or neither does. Description edits are left out, as they autosave while typing. | Writing events separately or asynchronously: simpler code, but a failure leaves changes with no record. |
| **File first, then database row, with clean-up** | If the row fails, the stored file is deleted, so there is never a file without a record or a record without a file. Generated names and a root-path guard prevent path tricks; SVG is refused because it can carry script. | Storing file bytes in the database: atomic, but bloats the database and every backup. |
| **Exposure per currency; Approved still counts** | Approval is not payment, so approved claims are still a liability. Rupees and pounds are never added together. | One grand total: misleading as soon as a second market is involved. |
| **`ClaimStore` per claim, signals, no store library** | State is per claim and small; one instance per workspace keeps the header and tabs in sync without global state. | NgRx: worth it with shared cross-page state, not here. |

---

## Guiding questions

**What does an adjuster need to see?** First, how much is open, how much it could cost and what is urgent: the summary tiles. Then the caseload sorted by recent activity. Inside a claim: its state at a glance (header badges), then evidence, the repairer conversation and the audit trail, one tab each.

**What is synchronous, and what could be asynchronous?** Everything the adjuster waits on is synchronous: reads, updates, uploads, saving a message. Delivering a message to the repairer is not built yet and should be asynchronous: see [Messaging: delivery design](#messaging-delivery-design).

**One service or more? Who defines the contract?** One service today (see the decisions above). The backend defines the contract through OpenAPI; the frontend follows it.

**Outstanding liability exposure?** The total estimated amount on every claim that is not revoked, per currency, with a count of open claims that have no estimate yet, because those understate the total.

**Partial writes?** Each change and its history entry are one transaction. Uploads write the file before the row and delete it if the row fails.

**Stale data?** Not handled yet: two adjusters saving the same claim means the last save wins. See known gaps.

**Slow responses?** Loading and saving states are shown; search and autosave are debounced; `switchMap` drops stale responses; every request passes a `CancellationToken` to the database. There are no timeouts or retries yet.

---

## Messaging: delivery design

Today a message is stored and shown in the thread; nothing delivers it to the repairer, so replies are logged by hand. The intended design:

```
POST /messages ──► one transaction: ClaimMessage (Pending) + Outbox row
                         │
                 delivery worker (BackgroundService) ──► email / SMS / repairer portal
                         │ retries, idempotent on message id
                 inbound: webhook or email parsing ──► reply saved as FromRepairer
                 message marked Delivered or Failed, shown in the thread
```

- **Why an outbox:** saving the message and the "deliver this" record in one transaction means a crash can't lose a message or send one that was never saved.
- **Where it runs:** start as a background worker inside the API. Split it into a messaging service behind a broker (for example Azure Service Bus) once there are several channels or per-market repairer integrations, because that's when it needs its own scaling and releases.

---

## Failure handling (current)

- **Validation:** bad input and broken business rules return `400` with a readable message, shown in the UI.
- **Not found:** `404`, shown as "Claim not found."
- **Partial writes:** claim changes and their history are one transaction; failed uploads remove their stored file.
- **Slow or repeated requests:** search and autosave are debounced; `switchMap` cancels stale requests so an old response never overwrites a newer one.
- **Cancellation:** every API call passes a `CancellationToken` through to the database.
- **Time zones:** stored timestamps are read back as UTC, so every client shows the same moment in its own local time.
- **Part of a page failing:** if the caseload summary fails, the list still works; a failed autosave shows an error and keeps the text for the next attempt.

---

## Known gaps

Prioritised; the first ones matter most.

1. **Concurrent edits:** last write wins. Next: send `UpdatedAt` with each PATCH and return `409 Conflict` if the claim changed since it was loaded.
2. **Message delivery:** messages are stored but not sent to repairers. Next: the outbox design above.
3. **Unexpected errors** return a raw `500`; a global ProblemDetails exception handler is missing.
4. **No frontend tests.** Backend rules are covered; next would be component tests for card editing and autosave, and one browser end-to-end test of the main adjuster flow.
5. **Auth:** the adjuster is hard-coded (`1750`) and recorded as the actor on every change; passwords are stored in plain text. Next: sign-in with a JWT, adjuster id taken from its claims, hashed passwords.
6. **Six markets:** sample data covers one market (`IN`/`INR`); the UI has no market filter yet, though the API and the exposure summary already handle several.
7. **Unassigning a repairer** isn't possible, because null in a PATCH means "unchanged".
8. **Schema changes** use `EnsureCreated`, which can't add tables to an existing database. Next: EF Core migrations.
9. **Files:** no delete, no virus scanning, and storage is local disk.

## What I would tackle next

1. Optimistic concurrency (`409`), since adjusters may share claims.
2. A global exception handler, so every error has the same shape.
3. Message delivery through an outbox and background worker.
4. Frontend tests for editing and autosave, and one browser end-to-end test.
5. EF Core migrations, then authentication.
