# AI Working Journal — ClaimFlow

A running, deliberately unpolished log of how this project was built with an AI
assistant (Kilo Code). It records what was asked, what the AI proposed, what I
accepted, what I challenged, and what I overrode — with brief reasoning. It is
not cleaned up on purpose; it reflects the real back-and-forth.

Entries are roughly chronological.

---

## 0. Setup

- **Asked:** "init git and push to this repo [GitHub URL], then build ClaimFlow"
  with a full requirements spec (claims management, claimant/officer/manager
  roles, Kafka-optional, Postgres, Angular, modular monolith).
- **AI did:** initialised git, found the remote already had an `Initial commit`
  (README only), cloned/tracked `main`, then scaffolded `backend/` (ASP.NET Core
  8 API + xUnit) and `frontend/` (Angular 18 standalone).
- **Accepted:** the overall structure (modular monolith, single API project,
  logically separated folders) — it matches the brief.
- **Noticed:** no .NET SDK was installed, only the runtime. AI installed the
  .NET 8 SDK via winget. **Accepted** — needed to build anything.
- **Challenge (mine):** I was asked for the local Postgres password so the AI
  could verify migrations against a real DB. I chose **"Skip DB verification"**.
  - **Reasoning:** I didn't want to hand over local DB credentials, and I was
    fine accepting "migration generated + SQL script produced" as evidence.
  - **Consequence:** migrations were never exercised against live Postgres in
    this project. Called out as a caveat in the README and again later.

---

## 1. Backend foundation (Phase 1–4)

- **Asked:** follow the spec's development priorities (backend-first).
- **AI did:** entities (`Claim`, `ClaimStatusHistory`, `ClaimAssignmentHistory`,
  `AdditionalInformationRequest`, `ClaimDocument`), EF Core DbContext,
  Identity + JWT, services (claims/workflow/documents/reporting), controllers,
  exception middleware, local file storage with magic-byte validation,
  optional Kafka publisher (Null publisher when disabled), initial migration,
  and a seeder (roles + demo users + 4 sample claims).
- **Accepted:** almost all of it. Decisions I agreed with:
  - Status machine centralised in `ClaimStatusRules` (single source of truth).
  - Business logic in services, thin controllers (matches "keep logic out of
    controllers").
  - Kafka best-effort: never fail a business op if Kafka is down.
- **Challenged / corrected via tests:** the AI initially modelled
  `StatusHistory.ChangedBy` as a required relationship to `ApplicationUser`.
  Tests then failed because a claim's history references the claimant *before*
  the user row is materialised in the test DB. **AI changed** it to store
  `ChangedById` (string) without a navigation. I **accepted** the simplification
  — history is an audit record, it doesn't need a live FK to users.

- **AI's own catch:** while regenerating the migration after the entity change,
  it re-created `InitialCreate` cleanly and verified the SQL. **Accepted.**

---

## 2. Tests — the first "prove it works" pass

- **Known cosmetic gap logged:** `StatusHistory.changedByName` returns the user
  **id**, not a name, because there's no join at mapping time. I **accepted**
  leaving this as a known gap rather than adding a join cost — it's an MVP.

---

## 3. "Write me a test case / how to start"

- **Asked:** a test case and how to run it.
- **AI:** switched to plan mode and produced a test plan (manual E2E T1–T11 plus
  a recommendation to add HTTP integration tests). Noted blockers: DB role/db
  not created, Postgres password unknown to it.
- **Accepted:** the plan shape (manual + automated). I then said
  **"Implement the plan above"**, choosing the automated integration tests.

---

## 4. Integration tests — the long debugging stretch

This is where most of the friction was. Being honest about it.

- **AI added** `ApiFactory : WebApplicationFactory<Program>` with SQLite.
- **Problems encountered, in order:**
  1. `no such table: AspNetUsers` — the host's DbContext hit a different DB
     than the test's. The AI tried shared in-memory, then **file-backed SQLite**.
  2. **JWT `signature key was not found`** — tokens signed with the *test's*
     `Jwt:Key`, but validation read the *startup* config value. **AI fixed
     `Program.cs`** to resolve the validation key from `IOptions<JwtOptions>`.
     **Accepted** — this was a genuine production-robustness bug, not just a
     test hack.
  3. Schema creation flakiness with `EnsureCreated`.
  4. **A flaky `UNIQUE constraint failed: Claims.Reference`** (1 in 3 runs).
- **How #4 was finally fixed:** test-seeded claims used the same low reference
  band as service-generated ones (`CF-<year>-0000NN`). AI moved seeded test
  claims to a high band (`900_000+`). **Verified 5 consecutive green runs
  (62/62).** Accepted.
- **Honest note:** the AI went down several wrong paths here (a non-virtual
  `Dispose` override that silently didn't run; a stale-CDP debug detour). It
  corrected course each time. This was the most "human-buggy" part of the
  session.
- **SQLite limitation documented:** `SUM(decimal)` can't translate on SQLite, so
  report-aggregate endpoints can't be asserted on the SQLite test provider.
  Tests assert authorization/contract instead. **Accepted** with a comment in
  the tests and README rather than standing up Postgres for tests.

---

## 5. Swagger vs Scalar — the API docs saga

- **Asked (reported):** Swagger page shows *"does not specify a valid version
  field"* and `/swagger/v1/swagger.json` returns 404 in some cases.
- **AI investigation findings:**
  - The JSON was **valid** (`openapi: 3.0.4`, 22 paths, no BOM, served
    `application/json`). Confirmed by curl and by fetching inside the page.
  - 404 happened when the API ran **outside Development** (Swagger only mapped
    in Development / `Swagger:Enabled`).
  - The *render* error was deeper: the shipped Swashbuckle bundle is
    **internally inconsistent** — a Swagger UI **v5** `swagger-ui-bundle.js`
    paired with **v4** `VersionPragmaFilter` selectors (`isOAS3` was `noFn`),
    so the renderer saw no version. Verified via CDP: spec loaded
    (`loadingStatus: success`, `openapi: 3.0.4`) yet 0 operations rendered.
- **What I overrode:** I **pushed back** ("i already clear the cache man",
  "still same") when the AI kept suggesting cache. That was the right call — it
  forced the AI to prove it at the bundle level instead of blaming the browser.
- **Final decision:** **replace Swashbuckle's UI with Scalar** while keeping the
  JSON at `/swagger/v1/swagger.json`. **Accepted.** Scalar 2.6.0 is the last
  net8-compatible release.
- **Follow-up bug:** Scalar "Try it out" hit `http://localhost/api/auth/login`
  (port **80**) → `ERR_CONNECTION_REFUSED`. Cause: the OpenAPI doc had no
  `servers` entry. **AI added `RequestServerDocumentFilter`** to set
  `servers[0].url` from the incoming request (portable, not hardcoded).
  **Accepted and verified** (`servers: http://localhost:5278`, same-origin
  login 200).

---

## 6. Cleanup, currency, UI, final push

- **Asked:** optimise / remove redundancy, convert ZAR→MYR, improve UI slightly,
  make sure it all works, push to GitHub.
- **AI did:**
  - Removed the obsolete `/swagger` no-cache middleware (leftover from the old
    Swagger UI workaround). **Accepted** — dead code after moving to Scalar.
  - Replaced `ZarPipe` → `MyrPipe` (`MYR`, `en-MY`, `RM`), updated all usages
    and the spec; submit label "(MYR)"; seed locations → Malaysian cities;
    README notes amounts are MYR. **Accepted.**
  - UI polish: softer shadows, rounded cards/stats, accent stat tiles with
    hover lift, focus rings, sticky header, table hover, typography.
    **Accepted** — "slightly" was the instruction; kept it modest, no new deps.
  - Re-fixed the flaky reference test and **verified 62/62 across 5 runs** plus
    Angular 6/6. **Accepted.**
- **Pushed** the changes (`542ee70`, then `ef44f15` for the servers fix).

---

## Loose ends / honesty section

- **Live Postgres was never verified end-to-end** (see §0). Migrations are
  generated and an idempotent SQL script was produced, but "runs on a real
  Postgres" is asserted from code review + SQL generation, not a live run.
- **`changedByName` returns an id**, not a display name (cosmetic).
- The integration-test debugging (§4) cost real time and the AI made a few
  wrong turns; the result is solid but it wasn't a clean first pass.
- Report aggregates are only covered by authorization/contract tests under the
  SQLite provider, not by value assertions.
