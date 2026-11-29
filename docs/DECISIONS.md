# Architecture & Design Decisions

Short records of the notable decisions in ClaimFlow. See `AI_WORKING_JOURNAL.md`
for the narrative of how they came about.

## ADR-1: Modular monolith, not microservices
One ASP.NET Core API with logically separated folders (Controllers, Models,
Services, Data, Middleware, Storage, Messaging). Simpler to run and reason about
for a time-boxed project; satisfies the brief's "do not create microservices".

## ADR-2: Status transitions centralised in code
`ClaimStatusRules` is the single source of truth for allowed transitions.
Services call it instead of scattering `if/else`. Invalid transitions surface as
`422 invalid_status_transition`.

```
Submitted → UnderReview → (AdditionalInformationRequired ⇄ UnderReview)
                       → Approved | Rejected
Approved → Settled
```

## ADR-3: Audit by id, not by navigation
`ClaimStatusHistory.ChangedById` / `ClaimAssignmentHistory.*Id` are plain string
ids with no navigation/FK. Audit rows are append-only facts; tying them to a
required `ApplicationUser` FK caused ordering problems (and is unnecessary).
`changedByName` in the API returns the id (known cosmetic gap).

## ADR-4: Domain exceptions → consistent HTTP errors
Services throw `AppException`; `ExceptionHandlingMiddleware` maps it to
`{ error, message, errors? }` with the right status code. Controllers stay thin.

## ADR-5: Kafka is optional and best-effort
`IEventPublisher` has a `NullEventPublisher` (logs) and a `KafkaEventPublisher`.
Publishing failures never fail a business operation. Enabled via `Kafka:Enabled`.

## ADR-6: Local file storage, validated
Files stored on disk under a configurable relative root (not machine-absolute).
Uploads validated by extension, size and **magic bytes**; metadata stored in DB.

## ADR-7: API docs via Scalar, JSON via Swashbuckle
Swashbuckle's bundled Swagger UI is version-inconsistent (v5 bundle + v4
renderer) and cannot render the document. We keep the OpenAPI JSON
(`/swagger/v1/swagger.json`) and render it with **Scalar** (`/swagger`).
The document's `servers[0].url` is derived from the incoming request
(`RequestServerDocumentFilter`) so "Try it out" targets the correct host/port.

## ADR-8: JWT key resolved from options for both signing and validation
Token creation and validation both resolve `JwtOptions.Key`, so configuration
overrides (e.g. tests via `WebApplicationFactory`) stay consistent. Outside
Development/Testing a key must be supplied or startup fails.

## ADR-9: Integration tests on SQLite, not Postgres
`WebApplicationFactory<Program>` + an isolated SQLite file per test class gives
fast, dependency-free HTTP-level tests. Known limit: SQLite can't translate
`SUM(decimal)`, so report-aggregate values aren't asserted there (authorization
and contract are). Test data avoids the service's reference range to prevent
`Claims.Reference` collisions.

## ADR-10: Money is MYR and display-only
All amounts are Malaysian Ringgit (MYR), formatted client-side by `MyrPipe`
(`en-MY`, `RM`). No FX conversion — the domain is single-currency.

## Known gaps (deliberate, MVP)
- Live PostgreSQL not exercised end-to-end during development.
- `changedByName` is an id, not a name.
- Report aggregates have no value-level test under SQLite.
