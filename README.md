# Tasked

> ⚠️ This is a technical README.md which describes the architecture, design and start instructions. The presentation is in [PRESENTATION.txt](PRESENTATION.txt). You can see my prompt history in [PROMPTS.md](PROMPTS.md).

A personal task manager: register, sign in, and manage your own tasks with a status and a due date.

Built for the Ballast Lane .NET technical exercise with an ASP.NET Core Web API, PostgreSQL, Angular, Clean Architecture, and TDD, all orchestrated by .NET Aspire.

> **Design-first.** Everything here is specified before it is built. Start with [specs/](specs/README.md). The build plan is in [INSTRUCTIONS.md](INSTRUCTIONS.md).

---

## Features

- **Accounts:** register, sign in (OAuth 2.0 token endpoint issuing JWTs), and view your profile
- **Tasks:** create, list, filter, sort, page, edit, complete, and delete your own tasks
- **Privacy:** each user sees only their own tasks; other users' tasks behave as if they don't exist
- **Concurrency:** editing a task that changed elsewhere is detected (ETag / `If-Match`)
- **Responsive UI** from 360 px phones to desktop
- **Live API docs:** interactive Scalar UI rendered from the design-first OpenAPI contracts

## Tech stack

| Layer | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API (MVC controllers) |
| Data | PostgreSQL 18 through ADO.NET (`Npgsql`), with hand-written SQL and no ORM |
| Auth | JWT bearer tokens, OAuth 2.0-compatible token endpoint, PBKDF2 password hashing |
| Frontend | Angular (standalone, zoneless, signals) and Tailwind CSS v4 with our own design system |
| Orchestration | .NET Aspire: PostgreSQL in Docker, the API, and the Angular app, with OpenTelemetry |
| API style | [Azure REST API Guidelines](specs/rest-guidelines.md), with the deviations in [specs/api-conventions.md](specs/api-conventions.md) |
| Testing | xUnit, NSubstitute, Testcontainers, `WebApplicationFactory`, OpenAPI contract tests, Playwright |

## Architecture

```text
                   ┌──────────────────────┐
                   │ Tasked.Web (Angular) │
                   └───────────┬──────────┘
                               │ HTTPS + JWT
┌──────────────────────────────▼─────────────────────────────┐
│ Tasked.Api  controllers · auth · ProblemDetails · OpenAPI  │
└──────────┬─────────────────────────────────────┬───────────┘
           │                                     │
┌──────────▼────────────┐           ┌────────────▼───────────┐
│ Tasked.Application    │◄──────────│ Tasked.Infrastructure  │
│ use cases · ports     │ implements│ Npgsql · SQL · JWT ·   │
└──────────┬────────────┘   ports   │ hashing · migrations   │
           │                        └────────────┬───────────┘
┌──────────▼────────────┐                        │
│ Tasked.Domain         │               ┌────────▼────────┐
│ entities · rules      │               │ PostgreSQL 18   │
└───────────────────────┘               └─────────────────┘
```

- **Domain** has no dependencies. **Application** depends only on Domain and defines the interfaces (ports) it needs.
- **Infrastructure** implements those ports and is the only project that knows about PostgreSQL.
- **Api** is the composition root. Controllers stay thin and contain no business rules or SQL.
- There is no ORM and no mediator. Controllers call application services directly.

Full detail: [specs/technical-requirements.md](specs/technical-requirements.md).

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), running
- [Node.js LTS](https://nodejs.org/)

### Run

```powershell
git clone <repository-url>
cd ballastlane-application
dotnet run --project src/Tasked.AppHost
```

If you have the [Aspire CLI](https://learn.microsoft.com/dotnet/aspire/cli/overview), `aspire run` does the same.

The first run pulls the PostgreSQL image, installs the Angular app's npm packages (the `web-installer` resource), applies the database migrations, and seeds demo data. The console prints the **Aspire dashboard** URL. Open it to find:

| Resource | What it is |
|---|---|
| `web` | The Angular app: start here |
| `api` → **API docs** | Scalar UI at `/scalar` (the API's own URL redirects there), where you can try every endpoint live |
| `postgres` → pgAdmin | Browse the database |
| Traces, logs, metrics | OpenTelemetry for every request, from the browser through the API to SQL |

### Demo credentials

| User | Email | Password | Data |
|---|---|---|---|
| Demo User | `demo@tasked.local` | `Demo1234!` | 6 tasks in every status, one of them overdue |
| Alex | `alex@tasked.local` | `Alex1234!` | 2 tasks; sign in as Alex to see ownership isolation |

These credentials are for local demo only.

### Trying the API by hand

1. Open **API docs** from the dashboard and select **Identity API**.
2. Call `POST /auth/token` with `grant_type=password`, `username=demo@tasked.local`, `password=Demo1234!`.
3. Copy `access_token` into Scalar's **Authentication** box (Bearer).
4. Switch to **Tasks API**. Every call needs `api-version=2026-12-01`.

## Tests

| Suite | Command |
|---|---|
| Everything except E2E | `dotnet test --solution Tasked.slnx --filter-not-trait "Category=E2E"` |
| End-to-end (Playwright) | See below |
| Angular unit tests and lint | `cd src/Tasked.Web; npm test; npm run lint` |

The integration, API, and contract tests start PostgreSQL with Testcontainers, so Docker must be running.

**End-to-end tests** start the whole stack through the Aspire AppHost and drive Chromium with Playwright:

The browser install is needed once per machine:

```powershell
dotnet build tests/Tasked.E2E.Tests
pwsh tests/Tasked.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
dotnet test tests/Tasked.E2E.Tests
```

What each suite proves, and how the API contract tests keep the code and the OpenAPI files in sync: [specs/testing.md](specs/testing.md).

## Project structure

```text
specs/                         Design-first specifications (start here)
docs/                          GenAI log and write-up, presentation outline
src/
  Tasked.AppHost/              Aspire orchestration
  Tasked.ServiceDefaults/      OpenTelemetry, health checks, resilience
  Tasked.Domain/               Entities and business rules
  Tasked.Application/          Use cases and ports
  Tasked.Infrastructure/       PostgreSQL repositories, migrations, JWT, hashing
  Tasked.Api/                  Controllers, auth, errors, OpenAPI
  Tasked.Web/                  Angular + Tailwind SPA
tests/
  Tasked.Domain.Tests/
  Tasked.Application.Tests/
  Tasked.Infrastructure.Tests/
  Tasked.Architecture.Tests/   Dependency rules and forbidden libraries
  Tasked.Api.Tests/            API, contract, and coverage tests
  Tasked.E2E.Tests/            Playwright end-to-end tests
```

## Specifications

| Document | Contents |
|---|---|
| [User story](specs/user-story.md) | Story, persona, and acceptance criteria |
| [Business rules](specs/business-rules.md) | Validation rules and the error code catalogue |
| [Tasks API](specs/api/tasks-api.openapi.yaml) · [Identity API](specs/api/identity-api.openapi.yaml) | OpenAPI 3.1 contracts |
| [API conventions](specs/api-conventions.md) | Deviations from the Azure guidelines, error format, filtering, and headers |
| [Technical requirements](specs/technical-requirements.md) | Stack, constraints, architecture, and security |
| [Design system](specs/design.md) | Tokens, primitives, components, and screens (minimalist, blue accent) |
| [Testing](specs/testing.md) | Contract tests and Playwright E2E |

## Design notes and trade-offs

- **No ORM:** data access is plain parameterised SQL through `Npgsql`, as the exercise requires. Migrations are versioned `.sql` files applied at startup.
- **"ASP.NET MVC":** the API uses MVC controllers. Razor Views are replaced by the Angular SPA.
- **Authentication:** the API issues its own JWTs through an OAuth 2.0-shaped token endpoint, because the exercise requires user creation and login in our own database. In production this would be delegated to an OIDC provider (Entra ID, Keycloak) with Authorization Code + PKCE. The password grant is deprecated in OAuth 2.1.
- **Token storage:** the SPA keeps the access token in memory and in `sessionStorage`, never in `localStorage`. Any token readable by JavaScript is exposed if an XSS bug exists. The mitigations here are a short token lifetime (60 minutes), Angular's built-in output escaping, and no third-party scripts. A production setup would use a backend-for-frontend with HTTP-only cookies.
- **Out of scope:** refresh tokens, password reset, email verification, sharing tasks, and roles.

Known issues, accepted trade-offs, and what's out of scope are tracked in [LIMITATIONS.md](LIMITATIONS.md).
