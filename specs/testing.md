# Testing

How Tasked is tested, beyond the unit and integration requirements in [technical-requirements.md § 8](technical-requirements.md#8-testing-tdd).
This document details the two suites that check the system **from the outside**: the **API contract tests** and the **Playwright end-to-end tests**.

| Suite | Project | Proves | Runs against |
|---|---|---|---|
| Domain / Application unit tests | `Tasked.Domain.Tests`, `Tasked.Application.Tests` | Business rules (BR-x-xx) | In memory |
| Infrastructure integration tests | `Tasked.Infrastructure.Tests` | SQL, migrations, ownership, concurrency | PostgreSQL (Testcontainers) |
| API tests + **contract tests** | `Tasked.Api.Tests` | The HTTP behaviour matches the OpenAPI contract | `WebApplicationFactory` + PostgreSQL (Testcontainers) |
| **End-to-end tests** | `Tasked.E2E.Tests` | The user story works in a real browser | The full stack, started from the Aspire AppHost |
| Angular unit tests | `Tasked.Web` | Services, interceptor, guard, components | Angular's default test runner |

---

## 1. API contract tests

The OpenAPI files in [api/](api/) are the source of truth (TR-50). Contract tests make sure the running API can't drift from them without the build failing.

They live in `Tasked.Api.Tests/Contract/` and use:
- `Microsoft.OpenApi` (with its YAML reader) to load the design-first files
- a small in-house validator (`OpenApiSchemaValidator`) for the JSON Schema subset the contracts use (types, formats, `required`, `enum`, `const`, lengths, `items`, `additionalProperties`, `writeOnly`), working directly on the parsed OpenAPI model

There are three layers.

### 1.1 Document drift test (CT-01)

The API generates its own OpenAPI documents from code at runtime (`Microsoft.AspNetCore.OpenApi`, TR-78). The test fetches `/openapi/tasks.json` and `/openapi/identity.json` from the test host and compares them with the YAML files.

**What is compared.** Both documents are first reduced to a normalised view of:
- **Operations:** every `path + method` pair and its `operationId`
- **Parameters:** `name`, `in`, `required`, and schema type and format
- **Request bodies:** content types, `required`, and the schema reference
- **Responses:** declared status codes, content types, and header names
- **Schemas:** property names, `type` and `format`, `required`, `enum` values, `readOnly`, `writeOnly`, and `additionalProperties`

**What is ignored.** `description`, `summary`, `examples`, `title`, `x-*` extensions, `servers`, and property ordering. These are documentation, not contract.

**Rules:**
- The comparison is **strict in both directions**. An operation in the code but not in the YAML fails, and so does an operation in the YAML that the code doesn't implement.
- When the generator can't express something on its own (for example the `application/merge-patch+json` content type or `readOnly`), the gap is closed with OpenAPI **document, operation, or schema transformers** in the Api project. It is never closed by loosening the test.
- On failure, the test prints a readable diff (for example `PATCH /tasks/{taskId}: response 412 missing in code`).

### 1.2 Response conformance (CT-02)

Every API test sends its requests through a shared `ContractClient`, a wrapper around the test `HttpClient`. It checks each response against the YAML for that operation:

| Check | Fails when |
|---|---|
| Status code | The status code isn't declared for the operation, and there's no `default` response |
| Content type | It isn't one of the declared types (`application/json`, `application/problem+json`) |
| Body | The body doesn't validate against the declared schema (required fields, types, formats, enums, `additionalProperties: false`, `writeOnly` fields such as `password` never appearing) |
| Headers | A declared header is missing (`Location` on `201`, `ETag` on single-task responses, `x-error-code` on errors, `WWW-Authenticate` on `401`) |

A test therefore checks its own behaviour, for example "another user's task returns 404". The contract check runs alongside it on the same response for free.

### 1.3 Contract coverage (CT-03)

`ContractClient` records every `(operationId, status code)` pair it sees. A final test fails if any **declared** response wasn't exercised by at least one test, apart from `default`, `500`, and anything explicitly excluded. Its report reads like this:

```text
Contract coverage: 31/32 responses exercised
  MISSING  Tasks_Get  304
```

This guarantees that every documented status code, such as `412`, `415`, and `409`, really has a test.

### 1.4 Other contract checks

| ID | Check |
|---|---|
| CT-04 | `/openapi/tasks.yaml` and `/openapi/identity.yaml` are served **byte-for-byte equal** to the files in `specs/api/` (TR-51). |
| CT-05 | Every error code in the [catalogue](business-rules.md#error-code-catalogue) appears in the OpenAPI `ErrorCode` enum, and the reverse. |
| CT-06 | **Frontend side:** Angular builds against TypeScript types generated from the same YAML (`openapi-typescript`, TR-F07). A contract change that breaks the UI fails `ng build`. |

---

## 2. End-to-end tests (Playwright)

### 2.1 Approach

| Decision | Choice | Why |
|---|---|---|
| Language | **Playwright for .NET** (`Microsoft.Playwright`) in an xUnit project | One test runner and one language for the whole backend team. `dotnet test` runs everything. |
| Environment | **`Aspire.Hosting.Testing`** starts the real AppHost (PostgreSQL container, API, Angular) | The tests use the exact topology of `aspire run`, with nothing mocked. URLs are discovered from Aspire, not hard-coded. |
| Lifecycle | One AppHost per test run (an xUnit collection fixture), and a new **browser context per test** | Starting the stack is slow, but each test still gets isolated cookies and storage. |
| Browser | Chromium (desktop 1280×800), plus a **mobile** profile (360×740, touch) for the responsive tests | Fast and reliable. The mobile profile covers AC-19. |
| Selectors | `GetByRole`, `GetByLabel`, `GetByText`. `data-testid` only where no accessible selector exists. | Tests read like the user story and also check that the UI is accessible. |
| Waiting | Playwright auto-waiting and web-first assertions (`Expect(...).ToBeVisibleAsync()`) | No `Thread.Sleep` or fixed delays. |
| Diagnostics | **Trace** (`trace.zip`), a screenshot, and a video kept **on failure only**, under `TestResults/playwright/` | Failures can be replayed with `playwright show-trace`. |

### 2.2 Test data

- **Seeded data is read-only.** Tests that depend on the seed (`demo@tasked.local`, `alex@tasked.local`) only read it.
- **Tests that change data register their own user** through the API (`POST /users`) with a unique email such as `e2e-<guid>@tasked.local`. Tests are then independent and can run in any order.
- Due dates are **relative to the date the test runs** (today, today + 7). There are no fixed dates.

### 2.3 Console guard

A shared fixture listens to `page.Console` and `page.PageError` in **every** test. Any `error` or `warning` message, or any uncaught exception, fails the test with the message text. This enforces TR-F17 ("no warnings in the browser console").

One narrow exception (L-10): browsers log every non-2xx response as a console error ("Failed to load resource: the server responded with a status of 412"), even when the app handles it. A test that deliberately causes an error response declares it (`ExpectHttpError(412)`), and the guard then ignores only the browser's own network line for exactly that status. Every other message still fails the test, including an undeclared status, any application `console.error` or warning, and any uncaught exception. Scenarios that declare statuses: E2E-02 (409), E2E-03 (400), E2E-10 (412), E2E-12 (404), and E2E-13 (401).

### 2.4 Scenarios

| ID | Scenario | Covers |
|---|---|---|
| E2E-01 | Register a new account, sign in, and land on an empty task list | AC-01, AC-04 |
| E2E-02 | Register with a weak password and see which rule failed, then with the demo user's email and see "This email is already registered" | AC-02, AC-03 |
| E2E-03 | Sign in with a wrong password and see the generic error; the URL stays on `/login` | AC-05 |
| E2E-04 | Open `/tasks` without signing in and get redirected to `/login` | AC-06 |
| E2E-05 | Sign in as the demo user and see the seeded tasks, sorted by due date, with the overdue task highlighted | AC-12, AC-14 |
| E2E-06 | Create a task with only a title and a due date; it appears with the status "Not started" | AC-10 |
| E2E-07 | Submit an empty title and a past due date; field errors appear and nothing is created | AC-11 |
| E2E-08 | Filter by status, then use the overdue view; only matching tasks are shown | AC-13, AC-14 |
| E2E-09 | Edit a task's title and mark it completed; the changes persist after a reload | AC-15 |
| E2E-10 | Open the same task in two browser contexts, save in one, then save in the other; the second sees the "modified elsewhere" message | AC-16 |
| E2E-11 | Delete a task, cancel the confirmation, then delete and confirm; the task disappears | AC-17 |
| E2E-12 | Sign in as Alex and open one of the demo user's task URLs; a "not found" state is shown | AC-18 |
| E2E-13 | Expire the session (the stored token is replaced by one the API rejects); the next action, a reload, ends the session and redirects to `/login` | AC-07 |
| E2E-14 | **Mobile profile:** run the main path (sign in, create, complete, delete) at 360 px with no horizontal scrolling | AC-19 |

Every acceptance criterion in [user-story.md](user-story.md) is covered by at least one scenario.

### 2.5 Structure

```text
tests/Tasked.E2E.Tests/
  Infrastructure/
    TaskedAppFixture.cs       starts the AppHost via Aspire.Hosting.Testing; exposes the Web and API URLs
    BrowserFixture.cs         Playwright, browser, contexts, and the console guard
    ApiSeeder.cs              creates unique users and tasks through the public API
  Pages/                      page objects: LoginPage, RegisterPage, TaskListPage, TaskFormPage
  Scenarios/
    AuthTests.cs              E2E-01 to E2E-04, E2E-13
    TaskCrudTests.cs          E2E-05 to E2E-11
    SecurityTests.cs          E2E-12
    MobileTests.cs            E2E-14
```

Page objects expose user intent (`await tasks.CreateAsync(title, dueDate)`), not selectors. Assertions stay in the tests.

### 2.6 Running

```powershell
dotnet build tests/Tasked.E2E.Tests
pwsh tests/Tasked.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
dotnet test tests/Tasked.E2E.Tests
```

Docker must be running, because the AppHost starts PostgreSQL. E2E tests are tagged `[Trait("Category", "E2E")]` and live in their own project, so that the fast suites (`dotnet test --solution Tasked.slnx --filter-not-trait "Category=E2E"`) run without browsers.
