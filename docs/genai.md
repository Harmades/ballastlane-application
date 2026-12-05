# How GenAI was used

A draft of the GenAI write-up the exercise grades (L-05), for the developer to curate. The phase-by-phase record it summarises is [genai-log.md](genai-log.md).

## The approach: specs as the prompt

The AI wasn't asked to "build a task app". It was given a written contract, and the code had to satisfy it.

1. **Specify first.** Business rules with IDs (BR-T-01 to BR-T-15, BR-U-01 to BR-U-08), technical requirements (TR-…), the two OpenAPI files, the design system, and acceptance criteria (AC-01 to AC-19) were written and reviewed before any code ([specs/](../specs/README.md)).
2. **Give the AI a build plan, not a wish.** [INSTRUCTIONS.md](../INSTRUCTIONS.md) sets the order of the specs (precedence), seven phases each with a gate, TDD (tests committed red, then green), forbidden libraries, zero warnings, and **when to stop and ask** (spec conflicts, new packages, weakening a test, anything destructive or outside the repo).
3. **Short prompts.** Each phase started with an instruction such as "Start Phase 6"; the specs did the rest. Decisions the specs didn't settle came back as questions with a recommendation.

## How the output was validated

| Layer | Check |
|---|---|
| Rules | One unit test per business rule, named after its ID, written before the code |
| Architecture | NetArchTest dependency rules and a forbidden-library check; ESLint layer boundaries for the Angular app, each rule proven with a deliberate violation |
| Contract | CT-01 to CT-05: the generated OpenAPI documents are compared with the design-first YAML in both directions, every response is validated against the YAML, and 29/29 declared responses are exercised |
| UI | 66 Angular unit tests, and a manual pass of every acceptance criterion with an empty console |
| End to end | 14 Playwright scenarios against the real Aspire stack, green twice in a row; a console guard fails any test with a browser error or warning |
| Hygiene | Warnings as errors, strict TypeScript, lint with zero warnings |

Every check ran on real infrastructure: PostgreSQL in Testcontainers for the integration and API tests, and the full AppHost for E2E.

## What the AI got wrong, and how it was caught

Representative corrections (the full list is in the log):

- **Outdated APIs:** Aspire 17 marked `AddProject<T>` obsolete, and the .NET 10 SDK refused xUnit v3 under VSTest. The warnings-as-errors build caught both.
- **Contract drift, caught by CT-01:** numbers typed `integer|string`, enums camelCased or typed as integers, schemas wrongly closed, and nullable fields losing `null`. Each was fixed in code, never by loosening the test.
- **A test that contradicted the contract:** it expected ProblemDetails where the YAML declares OAuth errors. The contract won, as the precedence rules say.
- **Angular runtime bugs the unit tests couldn't see:**
  - `inject()` was called after an `await` in the app initializer, which gave a blank page.
  - A missing CDK stylesheet left screen-reader-only text visible.
  - The live manual pass found both.
- **A lint rule that silently enforced nothing:** a misconfigured boundaries rule passed everything. It was caught by deliberately importing across layers.
- **An accessibility bug found by E2E:** a `<label>` wrapping the sort `<select>` made its accessible name its whole option list.

## Where a human decided

The AI stopped and asked when the specs didn't settle something:
- the icon package for Angular 22
- a scoped npm override so `openapi-typescript` runs on TypeScript 6
- how the E2E console guard treats the browser's own logging of expected HTTP errors
- closing phase 5 without the Redocly lint, which the environment blocked

Each decision is recorded in [LIMITATIONS.md](../LIMITATIONS.md) and the specs.

## Edge cases verified

- **Auth:**
  - unknown email and wrong password give the same answer, with the same hashing work (BR-U-07)
  - an expired or tampered token ends the session
  - sign-in is rate limited (429 with `Retry-After`)
  - `returnUrl` only accepts paths inside the app
- **Validation:**
  - several errors are reported together
  - unknown and read-only fields are rejected
  - an unchanged past due date stays editable
  - "today" is computed in the caller's time zone (L-01)
- **Privacy and concurrency:**
  - another user's task behaves exactly like a missing one
  - ETag / `If-Match` gives 412, and the UI keeps the user's edits
