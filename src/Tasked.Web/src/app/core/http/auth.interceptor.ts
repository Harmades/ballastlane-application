import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { ApiConfig } from '../api/api-config';
import { AuthStore } from '../auth/auth.store';

export const isTokenEndpoint = (url: string) => url.split('?')[0]?.endsWith('/auth/token') ?? false;

/** Adds the bearer token to API calls, except the token endpoint itself. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthStore).token();
  if (
    token === null ||
    !inject(ApiConfig).isApiRequest(request.url) ||
    isTokenEndpoint(request.url)
  ) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
