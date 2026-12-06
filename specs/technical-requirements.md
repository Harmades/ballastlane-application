# Technical Requirements

How the system must be built. Each requirement has an ID so code, tests, and reviews can reference it.

Keywords follow [RFC 2119](https://datatracker.ietf.org/doc/html/rfc2119): **MUST** / **MUST NOT** are mandatory, **SHOULD** is strongly recommended, **MAY** is optional.

Related specs: [user-story.md](user-story.md) · [business-rules.md](business-rules.md) · [api-conventions.md](api-conventions.md) · [api/](api/)

---

## 1. Technology stack

| ID | Requirement |
|---|---|
| TR-01 | The backend **MUST** be written in C# on **.NET 10 (LTS)**. |
| TR-02 | The HTTP API **MUST** use **ASP.NET Core Web API with MVC controllers** (`AddControllers()`, `[ApiController]`). Server-rendered MVC Views are not used: the Angular SPA replaces them. See [§ 9](#9-why-controllers-satisfy-the-aspnet-mvc-requirement). |
| TR-03 | The data store **MUST** be **PostgreSQL 18**, running as a Docker container managed by Aspire (image tag pinned to `18` in the AppHost; Testcontainers uses `postgres:18-alpine`). |
| TR-04 | Local orchestration **MUST** use **.NET Aspire** (AppHost and ServiceDefaults). |
| TR-05 | The frontend **MUST** be **Angular** (latest stable, v21 or later), styled with **Tailwind CSS v4**, following [design.md](design.md). |
| TR-06 | The API **MUST** follow the [Azure REST API Guidelines](rest-guidelines.md), with the deviations listed in [api-conventions.md](api-conventions.md). |

## 2. Forbidden libraries

| ID | Requirement |
|---|---|
| TR-10 | The solution **MUST NOT** use an ORM or micro-ORM: no Entity Framework (Core), Dapper, NHibernate, linq2db, RepoDb, or similar. |
| TR-11 | Data access **MUST** use **ADO.NET through `Npgsql`** directly: `NpgsqlDataSource`, `NpgsqlCommand`, parameterised SQL, and hand-written row mapping. |
| TR-12 | The solution **MUST NOT** use a mediator or in-process messaging library (MediatR, Mediator, Wolverine, Brighter, or similar), and **MUST NOT** hand-roll the mediator pattern. Controllers call application services directly through interfaces. |
| TR-13 | Database migrations **MUST** be plain versioned `.sql` files, applied at startup by a small runner in Infrastructure that records applied scripts in a `schema_migrations` table. No migration framework is used (no DbUp, FluentMigrator, or EF migrations). |
| TR-14 | All SQL **MUST** be parameterised. String concatenation of user input into SQL is forbidden. Dynamic `ORDER BY` and `filter` columns **MUST** come from an allow-list. |

## 3. Clean Architecture

### 3.1 Solution layout

```text
src/
  Tasked.AppHost/               Aspire orchestration (Postgres, API, Angular)
  Tasked.ServiceDefaults/       Aspire defaults: OpenTelemetry, health checks, resilience
  Tasked.Domain/                Entities, value objects, domain rules. No dependencies.
  Tasked.Application/           Use cases (services), ports (interfaces), Result/Error types
  Tasked.Infrastructure/        Npgsql repositories, migrations, password hashing, JWT issuing
  Tasked.Api/                   Controllers, request/response contracts, auth, ProblemDetails, OpenAPI
  Tasked.Web/                   Angular + Tailwind SPA
tests/
  Tasked.Domain.Tests/
  Tasked.Application.Tests/
  Tasked.Infrastructure.Tests/        (Testcontainers PostgreSQL)
  Tasked.Api.Tests/                   (WebApplicationFactory + Testcontainers)
```

### 3.2 Dependency rule

```text
Api ──► Application ──► Domain
 │            ▲
 └──► Infrastructure ──┘
```

| ID | Requirement |
|---|---|
| TR-20 | `Domain` **MUST NOT** reference any other project or any third-party package. |
| TR-21 | `Application` **MUST** reference only `Domain`. It defines the ports it needs (`ITaskRepository`, `IUserRepository`, `IPasswordHasher`, `ITokenIssuer`) and uses the BCL `TimeProvider` for time. |
| TR-22 | `Infrastructure` implements the Application ports. It is the **only** project that references `Npgsql`. |
| TR-23 | `Api` is the composition root: it wires up dependency injection and references Application and Infrastructure. Controllers **MUST NOT** contain business rules or SQL. |
| TR-24 | Business rules and validation ([business-rules.md](business-rules.md)) **MUST** live in `Domain` and `Application`, so they can be tested without a database or HTTP. |
| TR-25 | Expected failures (validation failures, not found, conflicts) **MUST** be returned as a `Result<T>` carrying a typed `Error` with a stable code. Exceptions are reserved for unexpected failures. The Api layer maps `Error` → HTTP status and ProblemDetails in one place. |
| TR-26 | The domain entity for a task **MUST** be named `TaskItem`, to avoid clashing with `System.Threading.Tasks.Task`. |
| TR-27 | An architecture test (for example with NetArchTest) **SHOULD** enforce TR-20 to TR-22. |

## 4. Data storage

### 4.1 Schema (initial migration `0001_initial.sql`)

```sql
CREATE TABLE users (
    id               uuid         PRIMARY KEY,
    email            varchar(254) NOT NULL,
    normalized_email varchar(254) NOT NULL UNIQUE,   -- lower-cased, used for lookup
    display_name     varchar(100) NOT NULL,
    password_hash    text         NOT NULL,
    created_at       timestamptz  NOT NULL
);

CREATE TABLE tasks (
    id           uuid          PRIMARY KEY,
    owner_id     uuid          NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    title        varchar(200)  NOT NULL,
    description  varchar(2000) NULL,
    status       varchar(20)   NOT NULL CHECK (status IN ('notStarted','inProgress','completed')),
    due_date     date          NOT NULL,
    created_at   timestamptz   NOT NULL,
    updated_at   timestamptz   NOT NULL,
    version      integer       NOT NULL DEFAULT 1    -- optimistic concurrency / ETag
);

CREATE INDEX ix_tasks_owner_due ON tasks (owner_id, due_date);
```

| ID | Requirement |
|---|---|
| TR-30 | Identifiers **MUST** be UUIDs generated by the application with `Guid.CreateVersion7()`, which is time-ordered and index-friendly. |
| TR-31 | All timestamps **MUST** be stored as `timestamptz` in UTC. `due_date` is a calendar date (`DateOnly` in C#). |
| TR-32 | Updates **MUST** use optimistic concurrency: `UPDATE ... WHERE id = @id AND owner_id = @owner AND version = @expected`, then `version = version + 1`. Zero affected rows means not found or a precondition failure. |
| TR-33 | Every repository query on `tasks` **MUST** filter by `owner_id`. Ownership is enforced in SQL, not only in memory. |
| TR-34 | The connection string **MUST** come from Aspire (`builder.AddNpgsqlDataSource("taskdb")`) and is never hard-coded. |

## 5. Authentication and security

The approach is **JWT bearer authentication with an OAuth 2.0-compatible token endpoint**. The API issues its own tokens because the exercise requires user creation, login, and user storage in our own database.

| ID | Requirement |
|---|---|
| TR-40 | `POST /auth/token` **MUST** follow the OAuth 2.0 token endpoint shape ([RFC 6749 §4.3](https://datatracker.ietf.org/doc/html/rfc6749#section-4.3) and [§5](https://datatracker.ietf.org/doc/html/rfc6749#section-5)): a form-encoded request with `grant_type=password`, and a JSON response with `access_token`, `token_type`, and `expires_in`. |
| TR-41 | Access tokens **MUST** be JWTs signed with **HS256**. They carry `sub` (user id), `email`, `name`, `iss`, `aud`, `iat`, `exp`, and `jti`, and have a lifetime of **60 minutes**. |
| TR-42 | The API **MUST** validate tokens with `AddAuthentication().AddJwtBearer(...)`, checking issuer, audience, lifetime, and signing key with a clock skew of at most 30 seconds. A missing, invalid or expired token **MUST** produce a ProblemDetails `401` with `code: Unauthenticated`, `x-error-code` and `WWW-Authenticate: Bearer`, written in `JwtBearerEvents.OnChallenge` (L-03). |
| TR-43 | The signing key **MUST** be at least 32 characters (256 bits). Aspire generates it once as a persistent secret parameter (`jwt-signing-key`, stored in the AppHost's user-secrets), so it is never committed to source control. |
| TR-44 | Passwords **MUST** be hashed with ASP.NET Core Identity's `PasswordHasher<T>` (PBKDF2), used standalone without Identity's EF stores. Plain-text passwords are never stored or logged. |
| TR-45 | Every Task API endpoint **MUST** require authentication through a fallback authorization policy. Anonymous endpoints opt out explicitly with `[AllowAnonymous]`: `POST /users`, `POST /auth/token`, and the health endpoints. |
| TR-46 | CORS **MUST** allow only the Angular app's origin, which Aspire provides (the SPA calls the API cross-origin; see TR-F08). |
| TR-47 | Login failures **MUST NOT** reveal whether the email exists (see BR-U-07). |
| TR-49 | `POST /auth/token` **MUST** be rate-limited with ASP.NET Core's rate limiter: a fixed window of 5 attempts per minute per client IP and username (configurable through `RateLimiting:TokenPermitLimit`). Excess attempts get a ProblemDetails `429` with `code: TooManyRequests` and `Retry-After` (L-04). |
| TR-48 | Refresh tokens, logout and token revocation, external identity providers, and roles are **out of scope**. Production would delegate to an OIDC provider such as Entra ID or Keycloak with Authorization Code + PKCE. The OAuth password grant is deprecated in OAuth 2.1 and is acceptable here only because the API and the client are first-party. |

## 6. API implementation

| ID | Requirement |
|---|---|
| TR-50 | The contracts in [api/tasks-api.openapi.yaml](api/tasks-api.openapi.yaml) and [api/identity-api.openapi.yaml](api/identity-api.openapi.yaml) are the **source of truth** (design-first). |
| TR-51 | The Api project **MUST** serve both design-first files **as written** (linked from `specs/api/`, not copied by hand, so there is one copy) at `/openapi/tasks.yaml` and `/openapi/identity.yaml`, and an interactive **Scalar** UI at `/scalar`. The API root `/` **MUST** redirect to `/scalar`, so the API's own URL opens the docs. In Scalar both documents can be selected, and requests can be sent live with a bearer token. The docs are served whenever the app runs in Development, so they start with the app. |
| TR-52 | One ASP.NET host serves both APIs as two OpenAPI document groups: `tasks` and `identity`. |
| TR-53 | API versioning **MUST** use `Asp.Versioning.Mvc` with a required `api-version` query parameter. The initial version is `2026-12-01`. |
| TR-54 | JSON **MUST** use `System.Text.Json` with camelCase names, string enums, and `UnmappedMemberHandling.Disallow`, so unknown fields are rejected with 400. |
| TR-55 | Errors **MUST** be RFC 9457 ProblemDetails produced by a single `IExceptionHandler` plus a `Result` → `IActionResult` mapper (see [api-conventions.md § Errors](api-conventions.md#errors)). |
| TR-56 | `PATCH` **MUST** accept `application/merge-patch+json` ([RFC 7396](https://datatracker.ietf.org/doc/html/rfc7396)). A `null` value clears an optional field, and an absent field leaves it unchanged. |
| TR-57 | All I/O **MUST** be asynchronous and pass a `CancellationToken` through from the controller to Npgsql. |
| TR-58 | The `filter` query parameter **MUST** implement the OData subset in [api-conventions.md § Filtering](api-conventions.md#filtering-filter). It uses a small hand-written tokenizer and recursive-descent parser that produce a syntax tree, which Infrastructure translates into a parameterised SQL `WHERE` clause. The parser lives in Application, so it can be unit-tested without a database. |
| TR-59 | Error responses **MUST** set `traceId` to `Activity.Current.TraceId` (32 hex characters), overriding ASP.NET's default, which uses the full `Activity.Id`. Incoming `traceparent` and `tracestate` headers are honoured through OpenTelemetry propagation. |

## 7. Frontend (Angular)

The visual language (tokens, primitives, components, screens) is specified in [design.md](design.md). This section covers how the app is **built**.

### 7.1 Architecture

The SPA mirrors the backend's layering: **UI → state → data access → HTTP**. Dependencies point inwards only.

```text
src/Tasked.Web/src/
  app/
    app.config.ts             providers: router, HttpClient + interceptors, zoneless, app initializer
    app.routes.ts             top-level routes, all lazy-loaded
    core/                     singletons, loaded once, never imported by shared/
      api/
        tasks.schema.d.ts     generated from specs/api/tasks-api.openapi.yaml (openapi-typescript), never edited
        identity.schema.d.ts  generated from specs/api/identity-api.openapi.yaml, never edited
        api-types.ts          named aliases over the generated schemas (Pick/Omit for request shapes, L-09)
        api-config.ts         API base URL (from runtime config) + api-version constant
        api-error.ts          ProblemDetails → ApiError (code, status, field errors, traceId)
      auth/
        auth.store.ts         token + current user as signals; signIn(), signOut(), isAuthenticated
        auth.api.ts           POST /users, POST /auth/token, GET /users/me
        auth.guard.ts         authGuard (tasks) · guestGuard (login/register)
      http/
        auth.interceptor.ts       adds Authorization: Bearer
        api-version.interceptor.ts adds api-version
        time-zone.interceptor.ts   adds x-timezone on POST and PATCH (TR-F10, BR-T-07)
        error.interceptor.ts      401 → signOut + redirect; maps errors to ApiError
      layout/
        app-shell.component.ts    skip link, header, user menu, <router-outlet>, toast host
        not-found.page.ts         the `**` route
      notifications/
        toast.service.ts
    features/
      auth/
        pages/                login.page.ts, register.page.ts, auth-layout.component.ts
        auth.routes.ts
      tasks/
        data-access/
          tasks.api.ts        typed calls for the Tasks API (list, get, create, patch, delete)
          task-filter.ts      builds OData `filter` strings from UI filter state (pure, unit-tested)
          tasks.store.ts      list state as signals: items, filter, sort, nextLink, loading, error
        pages/                task-list.page.ts, task-new.page.ts, task-edit.page.ts
        components/           task-row, task-card, task-filters, task-form, status-badge, due-date
        tasks.routes.ts
    shared/
      ui/                     design-system primitives (button, input, field, dialog, badge, ...)
      utils/                  dates.ts (user-local "today"), forms.ts (apply server errors, first error message)
  styles/
    tokens.css                design tokens in a Tailwind v4 @theme block (see design.md)
    styles.css                @import "tailwindcss"; tokens; base layer
  public/
    config.json               runtime config, generated at startup, git-ignored
```

| ID | Requirement |
|---|---|
| TR-F01 | **Layers.** `pages/` are route-level containers: they inject stores, read signals, and pass data down. `components/` and `shared/ui/` are **presentational**: inputs and outputs only, with no injected services and no HTTP. `data-access/` is the only place that calls `HttpClient`. |
| TR-F02 | **Dependency rule.** `shared/` imports nothing from `core/` or `features/`. A feature never imports another feature. `core/` never imports `features/`. This is enforced by ESLint (`eslint-plugin-boundaries`). |
| TR-F03 | **Standalone and modern APIs only.** Standalone components, `inject()` instead of constructor injection, `input()` / `output()` / `model()` signal APIs, and built-in control flow (`@if`, `@for` with `track`, `@defer` where useful). No NgModules. |
| TR-F04 | **Zoneless + OnPush.** The app uses `provideZonelessChangeDetection()`, and every component sets `ChangeDetectionStrategy.OnPush`. `zone.js` is not installed. |
| TR-F05 | **State with signals, no store library.** Each store is an `@Injectable` service with private writable signals, public read-only signals and `computed()` values, and methods that perform actions. No NgRx, Akita, or similar. RxJS is used only at the HTTP edge; results become signals in the store. |
| TR-F06 | **Store scope.** `AuthStore` is provided in root. `TasksStore` is provided on the tasks route (`providers` in `tasks.routes.ts`), so its state is created on entry and destroyed on leave. |
| TR-F07 | **Typed API layer.** All request and response types come from the generated `tasks.schema.d.ts` and `identity.schema.d.ts`. There are no hand-written DTO interfaces. Regenerating is an npm script (`npm run api:types`) that runs before `build` and `test`. |
| TR-F08 | **Runtime configuration.** The API base URL isn't compiled in. Aspire passes the API endpoint to the Angular process as an environment variable, and a `prestart` script writes it to `public/config.json`. An app initializer (`provideAppInitializer`) loads the file before the first route. The API is called cross-origin, with CORS (TR-46). |
| TR-F09 | **Routing.** Every feature is lazy-loaded (`loadChildren` / `loadComponent`). Routes: `/login` and `/register` (guest only), `/tasks`, `/tasks/new`, `/tasks/:taskId/edit` (signed in only), `''` → `/tasks`, and `**` → not found. Route parameters are bound to component inputs (`withComponentInputBinding()`). List filter, sort, and paging state is kept in the **URL query string**, so a reload or shared link restores the view. |
| TR-F10 | **HTTP interceptors** (functional, in this order): `api-version` → `time-zone` (adds `x-timezone` with the browser's `Intl.DateTimeFormat().resolvedOptions().timeZone`) → `auth` → `error`. The error interceptor turns every non-2xx response into an `ApiError`. On `401` (outside `/auth/token`) it signs out and redirects to `/login?returnUrl=…`. |
| TR-F11 | **Forms.** Typed Reactive Forms (`FormGroup<{…}>` with `nonNullable` controls). Client validators mirror [business-rules.md](business-rules.md) for instant feedback, but the server stays authoritative: `ApiError` field errors are applied to the matching controls (`setErrors({ server: message })`) and shown under the field. |
| TR-F12 | **Concurrency.** The edit page keeps the task's `etag` and sends it as `If-Match`. On `412` it shows the "modified elsewhere" banner with a **Reload** action, and the user's input is not silently discarded (AC-16). |
| TR-F13 | **Authentication storage.** The token lives in an `AuthStore` signal and is mirrored to `sessionStorage`, never `localStorage`. On start-up the store restores it and discards it if it has expired (it decodes `exp` without verifying the signature, which the API does). The XSS trade-off is documented in the README. |
| TR-F14 | **Dates.** `dueDate` is a calendar date. It is handled as a `YYYY-MM-DD` string and never converted to a `Date` in UTC, which would shift it by a day in some time zones. "Today" and "overdue" use the user's local date (BR-T-11). |
| TR-F15 | **Responsive and accessible.** Mobile-first from 360 px, WCAG 2.1 AA as detailed in [design.md § Accessibility](design.md#accessibility). |
| TR-F16 | **Scope.** The UI **MUST** implement the full CRUD flow: list with status and "overdue" filters (sent as `filter` expressions), sort, and "load more" paging through `nextLink`; create; edit; change status; and delete with confirmation. Overdue tasks are highlighted. |
| TR-F17 | **Clean console.** The browser console **MUST** show no errors or warnings during the demo flow. |
| TR-F18 | **Code quality.** TypeScript `strict`, Angular `strictTemplates`, ESLint (`angular-eslint`) and Prettier, with `npm run lint` failing on any warning. No `any` outside generated code. |
| TR-F19 | **Dependencies.** Runtime dependencies are limited to Angular (including `@angular/cdk` for the dialog, overlay, and a11y utilities), Tailwind CSS, `@fontsource-variable/inter`, and `@lucide/angular` icons (Lucide's official Angular package; the older `lucide-angular` stops at Angular 21). No UI component library (no Angular Material, PrimeNG, or similar): the primitives in `shared/ui/` are our own, as specified in [design.md](design.md). |

## 8. Testing (TDD)

| ID | Requirement |
|---|---|
| TR-70 | Development **MUST** follow TDD: a failing test first, then code, then refactor. Commit history **SHOULD** show test commits before or alongside implementation commits. |
| TR-71 | Backend tests use **xUnit**, **NSubstitute** for mocks, and **Shouldly** or **AwesomeAssertions** for assertions. |
| TR-72 | **Domain/Application tests:** every business rule in [business-rules.md](business-rules.md) has at least one test, named after the rule (for example `BR_T_03_Title_longer_than_200_is_rejected`). |
| TR-73 | **Infrastructure tests:** repositories run against a real PostgreSQL started by **Testcontainers**, including migrations, ownership filtering, and concurrency. |
| TR-74 | **API tests:** `WebApplicationFactory` covers every endpoint's status codes, headers (`Location`, `ETag`), auth (401 without a token, 404 for another user's task), and the ProblemDetails shape. |
| TR-75 | **Frontend tests:** Angular's default test runner for services, the interceptor, the guard, and the main components. |
| TR-76 | Backend line coverage **SHOULD** be at least 80% for Domain and Application (coverlet). |
| TR-77 | The build **MUST** treat warnings as errors (`<TreatWarningsAsErrors>`) and enable nullable reference types. |
| TR-78 | **Contract test:** the API also generates its documents from code at runtime with `Microsoft.AspNetCore.OpenApi`. An API test compares the generated documents with the design-first YAML (paths, operations, parameters, status codes, schemas), and any drift fails the build. This proves the code matches the contract served in TR-51. Responses in every API test are also validated against the YAML, and every documented status code must be exercised. Details: [testing.md § 1](testing.md#1-api-contract-tests). |
| TR-79 | **End-to-end tests:** Playwright for .NET runs the scenarios in [testing.md § 2](testing.md#2-end-to-end-tests-playwright) against the full stack, started with `Aspire.Hosting.Testing`. Every acceptance criterion in [user-story.md](user-story.md) is covered, and any browser console error or warning fails the test. |

## 9. Why controllers satisfy the "ASP.NET MVC" requirement

In ASP.NET Core, Web API controllers **are** the MVC framework (`Microsoft.AspNetCore.Mvc`): routing, model binding, filters, and `ControllerBase`. We use all of MVC except Razor Views, because presentation is delegated to the Angular SPA. This is a deliberate separation-of-concerns choice, not an omission.

## 10. Local setup and observability

| ID | Requirement |
|---|---|
| TR-80 | Prerequisites are only the **.NET 10 SDK**, **Docker Desktop**, and **Node.js LTS**. Playwright browsers are needed only to run the E2E tests. |
| TR-81 | A single command **MUST** start everything: `aspire run` (or `dotnet run --project src/Tasked.AppHost`). |
| TR-82 | The AppHost **MUST** declare: `AddPostgres("postgres").WithDataVolume().WithPgAdmin()` → `.AddDatabase("taskdb")`; the API with `.WithReference(db).WaitFor(db)`; and the Angular app through Aspire's JavaScript hosting integration, with `.WithReference(api)`. The API resource **MUST** show an "API docs" link to `/scalar` in the Aspire dashboard. |
| TR-83 | On startup the API applies migrations and then **seeds demo data** only if the `users` table is empty, so a restart never duplicates data. Seed due dates are **relative to the startup date** (UTC), so the demo never goes stale. The seeder writes through the repositories with `TaskItem.Rehydrate`, deliberately bypassing BR-T-07, because the demo needs an overdue task. Seeding can be turned off with `Seed:Enabled=false` (used by the API tests). |
| TR-85 | **Logging policy (L-06).** Passwords, tokens, `Authorization` headers and request bodies are never logged. Emails are masked (`m***@example.com`). Request logs are Information, handled failures (validation, 401, 404, 409, 412, 429) Warning, unhandled exceptions Error. Logging is structured (message templates) only. |
| TR-84 | ServiceDefaults **MUST** provide OpenTelemetry (traces, metrics, logs) visible in the Aspire dashboard, plus `/health` and `/alive` endpoints. |

### Seed data (demo)

| Item | Value |
|---|---|
| Demo user | `demo@tasked.local` / `Demo1234!` (display name "Demo User") |
| Sample tasks | 6 tasks for the demo user, covering all statuses: one overdue (today − 3 days, in progress), one completed in the past (today − 5 days), and four due today, today + 2, today + 7 and today + 14 |
| Second user | `alex@tasked.local` / `Alex1234!` with 2 tasks, used to demo ownership isolation |
