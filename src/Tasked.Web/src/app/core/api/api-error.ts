import { HttpErrorResponse } from '@angular/common/http';

export const GENERIC_ERROR_MESSAGE = 'Something went wrong. Please try again.';

/** Every non-2xx response, normalised (TR-F10): ProblemDetails or an OAuth error body. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
    readonly fieldErrors: Readonly<Record<string, readonly string[]>>,
    readonly traceId?: string,
  ) {
    super(message);
    this.name = 'ApiError';
  }

  static from(response: HttpErrorResponse): ApiError {
    if (response.status === 0) {
      return new ApiError(
        0,
        'NetworkError',
        "Couldn't reach the server. Check your connection and try again.",
        {},
      );
    }

    const body: unknown = response.error;
    const record =
      typeof body === 'object' && body !== null ? (body as Record<string, unknown>) : {};
    const text = (key: string) =>
      typeof record[key] === 'string' ? (record[key] as string) : undefined;

    const code =
      text('code') ??
      text('error') ??
      response.headers?.get('x-error-code') ??
      `Http${response.status}`;
    const message = text('detail') ?? text('error_description') ?? GENERIC_ERROR_MESSAGE;
    const errors = record['errors'];
    const fieldErrors =
      typeof errors === 'object' && errors !== null ? (errors as Record<string, string[]>) : {};
    return new ApiError(response.status, code, message, fieldErrors, text('traceId'));
  }
}
