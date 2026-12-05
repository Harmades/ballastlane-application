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
