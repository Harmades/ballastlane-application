/**
 * Names for the generated contract types (TR-F07). Nothing here is hand-written: every type is derived from
 * `*.schema.d.ts`, which `npm run api:types` generates from specs/api/*.yaml.
 *
 * L-09: the contracts list readOnly fields (and the writeOnly password) as required, so request and response
 * shapes are derived with Pick/Omit instead of being used as-is.
 *
 * CT-06: `prebuild`, `pretest` and `prelint` regenerate the schemas first, so a contract change that breaks the UI
 * fails `npm run build` (and the tests and lint) at compile time.
 */
import type { components as IdentityComponents } from './identity.schema';
import type { components as TasksComponents } from './tasks.schema';

type TaskSchemas = TasksComponents['schemas'];
type IdentitySchemas = IdentityComponents['schemas'];

export type Task = TaskSchemas['Task'];
export type TaskStatus = TaskSchemas['TaskStatus'];
export type PagedTasks = TaskSchemas['PagedTasks'];
export type TaskPatch = TaskSchemas['TaskPatch'];
/** The create request: the writable fields of Task. */
export type TaskDraft = Pick<Task, 'title' | 'description' | 'status' | 'dueDate'>;
export type ProblemDetails = TaskSchemas['ProblemDetails'];

/** A user as returned by the API (the write-only password never is). */
export type User = Omit<IdentitySchemas['User'], 'password'>;
/** The registration request: the writable fields of User. */
export type Registration = Pick<IdentitySchemas['User'], 'email' | 'displayName' | 'password'>;
export type TokenResponse = IdentitySchemas['TokenResponse'];
export type OAuthError = IdentitySchemas['OAuthError'];
