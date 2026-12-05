import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { ApiConfig } from '../api/api-config';

/** L-01: writes carry the browser's IANA time zone, which defines "today" for due-date rules (BR-T-07). */
export const timeZoneInterceptor: HttpInterceptorFn = (request, next) => {
  if (!inject(ApiConfig).isApiRequest(request.url) || !['POST', 'PATCH'].includes(request.method)) {
    return next(request);
  }

  const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
  return next(request.clone({ setHeaders: { 'x-timezone': zone } }));
};
