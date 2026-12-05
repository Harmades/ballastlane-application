import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { ApiError } from '../api/api-error';
import { AuthStore } from '../auth/auth.store';
import { isTokenEndpoint } from './auth.interceptor';

/** Every failure becomes an ApiError; a 401 outside sign-in ends the session (AC-07, TR-F10). */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthStore);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) {
        return throwError(() => error);
      }

      if (error.status === 401 && !isTokenEndpoint(request.url)) {
        auth.signOut();
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      }

      return throwError(() => ApiError.from(error));
    }),
  );
};
