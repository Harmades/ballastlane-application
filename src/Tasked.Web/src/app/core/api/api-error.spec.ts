import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { ApiError } from './api-error';

describe('ApiError', () => {
  it('maps a ProblemDetails body', () => {
    const error = ApiError.from(
      new HttpErrorResponse({
        status: 400,
        error: {
          type: 'about:blank',
          title: 'Bad Request',
          status: 400,
          detail: 'The request contains invalid fields.',
          code: 'ValidationFailed',
          traceId: '4bf92f3577b34da6a3ce929d0e0e4736',
          errors: { title: ['Title is required.'] },
        },
      }),
    );

    expect(error).toBeInstanceOf(ApiError);
    expect(error.status).toBe(400);
    expect(error.code).toBe('ValidationFailed');
    expect(error.message).toBe('The request contains invalid fields.');
    expect(error.fieldErrors).toEqual({ title: ['Title is required.'] });
    expect(error.traceId).toBe('4bf92f3577b34da6a3ce929d0e0e4736');
  });

  it('maps an OAuth error body', () => {
    const error = ApiError.from(
      new HttpErrorResponse({
        status: 400,
        error: { error: 'invalid_grant', error_description: 'Invalid email or password.' },
      }),
    );

    expect(error.code).toBe('invalid_grant');
    expect(error.message).toBe('Invalid email or password.');
  });

  it('falls back to the x-error-code header and a generic message', () => {
    const error = ApiError.from(
      new HttpErrorResponse({
        status: 412,
        headers: new HttpHeaders({ 'x-error-code': 'PreconditionFailed' }),
      }),
    );

    expect(error.code).toBe('PreconditionFailed');
    expect(error.message).toBe('Something went wrong. Please try again.');
  });

  it('reports network failures', () => {
    expect(ApiError.from(new HttpErrorResponse({ status: 0 })).code).toBe('NetworkError');
  });
});
