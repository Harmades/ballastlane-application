# GenAI Log

Raw notes per implementation phase (INSTRUCTIONS.md § 6). The developer curates these into the final GenAI write-up (L-05).

## Phase 1: Scaffold
- **Instruction:** "Implement using INSTRUCTIONS.md", phase 1 (TR § 1–3, TR § 10).
- **Generated:** `Tasked.slnx`, `Directory.Build.props`, `Directory.Packages.props` (central package management), `.editorconfig`, `global.json`, the AppHost (`src/Tasked.AppHost/AppHost.cs`), and the architecture tests (`tests/Tasked.Architecture.Tests/DependencyRuleTests.cs`).
- **Validated by:** `dotnet build -warnaserror` is clean; 13 architecture tests are green; the AppHost started the dashboard, PostgreSQL, pgAdmin, and the API.
- **Corrected:**
  - `AddProject<Projects.Tasked_Api>` is **obsolete in Aspire 17**. The build (warnings as errors) caught it, and it was replaced by `AddDotnetProject("api", path)` from `Aspire.Hosting.Dotnet`, dropping the AppHost → Api project reference.
  - `dotnet test` on the .NET 10 SDK refused the VSTest mode used by xUnit v3, so the solution opted into Microsoft.Testing.Platform through `global.json`. `coverlet.collector` doesn't work with MTP, so it was replaced by `Microsoft.Testing.Extensions.CodeCoverage`. Consequence: the VSTest filter syntax in the specs (`--filter "Category!=E2E"`) has to become the MTP/xUnit syntax (`--filter-not-trait "Category=E2E"`).
  - The `dotnet new xunit` template generated xUnit v2. The projects were rewritten by hand for `xunit.v3`.
  - A name clash between `NetArchTest.Rules.TestResult` and `Xunit.TestResult` was fixed with a fully qualified name.
- **Edge cases:** the forbidden-library check (TR-10 to TR-13) inspects referenced assemblies, so a transitive EF Core or MediatR reference would also fail the build. Architecture tests live in their own project, `Tasked.Architecture.Tests` (TR-27), rather than inside another test project.

## Phase 2: Domain
- **Instruction:** phase 2 (business-rules.md; TR-24 to TR-26, TR-30, TR-31; L-01).
- **Generated:** `src/Tasked.Domain/Tasks/TaskItem.cs`, `src/Tasked.Domain/Users/UserRegistration.cs`, `Result`/`Error`/`ValidationErrors`/`Optional`, and 60 tests in `tests/Tasked.Domain.Tests`.
- **Validated by:** the tests were written first and committed red (48 compile errors), then turned green. Domain coverage is 94.4% of lines and 93.3% of branches (TR-76 requires 80%).
- **Corrected:**
  - **L-01 resolved in the specs before any code:** "today" is the caller's local date through an `x-timezone` header (BR-T-07, BR-T-15, `InvalidTimeZone`). The domain only receives `today` as a `DateOnly`, so it stays time-zone agnostic.
  - The analyzers (warnings as errors) rejected static factory members on `Result<T>` (CA1000), so it uses implicit conversions only. CA1716 (VB keyword clashes for `Error` and `Optional`) was disabled with a justification, because the solution is C# only.
- **Edge cases:**
  - `status` and `dueDate` are validated from raw strings, so a malformed value becomes a field error (BR-T-06, BR-T-07) instead of a generic JSON error.
  - An unchanged past due date is accepted on update (BR-T-08).
  - A failed update leaves the entity untouched.
  - Email validation rejects display-name forms (`Maya <maya@x>`) and multiple `@` characters.
  - Every field error is reported together (BR-T-14).

## Phase 3: Application
- **Instruction:** phase 3 (TR-21, TR-25, TR-56, TR-58; api-conventions § Filtering; L-01).
- **Generated:** ports (`ITaskRepository`, `IUserRepository`, `IPasswordHasher`, `ITokenIssuer`); `TaskService`, `UserService`, `AuthService`; `TaskQueryParser`; `Today` (time zones); the filter tokenizer and recursive-descent parser (`src/Tasked.Application/Tasks/Filtering/FilterParser.cs`); and 95 tests.
- **Validated by:** the tests were committed red first. 95 tests are green, and Application coverage is 95.9% of lines and 90% of branches. The filter tests cover every operator, precedence (`and` over `or`, `not` over `and`), left associativity, grouping, `''` escaping, case sensitivity, the 1024-character and 10-comparison limits, type checks on literals, and malformed input.
- **Corrected:**
  - The `SortDirection` enum clashed with `Shouldly.SortDirection` in tests; fixed with a using alias.
  - The xUnit v3 analyzer (xUnit1051) required `TestContext.Current.CancellationToken` in NSubstitute `DidNotReceive` calls.
  - The parser reports errors through return values, not exceptions, which avoids custom exception types and the CA1032/CA1064 analyzer rules.
- **Edge cases:**
  - Unknown emails still run a hash verification against a dummy hash, so timing doesn't reveal which emails exist (BR-U-07).
  - `If-Match` is checked before validation. A concurrent write detected by the repository (version mismatch) is also reported as 412.
  - Read-only fields are accepted only when equal to the current value, comparing instants rather than strings for dates (BR-T-12).
  - Only IANA time-zone IDs are accepted, even on Windows, where Windows zone IDs would also resolve (BR-T-15).
  - A task created at 21:00 in New York, which is already the next day in UTC, now uses the local date (L-01).
  - Lists fetch `maxpagesize + 1` rows to decide whether a `nextLink` is needed, without a `COUNT(*)`.

## Phase 4: Infrastructure
- **Instruction:** phase 4 (TR § 4, TR § 5, TR-83, the seed data table; L-02).
- **Generated:** `0001_initial.sql`; `MigrationRunner` (embedded scripts, a transaction per script, an advisory lock); `TaskRepository` and `UserRepository` (raw Npgsql, ordinal mapping); `FilterSqlBuilder` (syntax tree to parameterised `WHERE`); `Pbkdf2PasswordHasher`; `JwtTokenIssuer` and `JwtOptions` with a validator; `DemoDataSeeder`; and `DependencyInjection.AddInfrastructure`.
- **Validated by:** the tests were committed red, then 33 tests passed against a real `postgres:17-alpine` started by Testcontainers. They cover migrations (including idempotency), the round trip, owner isolation, sorting with the `id` tie-breaker, `skip` paging with the one-extra-row check, 7 filter translations, optimistic concurrency, scoped delete, the case-insensitive unique email, the JWT claims and lifetime, rejection of a weak key, and seeding (once, with relative dates).
- **Corrected:**
  - **L-02 resolved in the specs first:** TR-83 and the seed table now define dates relative to today, seeding only when no users exist, and bypassing BR-T-07 on purpose.
  - The analyzers flagged an unchecked `TryParse` (CA1806) when mapping the status column; it now throws on impossible data, because the CHECK constraint guarantees valid values.
  - The xUnit collection class was renamed because of CA1711.
  - Embedded migration scripts get an explicit `LogicalName`, because file names starting with digits are otherwise mangled into resource names.
- **Edge cases:**
  - `UPDATE … WHERE version = @expected` reports conflicts without a separate read.
  - Unique violations (SQLSTATE 23505) become a `false` result rather than an exception, so concurrent registrations can't both win.
  - `DateTimeOffset` values are converted to UTC before writing to `timestamptz`.
  - The hasher returns `Failed` for a malformed stored hash instead of throwing.
  - Each Testcontainers test isolates data with fresh users or a fresh database.

## Phase 5: API
- **Instruction:** "Okay go ahead implement using the instructions." Phase 5 of INSTRUCTIONS.md, with the OpenAPI files, api-conventions, TR § 5–6 and testing § 1 as context.
- **Generated:** the controllers (`src/Tasked.Api/Controllers/TasksController.cs`), the ProblemDetails pipeline (`Http/Problems.cs`), hand-written request readers, JWT bearer with a ProblemDetails challenge, the token rate limiter, CORS, OpenAPI transformers (`OpenApi/ContractTransformers.cs`), YAML and Scalar serving, the AppHost secret parameter, and the contract-test kit: `ContractClient`, an in-house `OpenApiSchemaValidator`, `OpenApiNormalizer` and the coverage fixture (`tests/Tasked.Api.Tests/Contract/`).
- **Validated by:** the Redocly lint was not run: it was blocked in the authoring environment, and the developer chose to close the phase without it (L-07 stays open). Then, 94 API tests written and committed red first, all green against PostgreSQL in Testcontainers. CT-01 (generated vs. design-first documents, both directions), CT-02 (every response validated against the YAML), CT-03 (29/29 declared responses exercised), CT-04 (served YAML byte-equal), CT-05 (catalogue = OpenAPI enums = `ErrorCodes`). The full suite is 296 tests and the build has zero warnings. A manual pass against the real Aspire stack: seeded demo sign-in, every endpoint's status codes (201, 409, 200, 304, 412, 415, 204, 429), and a live request sent from `/scalar`.
- **Corrected:**
  - **L-03, L-04, L-06** were resolved in the specs first (TR-42, TR-49, TR-85), then tested and implemented.
  - The JWT key moved from base64 to "at least 32 UTF-8 characters", to match TR-43 and the Aspire-generated value. Its test came first.
  - **A test contradicted the contract:** it expected ProblemDetails for a bad `api-version` on `POST /auth/token`, but the YAML declares only OAuth errors for that 400. The contract wins (INSTRUCTIONS § 1), so the test was corrected and an `IProblemDetailsWriter` answers `invalid_request` there.
  - **The identity contract got a shared `ErrorCode` component,** the same shape as the tasks contract, so both documents can be generated from one enum.
  - **CT-01 caught several real drifts, each closed in code, never by loosening the test:**
    - Numbers were typed `integer|string` (the web JSON defaults read numbers from strings); fixed with `JsonNumberHandling.Strict`.
    - Enums were camelCased or typed as integers, because options converters override `[JsonConverter]`; fixed with per-enum converters and `JsonStringEnumMemberName`.
    - Nested types were inlined instead of referenced.
    - `UnmappedMemberHandling.Disallow` closed every schema.
    - `description` lost its `null` type.
  - **Asp.Versioning issues:**
    - It wrote its own `code` values (`ApiVersionUnspecified`), which CT-02 flagged; they are now mapped to catalogue codes.
    - The fallback policy turned its 400 rejections, and unknown routes, into 401s; the policy now applies only to controller actions.
    - Its AV0029 and AV0030 analyzers were suppressed with a reason: documents are grouped by API, not by version.
  - Scalar first sent live requests to the YAML's illustrative port, then to a malformed `//tasks`; it now uses the request's origin.
- **Edge cases:**
  - Unknown, read-only, wrongly typed and absent-versus-null fields are told apart by reading the JSON by hand.
  - `If-Match` accepts `*` and weak tags; an unparseable value can never match.
  - Another user's task gives 404 on read and update and 204 on delete, with nothing deleted.
  - A malformed id gives 404 `TaskNotFound`.
  - Unknown query parameters are rejected.
  - `traceId` follows an incoming `traceparent`.
  - A 500 never leaks details.
  - The sign-in limiter is partitioned by IP and username; the form is buffered first so the partition can read the username.
  - A token for a deleted user gives 401 on `/users/me`.
  - Emails are masked in logs, and no bodies, passwords or tokens are logged.

## Phase 6: Angular frontend
- **Instruction:** "Start Phase 6". INSTRUCTIONS.md phase 6, with TR § 7, design.md, the OpenAPI files and the user story's acceptance criteria as context. The developer chose `@lucide/angular` over `lucide-angular`, and a scoped npm override so `openapi-typescript` runs on TypeScript 6 (A-13).
- **Generated:** the Angular 22 app (zoneless, standalone, OnPush, strict): the runtime config and the API types generated from both contracts; `ApiError`; the auth store, guards and the four interceptors in TR-F10's order; the OData filter builder and the route-scoped `TasksStore`; the `shared/ui` design system (button, field, segmented, switch, badge, card, banner, dialog on CDK Dialog, menu on CDK Menu, feedback); the task components; the pages, app shell and lazy routes; and the AppHost `web` resource (`AddJavaScriptApp`, with CORS fed the web origin).
- **Validated by:** 66 unit tests, committed red before each implementation (dates, filters, `ApiError`, interceptors, `AuthStore`, guards, `TasksStore`, primitives, task components, form helpers). `npm run lint` passes with zero warnings, and it now enforces the layer boundaries: deliberate violations from shared, core and a second feature were each reported, then removed. `ng build` and the .NET build have zero warnings, and all 296 backend tests still pass. A manual pass on the real Aspire stack covered AC-01 to AC-06 and AC-10 to AC-19: sign-in redirect and return, the generic wrong-password message, the password rule message, the case-insensitive duplicate email, filters in the URL, create with field errors and focus, the 412 banner keeping edits and then Reload, saving an edit, quick complete, delete with confirmation, a deleted task's URL showing "not found", the `**` page, and the 360 px layout with no horizontal scroll. The console was clean apart from the browser's own lines for deliberate 400, 404 and 412 responses (L-10).
- **Corrected:**
  - The app initializer called `inject()` after an `await`, so it failed outside the injection context; the services are now injected first.
  - CDK's a11y stylesheet was missing, so the LiveAnnouncer's text ("1 task") showed on the page.
  - The boundaries config classified every file under `src/app` as `app`, so no layer rule ever fired. Root files are now classified with a file descriptor, and probes prove each rule.
  - A loading button's click guard ran after the consumer's `(click)`; it now listens in the capture phase.
  - Lint renamed outputs that shadowed DOM events (`toggle`, `remove`). Spec fixes were limited to typing and those renames, with no assertion changed.
  - Server field errors now follow TR-F11 literally (`setErrors({ server })`), through `shared/utils/forms.ts`.
  - TR § 7.1 was updated first to name the two generated schema files.
- **Edge cases:**
  - Stale list responses are dropped by a generation counter.
  - Quick complete is optimistic and rolls back on failure.
  - An edit sends only the changed fields as a merge patch with `If-Match`; an unchanged past due date stays valid (BR-T-08).
  - `returnUrl` is accepted only for same-app paths.
  - A rejected stored token is cleared at start-up without breaking boot.
  - `?pages=` restores loaded pages, capped at 10.
  - Due dates never pass through UTC.

## Phase 7: End-to-end tests
- **Instruction:** "Start Phase 7". INSTRUCTIONS.md phase 7, with testing § 2 and the user story as context. L-10 was put to the developer first (quoting testing § 2.3), and they chose "expected statuses only".
- **Generated:** `tests/Tasked.E2E.Tests`, with these parts:
  - `TaskedAppFixture` starts the real AppHost through Aspire.Hosting.Testing, with container volumes removed so each run gets a fresh, seeded database.
  - `E2ETest` gives each test a new browser context. It keeps a trace, a screenshot and a video only when the test fails.
  - `ConsoleGuard` fails a test on any console error or warning, or uncaught exception.
  - `ApiSeeder` creates unique users and tasks through the public API.
  - Page objects for the login, register, task list and form pages; the task list works at desktop and mobile widths.
  - Scenarios E2E-01 to E2E-14.
- **Validated by:**
  - `dotnet test tests/Tasked.E2E.Tests` was green twice in a row (14 of 14, about 1 min 13 s each, including starting the stack).
  - The guard was checked by removing E2E-03's `ExpectHttpError(400)`: the test then failed, naming the token URL. The declaration was then restored.
  - Failure artifacts appeared only for the tests that failed in the earlier run.
  - The fast suites still pass (296 tests), and the solution builds with zero warnings.
- **Corrected:**
  - **An accessibility bug in the app:** the list's sort `<select>` sat inside a `<label>`, so its accessible name was its whole option list ("Sort Due date ↑ … Title A–Z"). `GetByLabel("Title")` matched it while the list page was still on screen, which failed five scenarios. The select now has `aria-label="Sort"`, and the form page object waits for the page heading.
  - Exact label matching was tried and dropped, because required labels read "Title required" (the visually hidden text). This would have broken the very lookups it was meant to protect.
  - The collection class was renamed for CA1711.
  - E2E-13 was respecified first: clearing storage doesn't end a session already loaded in memory, so the test stores a token with a broken signature and reloads. The API's 401 then ends the session.
- **Edge cases:**
  - Due dates are relative to the local date, and the seeder sends the machine's IANA zone as `x-timezone`.
  - Seeded users are only read.
  - The mobile scenario checks for horizontal scrolling at every step.
  - E2E-10 uses two browser contexts, checks that the user's input survives the 412, and checks that Reload brings the other context's change.
  - E2E-12 checks that another user's task shows no trace of its title.

## Final pass: done criteria
- **Instruction:** "Start final pass". The INSTRUCTIONS.md § 4 done criteria: every gate passes from a clean clone, every BR, CT, E2E and AC ID has a test, CT-03 is at 100%, and the README matches reality.
- **Generated:** [genai.md](genai.md) (a draft write-up for the developer to curate, L-05), [presentation.md](presentation.md) (L-08), the AC references in each E2E scenario, and the README corrections.
- **Validated by:**
  - A script traced all 60 spec IDs to tests. CT-06 is a compile-time check, noted in `api-types.ts`.
  - A fresh clone of the branch passed every gate, with the line-ending fix below:
    - `dotnet build -warnaserror` with zero warnings, and 296 fast tests
    - CT-03 at 29/29
    - `npm ci`, `npm run lint`, 66 web tests, and `npm run build`
    - `dotnet test tests/Tasked.E2E.Tests` green twice in a row (14 of 14)
- **Corrected:**
  - **AC-03 was not mapped:** testing § 2.4 claimed every AC was covered, but AC-03 had no scenario. Specs first: E2E-02 now also checks the weak-password rule message.
  - **PostgreSQL version drift:** TR-03 said "MUST be PostgreSQL 17", but the AppHost ran Aspire's default `postgres:18.6`. Pinning 17 would have broken the developer's existing data volume, so the developer chose to move the spec to 18. The AppHost tag is now pinned, and the Testcontainers images follow.
  - **Line endings:** the clean clone failed the Prettier gate on 66 files, because `core.autocrlf` checked them out with CRLF. A scoped `.gitattributes` and an `.editorconfig` override keep the web app on LF. Lint was re-verified from another fresh clone.
- **Still open:** L-07. The Redocly lint was blocked by the environment's permission classifier a third time, and it was not worked around. The developer needs to run `npx @redocly/cli lint specs/api/*.yaml`.

## Post-review: root URLs
- **Instruction:** the developer ran the AppHost as the README says. The frontend URL showed a blank page, and the API URL showed nothing until `/scalar` was appended. The API root should open the docs.
- **Corrected:**
  - **Blank page at `/`:** the guest-only routes are lazy children of an empty path. The router matched `''` there, found no child, and never reached the shell's `'' → tasks` redirect. No test opened the root URL: the unit tests navigate to explicit paths, and E2E starts at `/login` or `/tasks`. A new routing spec was red first. The redirect now comes before the auth route, so a guest lands on sign in and a signed-in user on the task list.
  - **The routing spec's first run timed out:** the navigation wasn't hanging. Vitest transforms a lazy chunk the first time it is imported, which took about 8 s against a 5 s test timeout. A probe that timed each step showed this. The spec now loads the lazy chunks in `beforeAll`, and no test timeout was raised.
  - **API root:** specs first: TR-51 now requires `/` to redirect to `/scalar`. The test was red with a 404. The redirect is anonymous and Development-only, and it is excluded from the generated document so CT-01 still matches the YAML.
- **Validated by:** 69 web tests and lint; the API suite (95, including the contract tests); the live AppHost, where `/` shows Sign in with an empty console and the API URL opens Scalar.
