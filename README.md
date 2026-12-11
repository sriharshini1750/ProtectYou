# ProtectYou Claims Workbench

A workbench for claims adjusters at ProtectYou Insurance to manage their caseload, review claim details, update claim status and assign partner repairers, across motor and property claims.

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
| See their caseload | Claims assigned to them, newest activity first, loaded 10 at a time as they scroll |
| Find a claim quickly | Search by claim number or claimant name; filter by type, status, priority |
| Review a claim | Detail page grouped into cards: claimant, claim information, financials, assignment, dates, description |
| Update a claim | Each card has its own **Edit** button. Only that card's editable fields become inputs; the rest stay read-only. Saving sends only those fields. |
| Keep notes | Description saves on its own 800 ms after typing stops, or immediately on leaving the field |
| Assign a repairer | Dropdown of repairers who handle the claim's type (motor or property) |
| Move a claim through its lifecycle | Status changes are validated on the server; invalid moves show the reason |

---

## API contract

| Method | Route | Purpose |
|---|---|---|
| `GET` | `/api/claims/adjuster/{adjusterId}` | Caseload. Query: `search`, `status`, `priority`, `type`, `market`, `sortBy` (`UpdatedAt`, `CreatedAt`, `IncidentDate`, `ClaimNumber`, `Priority`), `descending`, `page`, `pageSize` (max 100). Returns `{ items, page, pageSize, totalCount, totalPages }`. |
| `GET` | `/api/claims/{claimId}` | One claim. `404` if missing. |
| `PATCH` | `/api/claims/{claimId}` | Partial update: only fields present in the body change. `400` with a ProblemDetails `detail` message when a business rule fails, `404` if missing. |
| `GET` | `/api/repairers?type=Motor` | Repairers, optionally filtered by claim type, sorted by name. |

Enums travel as strings (`"AssignedToRepairer"`, not `1`). Invalid query values (`page=0`, `status=Foo`) return `400` automatically.

Example requests are in `backend/ClaimsWorkbench.Api/ClaimsWorkbench.Api.http`.

---

## Architecture

```
Angular (claims-list, claim-detail)
   │  HTTP/JSON via /api proxy
   ▼
Controllers ──► Services (business rules) ──► Repositories (EF Core) ──► SQLite
```

- **Controllers** handle HTTP only: binding, status codes, mapping `ClaimValidationException` to `400`.
- **Services** (`ClaimService`, `RepairerService`) hold the rules: which fields an update may change, the status lifecycle, repairer/claim type matching, `UpdatedAt`.
- **Repositories** (`SqlClaimRepositoryService`, `SqlRepairerRepositoryService`) only query and save. Filtering, sorting and paging all run in SQLite.
- Every layer depends on an interface and is registered as **scoped**, matching the per-request `DbContext`.

### Domain model

| Entity | Key fields |
|---|---|
| `Claim` | claim number, type (Motor/Property), status, priority, market, currency, policy number, claimant name/email, incident date, description, estimated amount, assigned adjuster, repairer, created/updated |
| `Repairer` | name, type it handles, market, contact details |
| `User` (adjuster) | name, username, market |
| `ClaimFile` | document metadata per claim (table only; see gaps) |

### Claim status lifecycle

| From | Allowed to |
|---|---|
| New | AssignedToRepairer, Revoked |
| AssignedToRepairer | Approved, Revoked |
| Approved | Revoked |
| Revoked | — (final) |

Moving to `AssignedToRepairer` requires a repairer, and a repairer must handle the claim's type.

---

## Key design decisions

| Decision | Why | Alternatives considered |
|---|---|---|
| **One API service** (modular monolith) | One team, one data store, a small domain. Clear internal layers keep a later split possible. | Separate claims / documents / messaging services: more operational cost than value at this size. |
| **.NET Web API with controllers** | Familiar, strongly typed, built-in model validation and ProblemDetails. | Minimal APIs: less ceremony, but controllers keep the layering obvious for reviewers. |
| **SQLite + EF Core** | Zero setup for anyone running it locally; EF Core lets the provider be swapped. | PostgreSQL / SQL Server: better for concurrency and production, but needs a server or Docker. |
| **Angular + Angular Material** | Form-heavy, data-dense internal tool: typed reactive forms, built-in DI and HTTP, consistent accessible components. | React: more freedom, but more decisions (forms, state, data fetching) to make and justify for the same result. |
| **PATCH with an input DTO** (`ClaimsInput`) | Clients can't overwrite `ClaimNumber`, `AssignedAdjusterId`, `CreatedAt`. Null means "unchanged", so each card sends only its own fields. | PUT with the whole claim: simpler, but invites over-posting and accidental resets. |
| **Server-side filtering and paging** | A caseload grows; the database should filter, not the browser. Count + stable sort (`ThenBy(Id)`) keeps pages consistent. | Load everything and filter in the browser: fine for 10 claims, not for thousands. |
| **Infinite scroll** in the UI | Adjusters work down a list; scrolling suits that better than page numbers. The API stays paged. | Numbered pages: better for "jump to page 7", which adjusters rarely need. |
| **Per-card inline editing** | Adjusters usually change one thing at a time; editing in place keeps context and avoids a separate edit screen. | One big edit form: more clicks, and easy to change something by accident. |
| **Debounced autosave for notes** | Notes are written in bursts; one save per pause, latest text wins (`switchMap`). | A Save button: one more step for the most frequent edit. |
| **Signals + RxJS, no store library** | State is per page and small; signals hold UI state, RxJS handles request timing (debounce, cancel). | NgRx: worth it with shared cross-page state, not here. |

---

## Failure handling (current)

- **Validation:** bad input and broken business rules return `400` with a readable message, shown in the UI.
- **Not found:** `404`, shown as "Claim not found."
- **Slow or repeated requests:** search and autosave are debounced; `switchMap` cancels stale requests so an old response never overwrites a newer one.
- **Cancellation:** every API call passes a `CancellationToken` through to the database.

---

## Known gaps

Prioritised; the first ones matter most.

1. **No frontend tests.** Backend rules are covered; next would be component tests for card editing and autosave, and one browser end-to-end test of the main adjuster flow.
3. **Concurrent edits:** last write wins. Next: send `UpdatedAt` with each PATCH and return `409 Conflict` if the claim changed since it was loaded.
4. **Attach documents:** the `ClaimFile` table exists, but there are no upload/list/download endpoints or UI.
5. **Repairer communication:** repairers can be assigned, but there is no message thread.
6. **Outstanding liability exposure:** no summary of total estimated amount on open claims.
7. **Claim history:** status changes are not recorded as events, so there is no audit trail.
8. **Auth:** the adjuster is hard-coded (`1750`); passwords are stored in plain text. Next: sign-in with a JWT, adjuster id taken from its claims, hashed passwords.
9. **Unexpected errors** return a raw `500`; a global ProblemDetails exception handler is missing.
10. **Six markets:** sample data covers one market (`IN`/`INR`); the UI has no market filter yet, though the API supports one.
11. **Unassigning a repairer** isn't possible, because null in a PATCH means "unchanged".

## What I would tackle next

1. Frontend tests for editing and autosave, and one browser end-to-end test.
2. Optimistic concurrency (`409`), since adjusters may share claims.
3. Documents, then repairer messaging, the two named features still missing.
4. Exposure summary on the caseload, and claim history.
