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
