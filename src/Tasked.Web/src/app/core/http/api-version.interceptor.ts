import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { API_VERSION, ApiConfig } from '../api/api-config';

/** Adds `api-version` to API calls (TR-53), unless the URL already has it (a nextLink). */
export const apiVersionInterceptor: HttpInterceptorFn = (request, next) => {
  if (
    !inject(ApiConfig).isApiRequest(request.url) ||
    request.url.includes('api-version=') ||
    request.params.has('api-version')
  ) {
    return next(request);
  }

  return next(request.clone({ setParams: { 'api-version': API_VERSION } }));
};
