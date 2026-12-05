# Tasked.Web

The Angular front end of Tasked. Start it with the rest of the stack from the repository root (`aspire run`);
see the [root README](../../README.md). Architecture: [technical-requirements.md § 7](../../specs/technical-requirements.md#7-frontend-angular).
Design system: [design.md](../../specs/design.md).

| Script | What it does |
|---|---|
| `npm run api:types` | Regenerates the API types from `specs/api/*.yaml` (runs before `start`, `build`, `test` and `lint`) |
| `npm start` | Writes `public/config.json` from the Aspire environment, then serves on `$PORT` |
| `npm test` | Unit tests (Vitest) |
| `npm run lint` | ESLint (zero warnings) and Prettier |
| `npm run build` | Production build |
