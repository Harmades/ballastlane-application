# Limitations and Known Issues

A running log of the issues, gaps, and trade-offs found while specifying Tasked.

- **Open issues** need a decision or a fix before or during implementation.
- **Accepted limitations** are deliberate trade-offs, with their reasons.
- **Out of scope** lists features we chose not to build.

When an issue is resolved, set its status to **Resolved**, say where it was fixed, and leave it in place for the record.

---

## Open issues

| ID | Issue | Impact | Proposed fix | Status |
|---|---|---|---|---|
| L-01 | **Time-zone mismatch for "today".** The server checks due dates against the **UTC** date (BR-T-07, BR-T-08), but the UI uses the user's **local** date (TR-F14, BR-T-11). | In the evening in the Americas it's already tomorrow in UTC, so a task due "today" is rejected as past, even though the UI allowed it. "Overdue" can also disagree between the UI and the API's `filter`. | The client sends its IANA time zone (an `x-timezone` header, defaulting to `UTC`). The server computes "today" in that zone through `TimeProvider` plus `TimeZoneInfo`. Update BR-T-07, BR-T-08, the conventions headers table, and the OpenAPI files. | Resolved (phase 2): specs updated (BR-T-07, BR-T-15, `x-timezone` header, TR-F10) |
| L-02 | **Seed data vs the business rules.** The seed includes an overdue task, which BR-T-07 would reject. Fixed seed dates would go stale over time. | Seeding fails, or the demo shows old or wrong data. | Seed dates are relative to the startup date. The seeder writes through the repository and bypasses the domain rules, and only runs on an empty database. Document this in technical-requirements § 10. | Resolved (phase 4): TR-83 and the seed data table updated; `DemoDataSeeder` |
| L-03 | **The 401 response has no ProblemDetails body.** JWT bearer authentication returns an empty `401` by default, but the contract promises ProblemDetails with `code: Unauthenticated` and `x-error-code`. | The contract tests (CT-02) fail, and the UI gets no error code. | Write the ProblemDetails response in `JwtBearerEvents.OnChallenge`. Add this to TR-42. | Resolved (phase 5): TR-42 |
| L-04 | **No brute-force protection on login.** `POST /auth/token` accepts unlimited attempts. | Passwords can be guessed online. | Use ASP.NET Core's built-in rate limiter (for example 5 attempts per minute per IP and per username), returning `429` with `Retry-After`. Add `TooManyRequests` to the error catalogue and the OpenAPI files. | Resolved (phase 5): TR-49, `TooManyRequests` 429 |
| L-05 | **The GenAI deliverable isn't documented.** The exercise grades the prompt used, the output, and how it was validated and corrected. | A graded criterion has nothing behind it. | Add a `genai.md`, written as the work happens: the prompts (with the specs as context), sample output, what was rejected or corrected and why, and how edge cases, authentication, and validation were checked. | Resolved (final pass): the per-phase record is [docs/genai-log.md](docs/genai-log.md), and [docs/genai.md](docs/genai.md) is a draft write-up for the developer to curate |
| L-06 | **No logging policy.** What may and may not be logged isn't specified. | Passwords, tokens, or personal data could end up in logs and traces. | Never log passwords, tokens, or `Authorization` headers. Mask emails (`m***@example.com`). Log at Information for requests and Warning for handled failures. Use structured logging only. | Resolved (phase 5): TR-85 |
| L-07 | **The OpenAPI files haven't been fully linted.** Only YAML parsing and `$ref` resolution were checked; Redocly was blocked in the authoring environment. | Spec-level mistakes may go unnoticed until the contract tests run. | Run `npx @redocly/cli lint specs/api/*.yaml` and fix any findings. | Open: in phase 5 the contracts load through `Microsoft.OpenApi` with no diagnostics, and CT-01 to CT-05 pass. Running Redocly (an npm download) was blocked in the authoring environment in phase 5 and again in the final pass, so the developer needs to run it: `npx @redocly/cli lint specs/api/*.yaml`. |
| L-08 | **The presentation isn't outlined.** | The demo may run long or miss graded points. | A short `presentation.md` checklist: user story → architecture → live demo → TDD and tests → GenAI → trade-offs (this file). | Resolved (final pass): [docs/presentation.md](docs/presentation.md) |
| L-09 | **`required` plus `readOnly` and `writeOnly` in the OpenAPI schemas.** `Task` and `User` list read-only fields (and `User` the write-only `password`) as required, which OpenAPI 3.1 leaves to tooling to interpret. | Some generators or validators may demand `id` in create requests, or `password` in responses. | Check the behaviour of `openapi-typescript` and `JsonSchema.Net` early. If they don't cope, split the request and response schemas, or handle it in the contract test. | Resolved (phase 5 and 6): the in-house validator applies `required` per direction (readOnly fields aren't required in requests, writeOnly fields must never appear in responses). `openapi-typescript` keeps them required on the one generated type, so `core/api/api-types.ts` derives request shapes with `Pick` and `Omit` (`TaskDraft`, `Registration`, `User` without `password`). |
| L-10 | **Browsers log failed HTTP responses as console errors.** Chrome writes "Failed to load resource: the server responded with a status of 400" for every non-2xx response, even when the app handles it. | The TR-F17 E2E fixture (testing § 2) fails any test that sees a console `error`, so tests that deliberately cause a 400, 404 or 412 (AC-05, AC-16, AC-18) would fail although the page is correct. The happy-path demo flow is clean (checked in phase 6). | A test declares the statuses it causes, and the console guard ignores only the browser's network line for those statuses. Application `console.error` calls, warnings and uncaught exceptions stay fatal. | Resolved (phase 7): testing § 2.3, decided by the developer |

## Accepted limitations

| ID | Limitation | Why it's accepted | Production alternative |
|---|---|---|---|
| A-01 | **OAuth password grant.** The API issues its own JWTs from email and password. | The exercise requires user creation and login against our own database. | An OIDC provider (Entra ID, Keycloak) with Authorization Code + PKCE. |
| A-02 | **No refresh tokens, logout, or revocation.** Tokens are valid for 60 minutes; "sign out" only discards them on the client. | Keeps auth simple and stateless. | Short-lived access tokens, rotating refresh tokens, and a deny-list or reference tokens. |
| A-03 | **HS256 with a shared symmetric key.** | There's a single service that both issues and validates tokens. | RS256 or ES256 with key rotation and a JWKS endpoint. |
| A-04 | **The token is stored in `sessionStorage`.** It's readable by JavaScript, so an XSS bug could steal it. | No backend-for-frontend in scope. Mitigated by the short lifetime, Angular's output escaping, and no third-party scripts. | A backend-for-frontend with HTTP-only, `SameSite` cookies. |
| A-05 | **POST isn't idempotent.** There's no `Repeatability-Request-ID`, as the Azure guidelines recommend. | Out of proportion for the exercise. The UI disables submit while a request is in flight. | Repeatability headers, or an idempotency-key table. |
| A-06 | **Paging uses `skip`.** Items can be skipped or duplicated if data changes between pages, and deep pages are slower. | Simple, and the guidelines allow it with documentation. Personal task lists are small. | Keyset (continuation-token) paging on `(dueDate, id)`. |
| A-07 | **Correlation ID only in error bodies.** Requests accept `traceparent`, but successful responses don't return a trace ID. | Uses the standard W3C Trace Context and nothing custom. | A response header (`traceresponse` or `x-request-id`) on every response. |
| A-08 | **The `filter` subset has no functions** (`contains`, `startswith`), so there's no title search. | Keeps the hand-written parser small. | Add `contains(title, '…')` backed by a trigram index. |
| A-09 | **DELETE returns `204` for a missing task.** | Follows the Azure guidelines: DELETE is idempotent. | Same; it's a convention, not a defect. Explained during the presentation. |
| A-10 | **Light theme only.** | Minimalist scope. The tokens are semantic, so dark mode is a token override later. | A `.dark` token set plus a `prefers-color-scheme` toggle. |
| A-11 | **Single API host for both APIs.** "Two APIs" are two OpenAPI document groups in one ASP.NET host. | Simpler with Aspire; the boundaries are still explicit in the code. | Separate deployable services if they ever need to scale independently. |
| A-12 | **Concurrency check is optional.** `If-Match` isn't required on PATCH, so a client that omits it gets last-write-wins. | Keeps simple clients working. The Tasked UI always sends it. | Require `If-Match` (`428 Precondition Required`). |
| A-13 | **`openapi-typescript` runs on TypeScript 6 through a scoped npm `overrides` entry.** Its peer range is TypeScript ^5, while Angular 22 needs TypeScript 6. | It generates correct types for both contracts on TypeScript 6 (checked in phase 6). The override covers only this dev tool, so peer checks stay strict for everything else. | Remove the override once `openapi-typescript` declares TypeScript 6 support. |

## Out of scope

Password reset, email verification, profile editing, account deletion, sharing or assigning tasks, comments, attachments, reminders, roles and administration, multi-tenancy, localisation (the UI is English only), and production deployment and infrastructure.
