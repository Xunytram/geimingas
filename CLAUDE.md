# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

**Geimingas** is a game review site built for a university web services course ("saitynai"). It has three resources in a strict hierarchy: **Genre → Game → Review**. `README.md` is the graded documentation and is written in **Lithuanian**. It covers the problem, functional requirements, endpoint table, roles, tech stack and architecture diagram. All UI text is Lithuanian too. Code identifiers are English.

**Status:** done: scaffold, **auth** (`Features/Auth`) and all **15 resource endpoints** (`Features/Genres`, `Features/Games`, `Features/Reviews`; each folder has endpoints + validator, plus a matching test class). Also done: `GET /api/dashboard` (`Features/Dashboard`), demo seed data (`Data/Seed`), OpenAPI bearer scheme + examples (`Common/OpenApi`), and the Postman collection. **Labs 1 and 2 are complete.** Lab 3 UI is done (pages, dialogs, theme, wireframes in `docs/wireframes.drawio`). Deployed to Azure App Service via GitHub Actions (`.github/workflows/master_geimingas.yml`, builds, tests, deploys on push to master). The report is `README.md`. The API rules below are the agreed design.

Tests are written first (red → green). Each feature has an integration test class in `tests/Geimingas.Api.Tests/Features/`. Use `factory.CreateClientAsAsync(UserRole.X)` for an authenticated client and the `TestData` helpers for direct DB setup.

The course material lives in the repo root and is gitignored (local only, may be missing in a fresh clone): the assignment `.txt` files, **`Kriterijai.pdf`** (the grading rubric for Labs 1–3 and the report, which is the most detailed source), and `L0_Ataskaita_*.pdf` (an example report from another student, showing the expected report structure).

## Commands

```sh
docker compose up --build                 # full stack: app on http://localhost:5080 (GEIMINGAS_PORT overrides), Postgres on 5432
docker compose up -d db                   # only Postgres, for local development
dotnet run --project src/Geimingas.Api    # API + Blazor on http://localhost:5038 (needs the db container)
dotnet build
dotnet test                               # integration tests; Docker must be running (Testcontainers)
dotnet test --filter "FullyQualifiedName~SmokeTests.Health_endpoint_returns_200"   # single test

dotnet ef migrations add <Name> -p src/Geimingas.Api -o Data/Migrations   # dotnet-ef is a local tool (dotnet-tools.json)

npx newman run postman/Geimingas.postman_collection.json      # defense demo: all endpoints + error cases, ~5 s, against a running app
curl -s localhost:5080/openapi/v1.yaml -o docs/api-spec.yaml   # re-export the committed spec after API changes
```

- **OpenAPI:** each endpoint declares its error responses explicitly. `RequireLogin(policy)` adds 401, `WithValidation<T>()` adds 400 and 422, and 403/409 use `.ProducesProblem(...)`. The token requirement comes from a transformer in `Common/OpenApi/OpenApiConfiguration.cs`, and example values live in `OpenApiExamples.cs`. `OpenApiDocumentTests` guards all of this.
- **Postman:** the collection passes refresh cookies by hand in a `Cookie` header and sets `disableCookies` on every request. Otherwise Postman's cookie jar sends a different user's cookie and the run fails. The run is self-contained: it creates uniquely named data and deletes it at the end.

Migrations are applied automatically on app startup (`Program.cs`). There is no separate `database update` step. When `Seed:Enabled` is true (Development and docker-compose; tests force false), an **empty** DB is filled from `Data/Seed/SeedData.cs`. Demo accounts are `admin` plus members `tomas`, `egle`, `lukas`, `ieva` and `marius`, all with password `Seed:DemoPassword` (default `Geimingas123!`). To reseed Docker, run `docker compose down -v`. Tests that need exact totals call `factory.ResetDatabaseAsync()`.

When testing with curl from Git Bash on Windows, Lithuanian characters in `-d '...'` arrive in the wrong encoding, so the API answers 400. Send UTF-8 from a file with `--data-binary @file.json`. Port 8080 on this machine is taken by another project, which is why compose maps the app to 5080.

## Architecture

- **`src/Geimingas.Api`** – ASP.NET Core 10 Minimal API. It also serves the Blazor WASM app (it references `Geimingas.Client`; `MapStaticAssets()` + `MapFallbackToFile("index.html")`), so the API and UI share one origin and one deployment.
  - Feature folders: endpoints and FluentValidation validators go in `Features/{Genres,Games,Reviews,Auth}/`. Map them onto the `api` route group (`/api`) in `Program.cs`. Endpoints use `AppDbContext` directly, with no repository or service layers.
  - `Data/` – `AppDbContext` (all Fluent configuration in `OnModelCreating`), `Entities/`, `Migrations/`.
  - `Common/` – cross-cutting pieces (e.g. `JwtOptions`).
- **`src/Geimingas.Client`** – Blazor WebAssembly + MudBlazor. Its `HttpClient` points at the same origin.
- **`src/Geimingas.Contracts`** – request/response DTOs shared by Api and Client. Endpoints return these, never EF entities.
- **`tests/Geimingas.Api.Tests`** – xUnit v2 with `WebApplicationFactory<Program>` and a Postgres Testcontainer (`Infrastructure/ApiFactory.cs`, shared through `[Collection(nameof(ApiCollection))]`).

### API rules (graded at the defense)

- Exactly 15 resource endpoints (list/get/create/update/delete × 3), fully nested: `/api/genres/{genreId}/games/{gameId}/reviews/{reviewId}`. Every handler must check that the child belongs to the route's parent and return 404 if not.
- Status codes: 201 + `Location` on create, 204 on delete, 200 on get/update, **400** for malformed JSON (framework binding), **422** for FluentValidation failures, 401/403 for auth, 409 for a duplicate review (unique `GameId`+`AuthorId`) and for deleting a genre that still has games (FK `Restrict`). Deleting a game cascades to its reviews.
- All errors are ProblemDetails (`application/problem+json`). The Blazor `index.html` fallback in `Program.cs` skips `/api` paths, so routing answers those itself: unknown path 404, wrong method 405, non-JSON body 415 (`UseStatusCodePages` adds the problem body). `/api` paths must never fall through to `index.html`. Don't add a catch-all `api.MapFallback`, because it turns 405 and 415 into 404.
- **A 500 must never happen** (rubric). Map Postgres unique and FK violations to 409. Route params use `:int` constraints, so a non-numeric ID returns 404.
- List endpoints: pagination (`page`, `pageSize` default 10, max 50) returning an envelope `{ items, page, pageSize, totalCount, totalPages, links }`. Filters: genres `search`; games `search`, `developer`, `releasedFrom`, `releasedTo`, `minScore`; reviews `minScore`, `maxScore`.
- Hypermedia: every resource DTO has `links: [{ rel, href, method }]` (self, parent, children). `update`/`delete` links appear only if the current user may perform the action.
- `GET /api/dashboard` is the required "resource composed from 2+ entities" (top-rated games with genre, latest reviews with game and author, counts). It is extra, not one of the 15.
- Seed data: at least 5 meaningful rows in each of Genres, Games and Reviews (no lorem ipsum).
- OpenAPI document at `/openapi/v1.json`, Scalar UI at `/scalar`. Use `TypedResults` so response types show up in the spec. The report needs the spec to include request/response examples.
- At the defense the student must add a new entity with CRUD by hand, without an LLM. Keep each feature folder self-contained and follow the same pattern, so it can be copied.

### Auth

- Roles: Guest (unauthenticated), `Member`, `Admin` (`UserRole` enum, stored as a string). Admin passes every Member check. Members own the games and reviews they create (`Game.CreatedById`, `Review.AuthorId`). Only the owner or an Admin may edit or delete.
- JWT access token (15 min, claims `sub`/`name`/`role`, `MapInboundClaims = false`). The refresh token (7 days) goes in an `HttpOnly` `SameSite=Strict` cookie. Rotation: each refresh revokes the old token and issues a new one in the same `FamilyId`. Reusing a revoked token revokes the whole family. Only SHA-256 hashes are stored.
- The signing key comes from `Jwt:SigningKey` (at least 32 chars, validated on startup). The dev key is in `appsettings.Development.json`, Docker's is in `docker-compose.yml`, and Azure's goes in app settings.

## Gotchas

- Do not add `app.UseBlazorFrameworkFiles()`. It conflicts with `MapStaticAssets()` and causes 500s on `/_framework/*`.
- `index.html` references the plain `_framework/blazor.webassembly.js`. The `#[.{fingerprint}]` placeholder (`OverrideHtmlAssetPlaceholders`) is not filled in when the API hosts the WASM app.
- The connection strings include `GSS Encryption Mode=Disable`. Without it, Npgsql logs `libgssapi_krb5.so.2` errors in the slim Linux container.
- `Microsoft.EntityFrameworkCore.Relational` is referenced explicitly in the Api project so that every project resolves the same EF Core version (Npgsql alone pulls an older one).

## Frontend rubric (Lab 3)

CRUD for all 3 resources plus register/login/token refresh in the UI. At least 4 input kinds (text field, textarea, genre dropdown, release date picker, score rating/slider). Responsive game cover images. Icons in menu items. **Modal dialogs (`MudDialog`) for create/edit/delete.** Header and footer. CSS animations (hover and loading). A consistent palette (custom `MudTheme`). A **self-hosted non-standard font** (`@font-face` in `wwwroot/css/app.css`; it must support Lithuanian characters). At least one **hand-written CSS `@media` breakpoint** the student can change, a hamburger menu on mobile, and feedback through `ISnackbar` (never `alert`). The student must be able to point to where each of these lives in the code.

Where they live (all under `src/Geimingas.Client/`):

| Requirement | Location |
|---|---|
| Palette + fonts | `AppTheme.cs` (MudTheme), CSS variables at the top of `wwwroot/css/app.css` |
| Self-hosted font | `@font-face` in `wwwroot/css/app.css`, files in `wwwroot/fonts` (Exo 2, latin + latin-ext) |
| Breakpoint 768px + hamburger | `@media (max-width: 768px)` in `app.css` (`.desktop-only` / `.mobile-only`), drawer in `Layout/MainLayout.razor` |
| Header / footer | `Layout/MainLayout.razor`, styles in `app.css` sections 3 and 5 |
| Animations | `app.css` section 6 (`fade-up`, `shimmer`) + hover transitions on `.hover-card`, `.cover img` |
| Responsive images | `.cover img` in `app.css`, `Components/GameCard.razor` |
| Modals | `Dialogs/*Dialog.razor` (create/edit), `ShowMessageBoxAsync` (delete confirm) |
| Inputs | text, textarea, password, date picker, rating, slider, numeric spinner, select (page size) |
| Auth in the UI | `Services/AuthService.cs` (token in memory, single-flight refresh), `Services/AuthHeaderHandler.cs` (Bearer + refresh on 401) |
| Feedback | `ISnackbar` everywhere; 422 field errors shown under the fields via `ApiException.ErrorFor` |

MudBlazor is v9: `MudText` uses `HtmlTag` (not `Component`) and text fields use `Sizing="InputSizing.Auto"` (not `AutoGrow`).

## Remaining deliverables

Endpoints and auth (Labs 1–2), Blazor pages (Lab 3), Postman collection with tests covering every endpoint, seed data, and Azure deployment (App Service + Azure Database for PostgreSQL via GitHub Actions).

Report = **`README.md`** (graded separately, "no AI slop"; the student writes the prose; it lives in the Git repo per the assignment, `docs/ataskaita.docx` is an old local draft). Required structure: 1. Sprendžiamo uždavinio aprašymas (1.1 Sistemos paskirtis, 1.2 Funkciniai reikalavimai); 2. Sistemos architektūra (UML deployment diagram `docs/diegimo-diagrama.png`); 3. Naudotojo sąsajos projektas (each wireframe `docs/*.drawio.png` next to its screenshot `docs/ui/*`); 4. API specifikacija (separate `docs/api-spec.yaml`, plus response codes and a request/response example for **every** method in README 4.5); 5. Išvados (numbered). README 4.5 was generated from real calls against a seeded local app (scratchpad script, not committed); after API changes, update those examples by hand.
