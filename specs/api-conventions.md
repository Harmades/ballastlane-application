# API Conventions

Both APIs ([Tasks](api/tasks-api.openapi.yaml), [Identity](api/identity-api.openapi.yaml)) follow the [Azure REST API Guidelines](rest-guidelines.md). Anything not listed below follows the guidelines as written.

This document records only **what we changed**, plus project-specific details the guidelines leave open: the error body, the filter subset, and the headers.

---

## Deviations from the Azure guidelines

| Guideline | What we do instead | Why |
|---|---|---|
| Error body `{ "error": { code, message, target, details } }` plus an `x-ms-error-code` header | **RFC 9457 ProblemDetails** (`application/problem+json`) with a stable `code` extension member, plus an `x-error-code` header | ProblemDetails is the IETF standard and is built into ASP.NET Core (`AddProblemDetails`, `ValidationProblemDetails`). It gives the same machine-readable code as the Azure envelope, without a custom serializer. The `x-ms-` prefix is reserved for Microsoft. |
| Correlation headers `x-ms-client-request-id` and `x-ms-request-id` | **W3C Trace Context**: the `traceparent` and `tracestate` request headers. The trace ID is returned as `traceId` in every error body. | W3C Trace Context is the vendor-neutral standard that OpenTelemetry propagates end-to-end (browser → API → database). A second, custom correlation ID would duplicate it. |
| "Use PUT or PATCH to create resources (client-chosen ID)" | `POST /tasks` with a server-generated UUID v7 | Clients shouldn't have to invent IDs for a personal task list. The guidelines explicitly allow POST create returning `201` with `Location`. |
| "All methods idempotent, POST via `Repeatability-Request-ID`" | **Not implemented**; documented as future work | Out of proportion for the exercise. The frontend disables the submit button while a request is in flight to avoid double-posting. |
| PUT for full replacement | **No PUT**; PATCH only | PATCH covers every update use case. A smaller surface means fewer tests and fewer ambiguities. |
| camelCase JSON request and response | `POST /auth/token` takes a form-encoded request and returns `snake_case` (`access_token`, `expires_in`) | RFC 6749 mandates this shape. Following OAuth exactly keeps the endpoint compatible with standard OAuth clients. |
| Errors as the standard error body | The token endpoint returns OAuth errors (`{ "error": "invalid_grant", "error_description": "..." }`) | RFC 6749 §5.2. |
| Tenant/region host URL pattern | Plain host: `https://{host}/` | Not a multi-tenant cloud service. |
| Not applicable | Long-running operations, Bring Your Own Storage, polymorphic types, substring offsets, `select`/`expand`, and deprecation headers | Not needed by this domain. |

## Errors

Every error except those from the token endpoint is `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "detail": "The request contains invalid fields.",
  "instance": "/tasks",
  "code": "ValidationFailed",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736",
  "errors": {
    "title": ["Title is required."],
    "dueDate": ["Due date must be today or later."]
  }
}
```

- `code` is the stable error code from the [catalogue](business-rules.md#error-code-catalogue). Clients branch on `code`, never on `title` or `detail`.
- The response also carries the header `x-error-code: <code>`.
- `errors` is present only for `ValidationFailed`. Keys are camelCase JSON field names, matching the request.
- `traceId` is the 32-hex-character W3C trace ID of the request: the `trace-id` part of `traceparent`. It is always present, so a failure can be found in the logs and traces.
- A `500` response never includes exception details.

## Filtering (`filter`)

`GET /tasks` supports the guidelines' OData-style `filter` parameter, limited to the subset below. Anything outside it returns `400 InvalidQueryParameter`, with a `detail` that names the problem (guideline `collections-filter-unknown-operator`).

| Supported | Values |
|---|---|
| Fields | `status`, `dueDate`, `createdAt`, `updatedAt` |
| Comparison operators | `eq`, `ne`, `gt`, `ge`, `lt`, `le` (`status` allows only `eq` and `ne`) |
| Logical operators | `and`, `or`, `not` |
| Grouping | `( )` |
| Literals | Strings in single quotes, with `''` as an escaped quote (`'inProgress'`); dates unquoted, `YYYY-MM-DD` (`2026-12-24`); date-times unquoted, RFC 3339 UTC (`2026-12-01T00:00:00Z`) |
| Functions | None |
| Limits | At most 1024 characters and at most 10 comparisons |

- Operator precedence follows the guidelines: `( )` > `not` > `gt ge lt le` > `eq ne` > `and` > `or`.
- Field names and operators are case-sensitive.
- Expressions are parsed into a syntax tree and translated into **parameterised SQL** against an allow-list of columns. User input is never concatenated into SQL.

Examples:

```text
GET /tasks?api-version=2026-12-01&filter=status eq 'inProgress'
GET /tasks?api-version=2026-12-01&filter=status ne 'completed' and dueDate lt 2026-12-05
GET /tasks?api-version=2026-12-01&filter=(status eq 'notStarted' or status eq 'inProgress') and dueDate le 2026-12-31
```

The second example is the "overdue" view: tasks that aren't completed and whose due date is before today.

## Headers

| Header | Direction | Used on |
|---|---|---|
| `Authorization: Bearer <jwt>` | Request | All Task API calls and `GET /users/me` |
| `Content-Type: application/json` | Request | `POST /tasks`, `POST /users` |
| `Content-Type: application/merge-patch+json` | Request | `PATCH /tasks/{taskId}` |
| `Content-Type: application/x-www-form-urlencoded` | Request | `POST /auth/token` |
| `If-Match` | Request | `PATCH /tasks/{taskId}` (optional) |
| `If-None-Match` | Request | `GET /tasks/{taskId}` (optional) |
| `x-timezone` | Request | `POST /tasks`, `PATCH /tasks/{taskId}` (optional). The caller's IANA time zone, for example `America/New_York`; it defines "today" for due-date rules (BR-T-07, BR-T-08). Defaults to `UTC`. An unknown zone returns `400 InvalidTimeZone`. |
| `traceparent` | Request | Any call (optional). W3C Trace Context: `00-<trace-id>-<parent-id>-<flags>`. If it's absent, the server starts a new trace. |
| `tracestate` | Request | Any call (optional). W3C Trace Context vendor data, propagated unchanged. |
| `Location` | Response | `201` responses |
| `ETag` | Response | Single-task responses |
| `x-error-code` | Response | Every error response except the token endpoint's |
| `WWW-Authenticate: Bearer` | Response | `401` responses |
| `Cache-Control: no-store` | Response | `POST /auth/token` (RFC 6749 §5.1) |

Unknown request headers, including tracing headers the service doesn't use, are ignored and never rejected (guideline `telemetry-allow-unrecognized-headers`).
