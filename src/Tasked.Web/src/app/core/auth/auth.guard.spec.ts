import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { authGuard, guestGuard } from './auth.guard';
import { AuthStore } from './auth.store';
import { fakeJwt } from './jwt.testing';

describe('auth guards (TR-F09)', () => {
  const route = {} as ActivatedRouteSnapshot;
  const state = (url: string) => ({ url }) as RouterStateSnapshot;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient()] });
  });

  it('AC-06 sends signed-out visitors to login with a returnUrl', () => {
    const result = TestBed.runInInjectionContext(() =>
      authGuard(route, state('/tasks?status=completed')),
    );

    expect(result).toBeInstanceOf(UrlTree);
    expect((result as UrlTree).toString()).toBe('/login?returnUrl=%2Ftasks%3Fstatus%3Dcompleted');
  });

  it('lets signed-in users through', () => {
    TestBed.inject(AuthStore).useToken(fakeJwt({ exp: Date.now() / 1000 + 600 }));

    expect(TestBed.runInInjectionContext(() => authGuard(route, state('/tasks')))).toBe(true);
  });

  it('sends signed-in users away from the guest pages', () => {
    TestBed.inject(AuthStore).useToken(fakeJwt({ exp: Date.now() / 1000 + 600 }));

    const result = TestBed.runInInjectionContext(() => guestGuard(route, state('/login')));

    expect((result as UrlTree).toString()).toBe('/tasks');
  });
});
