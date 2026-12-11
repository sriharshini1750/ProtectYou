# AI Working Journal

**Tools used:** Claude Code (Claude Opus) in the Claude desktop app.
---

## Entries

### 1. Setting up the service layer — 2026-12-09

- **What happened:** I asked the AI to guide me, not build it. It looked at the `IServices`, `Services`, `IRepositoryService` and `SqlRepository` folders. I suggested the layering myself: controller → `IClaimService` → `IClaimRepository` → SQL implementation, registered as scoped. I told it to proceed.
- **Accepted / changed / rejected:** The layering was my own suggestion, so there was nothing to accept or reject.
- **My reasoning:** I proposed the layering and proceeded further.

### 2. Reviewing my interfaces — 2026-12-09

- **What happened:** The AI reviewed my `IClaimRepositoryService` and `IClaimService`. The point it raised was a missing `CancellationToken`.
- **Accepted / changed / rejected:** I applied only the missing `CancellationToken`, as the AI suggested.
- **My reasoning:** ✍️

### 3. Over-posting and the update input — 2026-12-09

- **What happened:** The AI pointed out that taking a whole `Claim` in the update would let a client overwrite `ClaimNumber`, `AssignedAdjusterId` and `CreatedAt`. My first `ClaimsInput` still copied almost every field. After the next review, its non-nullable enums would have silently reset `Status` to `New` when omitted. I then made every field nullable (PATCH semantics) and removed `Currency`.
- **Accepted / changed / rejected:** Accepted. I separated the input data (`ClaimsInput`) from the data layer, so the controller only accepts the fields that can be updated and not everything.
- **My reasoning:** The AI advised me not to over-fetch or give the controller too much write access, so the update only takes the data it is allowed to change.

### 4. Choosing SQLite and EF Core — 2026-12-10

- **What happened:** I was torn between SQL and MongoDB. I tried to establish a connection to MongoDB, but it failed.
- **My reasoning:** MongoDB also had limited space, which is why I went with SQL (SQLite) over the other databases.

### 5. Building the Angular frontend — 2026-12-10

- **What happened:** ✍️ _How the claims list and detail pages were first created, and how much was AI-generated._
- **What I reviewed or changed:** ✍️

### 6. Filtering, sorting and pagination — 2026-12-10 / 11

- **What happened:** I wrote the first filter version. The AI flagged a dropped `CancellationToken` in `ToListAsync()`, filtering on the internal `Id` instead of `ClaimNumber`, case-sensitive search in SQLite, too many parameters across three layers, and paging without a stable sort. Pagination was my idea. The AI's first version fetched all the data at once, and it added `ClaimQuery`, `PagedResult<T>`, a priority-ranked sort and a tie-breaker on `Id`.
- **Where the AI went wrong:** I was editing `SqlClaimRepositoryService.cs` at the same time, so its replacement didn't apply cleanly and the build broke. It had to re-read my version and merge into it. It also fetched all the data at once instead of paging in the query.
- **Accepted / changed / rejected:** Changed. I updated the query with pagination and the filters, stacking them on the query and converting to a list only at the end.
- **My reasoning:** The AI's version fetched everything first, so I built the query up in steps and called `ToList` last.

### 7. Status rules and validation — 2026-12-11

- **What happened:** I suggested the AI implement validations wherever necessary, such as the status, so a claim can't change from Revoked back to New. The AI implemented the status lifecycle (New → AssignedToRepairer → Approved, Revoked as final), empty-name and negative-amount checks, and a repairer-exists check, mapped to `400` with a message.
- **Where the AI went wrong:** In the frontend paging change it put a constant between `@Component` and the class, which broke the TypeScript build until it moved it.
- **Accepted / changed / rejected:** The validation rules were my suggestion, and the AI implemented them.
- **My reasoning:** I wanted validation wherever it was necessary, for example so a Revoked claim can't go back to New.

### 8. Pages → infinite scroll — 2026-12-11

- **What happened:** I rejected numbered pages and asked for scrolling. The AI kept the API paged and changed only the UI to load the next 10 when the bottom comes near. It also handled the case where one page doesn't fill the screen.
- **My reasoning:** An adjuster works through a long caseload, and clicking through numbered pages interrupts that. Scrolling lets them keep going, and because the API stays paged, only the next 10 claims are loaded when needed instead of the whole caseload.

### 9. Inline editing per card — 2026-12-11

- **What happened:** I replaced the separate Details/Edit tabs with an Edit button on each card. Only that card's editable fields become inputs, and Save sends only those fields.
- **My reasoning:** With separate Details and Edit tabs, an adjuster has to switch tabs, find the field again and switch back to check the result. An Edit button on each card lets them change a value in place, next to the information they are reading. Only that card's fields open for editing and Save sends only those fields, so a quick change to status or priority can't overwrite anything else, which fits the PATCH approach from entry 3.

### 10. Autosave for the description — 2026-12-11

- **What happened:** I asked for the description to save after a debounce. The AI used an 800 ms debounce plus an immediate save on leaving the field, and `switchMap` so the latest text wins.
- **Accepted / changed / rejected:** Accepted the 800 ms debounce. If a save fails, the field shows an error state and keeps the typed text, and the next edit or leaving the field tries again.
- **My reasoning:** The description is long free text, so saving on every keystroke would send a request per letter. Waiting 800 ms after typing stops saves the text once the adjuster pauses, and saving on leaving the field means nothing is lost if they click away quickly. The latest text always wins, so an older slow save can't overwrite a newer one.

---

## Reflection

- **Where was the AI wrong, and how did I catch it?**
  Its first pagination fetched all the data at once and paged afterwards, which doesn't scale. I changed the query so the filters and paging are stacked on it and converted to a list only at the end. It also broke the build twice: its edit to `SqlClaimRepositoryService.cs` clashed with my own edits to the same file, so it had to re-read my version and merge into it, and in the frontend it put a constant between `@Component` and the class, so the TypeScript build failed until it moved it. In both cases the failing build showed the problem.
- **Where did I override it, and why?**
  Pagination, and the order of the query. The AI fetched all the data first, so I stacked the filters on the query and called `ToList` at the end rather than at the beginning, so only the requested page is read from the database. I also kept the interface structure and provided the implementations through the DI container, rather than injecting the concrete services directly, so the layers are not tightly coupled.
- **What did I deliberately not delegate?**
  The design decisions: the service and repository layering with interfaces and DI, the choice of SQLite over MongoDB, pagination and how the query is built, which validation rules to apply, and the UI choices of infinite scroll and per-card editing. I let the AI implement within those decisions and review my code, but I decided the direction.
- **How did AI change my pace?**
  It was faster for the pieces I had already decided on: the Angular pages, filters, validation rules and infinite scroll came together quickly once I described what I wanted. It slowed me down when things went out of sync. A build broke when the AI and I edited the same file, and when I changed the API the running backend was still the old build, so the app failed in ways that looked like code bugs until I restarted it.
- **How did it affect quality?**
  It helped most as a reviewer, pointing out the missing `CancellationToken` and the over-posting risk, but its own code needed checking, as the pagination that fetched everything first showed. Next time I would read generated queries for where data is loaded, check that what the frontend sends is valid for the database (an empty repairer id broke a foreign key), and rebuild and restart both sides after every change before trusting what I see.
