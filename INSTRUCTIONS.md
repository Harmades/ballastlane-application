# Implementation Instructions

How to build **Tasked** from its specs. Start from the prompt *"Implement using INSTRUCTIONS.md"*.
These instructions don't restate the specs; they point to them. **Read the referenced sections before each phase.**

## 1. Specs

The specs are listed in [specs/README.md](specs/README.md). When two specs disagree, this order wins:

1. [specs/api/](specs/api/): the OpenAPI contracts
2. [business-rules.md](specs/business-rules.md)
3. [technical-requirements.md](specs/technical-requirements.md)
4. [api-conventions.md](specs/api-conventions.md)
5. [design.md](specs/design.md)
6. [testing.md](specs/testing.md)
7. [user-story.md](specs/user-story.md)
8. [rest-guidelines.md](specs/rest-guidelines.md)

Also check [LIMITATIONS.md](LIMITATIONS.md) for known issues.

## 2. Rules

- **TDD:** red, then green, then refactor, for every behaviour (TR-70). Name tests after the ID they prove (TR-72).
- **Forbidden libraries and patterns:** TR-10 to TR-13, TR-F05, TR-F19.
- **Dependency rule:** TR-20 to TR-23, enforced by architecture tests (TR-27).
- **Zero warnings:** TR-77, TR-F17, TR-F18.
- **Packages:** use only those named in the specs, plus the first-party Microsoft and Angular packages they imply. Anything else: stop and ask.
- **Never weaken, skip, or delete a test to get green.** Never edit generated files (TR-F07). Never commit secrets (TR-43).

## 3. Workflow

- Work on `feature/implementation`. Never commit to `main`, and never push.
- Commit after each green step, using Conventional Commits that cite the IDs, for example `test(domain): BR-T-03 …` followed by `feat(domain): … (BR-T-03)`.
- End each phase by running its gate, updating LIMITATIONS.md, adding an entry to the GenAI log ([§ 6](#6-genai-log)), and committing `chore(phase-N): gate passed`.
- **Open issues:** when a phase touches an open issue in LIMITATIONS.md, apply its proposed fix. Update the specs first, then write the test, then the code. Then mark the issue `Resolved (phase N)`.

## 4. Phases

| # | Phase | Specs to read | Issues | Gate |
|---|---|---|---|---|
| 1 | **Scaffold:** solution, projects, build props, AppHost with Postgres, architecture tests | TR § 1–3, TR § 10 | — | `dotnet build -warnaserror` · `dotnet test` · AppHost starts |
| 2 | **Domain:** entities, value objects, `Result`/`Error` | business-rules.md · TR-24 to TR-26, TR-30 and TR-31 | L-01 | Domain tests green; coverage meets TR-76 |
| 3 | **Application:** ports, services, merge-patch, filter parser | TR-21, TR-25, TR-56, TR-58 · api-conventions § Filtering | L-01 | Application tests green; coverage meets TR-76 |
| 4 | **Infrastructure:** migrations, repositories, hashing, JWT, seeder | TR § 4, TR § 5, TR-83 and the seed data table | L-02 | Infrastructure tests green (Docker) |
| 5 | **API:** controllers, versioning, errors, auth, ETags, OpenAPI and Scalar, contract tests | OpenAPI files · api-conventions · TR § 5–6 · testing § 1 | L-01, L-03, L-04, L-06, L-07, L-09 | `dotnet test --filter "Category!=E2E"` · Redocly lint · every endpoint works in `/scalar` |
| 6 | **Frontend:** Angular app, design system, auth and task features | TR § 7 · design.md · user-story.md | L-01 | `npm run lint` · `npm test` · `npm run build` · manual pass of every AC with an empty console |
| 7 | **End-to-end tests** | testing § 2 | — | `dotnet test tests/Tasked.E2E.Tests`, green twice in a row |

**Done when** every gate passes from a clean clone, every BR, CT, E2E, and AC ID has a test, CT-03 reports 100%, and the README matches reality.

## 5. Stop and ask

Stop and ask the developer when:
- specs conflict and the precedence in § 1 doesn't settle it
- a requirement turns out to be impossible
- a new package seems necessary
- a gate can only pass by weakening a test or rule
- an action would delete data, rewrite git history, push, or touch anything outside this repository

When you ask, quote the conflicting text, give the options, and recommend one.

## 6. GenAI log

After each phase, append to `docs/genai-log.md`. This is the raw material for the GenAI write-up (L-05).

```markdown
## Phase N: <name>
- **Instruction:** <what started the phase>
- **Generated:** <summary; 1–2 representative files>
- **Validated by:** <tests, gates, manual checks>
- **Corrected:** <what was wrong at first, how it was caught, how it was fixed>
- **Edge cases:** <auth, validation, and other edge cases handled>
```
