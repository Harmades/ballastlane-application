import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from './auth.store';

/** Signed-in only (AC-06): otherwise to /login, remembering where the user was going. */
export const authGuard: CanActivateFn = (_route, state) =>
  inject(AuthStore).hasValidToken() ||
  inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });

/** Guests only: a signed-in user has no business on /login or /register. */
export const guestGuard: CanActivateFn = () =>
  !inject(AuthStore).hasValidToken() || inject(Router).createUrlTree(['/tasks']);
