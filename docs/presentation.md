# Presentation outline

A checklist for the walkthrough (L-08). Aim for about 25 minutes plus questions.

## Before you start

- [ ] Docker Desktop is running. `dotnet run --project src/Tasked.AppHost` is already up, with the dashboard open.
- [ ] Two browser windows are ready: the app, signed out, and `/scalar` on the API.
- [ ] The demo accounts are at hand: `demo@tasked.local` / `Demo1234!` and `alex@tasked.local` / `Alex1234!`.
- [ ] A terminal is in the repository root for the test commands.

## 1. User story (2 min)

- [ ] As a user I want my own task list, with status and due dates, so I can keep track of my work ([user-story.md](../specs/user-story.md)).
- [ ] 19 acceptance criteria. Each maps to an end-to-end scenario ([testing.md § 2.4](../specs/testing.md)).

## 2. Architecture (4 min)

- [ ] The Clean Architecture diagram from the [README](../README.md): Domain ← Application ← Infrastructure / Api, with no ORM and no mediator.
- [ ] The rules are enforced: architecture tests, and ESLint boundaries for Angular.
- [ ] Design-first API: two OpenAPI contracts (tasks, identity), Azure REST guidelines, ProblemDetails with error codes.
- [ ] Aspire runs PostgreSQL, the API and Angular with one command, with OpenTelemetry in the dashboard.

## 3. Live demo (8 min)

- [ ] Open `/tasks` while signed out: the app redirects to sign in (AC-06).
- [ ] Sign in with a wrong password: the error is generic (AC-05). Then sign in as demo.
- [ ] Point out the list: sorted by due date, with the overdue task highlighted (AC-12, AC-14).
- [ ] Filter by status, then turn on "Overdue only". The URL keeps the view, so reload the page.
- [ ] Create a task. First submit it empty with a past date to show the field errors (AC-11), then create it properly (AC-10).
- [ ] Quick-complete a task, then edit one (AC-15).
- [ ] **Conflict:** open the same task in two tabs, save in one, then save in the other. The banner appears and the edits are kept (AC-16).
- [ ] Delete a task: cancel first, then confirm (AC-17).
- [ ] Sign in as Alex and paste a demo task's URL: "not found" (AC-18).
- [ ] Use device mode at 360 px: the cards and the ⋯ menu work (AC-19).
- [ ] Show the API side: `/scalar`, one live request, then a ProblemDetails response with `x-error-code`.
- [ ] Show the dashboard's traces for those requests.

## 4. TDD and tests (5 min)

- [ ] `git log --oneline`: each phase has red `test(...)` commits before green `feat(...)` commits.
- [ ] Unit tests named after business-rule IDs (open one BR test).
- [ ] The contract tests: generated vs. design-first documents, every response validated against the YAML, and 29/29 responses covered.
- [ ] Integration tests with Testcontainers PostgreSQL.
- [ ] E2E: Playwright for .NET against the real AppHost, with a console guard. Run `dotnet test tests/Tasked.E2E.Tests`, or show a previous run.
- [ ] The test counts: 296 .NET tests (excluding E2E), 66 Angular unit tests, and 14 E2E scenarios.

## 5. GenAI (4 min)

- [ ] Specs as the prompt, and INSTRUCTIONS.md as the build plan, including when the AI must stop and ask ([genai.md](genai.md)).
- [ ] Two or three real corrections from [genai-log.md](genai-log.md):
  - contract drift caught by CT-01
  - the blank page caused by `inject()` after `await`
  - the boundaries lint that enforced nothing until it was probed
- [ ] The decisions the AI handed back to a human.

## 6. Trade-offs (2 min)

- [ ] Walk through the [LIMITATIONS.md](../LIMITATIONS.md) accepted limitations:
  - the password grant, with no refresh tokens
  - the token in `sessionStorage`
  - `skip` paging
  - HS256
- [ ] For each one, say what production would use instead.
- [ ] Mention anything still open.

## Likely questions

- *Why no EF Core?* The exercise asked for it. Hand-written SQL with Npgsql, and repositories behind application ports.
- *Why does DELETE return 204 for a missing task?* DELETE is idempotent (Azure guidelines, A-09).
- *How would you scale it?* Stateless API, keyset paging (A-06), and splitting the identity API out (A-11).
