import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiConfig } from '../api/api-config';
import { AuthStore, TOKEN_STORAGE_KEY } from './auth.store';
import { fakeJwt } from './jwt.testing';

describe('AuthStore (TR-F13)', () => {
  const api = 'https://api.test';
  const valid = () => fakeJwt({ exp: Math.floor(Date.now() / 1000) + 3600 });

  function create(): { store: AuthStore; backend: HttpTestingController } {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    TestBed.inject(ApiConfig).use({ apiBaseUrl: api });
    return { store: TestBed.inject(AuthStore), backend: TestBed.inject(HttpTestingController) };
  }

  beforeEach(() => sessionStorage.clear());

  it('restores an unexpired token from sessionStorage, never localStorage', () => {
    const token = valid();
    sessionStorage.setItem(TOKEN_STORAGE_KEY, token);

    const { store } = create();

    expect(store.token()).toBe(token);
    expect(store.isAuthenticated()).toBe(true);
    expect(localStorage.getItem(TOKEN_STORAGE_KEY)).toBeNull();
  });

  it('discards an expired token on start-up', () => {
    sessionStorage.setItem(TOKEN_STORAGE_KEY, fakeJwt({ exp: Math.floor(Date.now() / 1000) - 10 }));

    const { store } = create();

    expect(store.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem(TOKEN_STORAGE_KEY)).toBeNull();
  });

  it('AC-04 signs in with the password grant and loads the profile', async () => {
    const { store, backend } = create();
    const token = valid();

    const signingIn = store.signIn('maya@example.com', 'Sunrise2026');
    const tokenRequest = backend.expectOne(`${api}/auth/token`);
    expect(tokenRequest.request.body).toBe(
      'grant_type=password&username=maya%40example.com&password=Sunrise2026',
    );
    tokenRequest.flush({ access_token: token, token_type: 'Bearer', expires_in: 3600 });
    await Promise.resolve();
    backend.expectOne(`${api}/users/me`).flush({
      id: 'u1',
      email: 'maya@example.com',
      displayName: 'Maya',
      createdAt: '2026-12-01T00:00:00Z',
    });
    await signingIn;

    expect(store.token()).toBe(token);
    expect(sessionStorage.getItem(TOKEN_STORAGE_KEY)).toBe(token);
    expect(store.user()?.displayName).toBe('Maya');
  });

  it('signOut clears the token and the user', () => {
    sessionStorage.setItem(TOKEN_STORAGE_KEY, valid());
    const { store } = create();

    store.signOut();

    expect(store.isAuthenticated()).toBe(false);
    expect(store.user()).toBeNull();
    expect(sessionStorage.getItem(TOKEN_STORAGE_KEY)).toBeNull();
  });

  it('hasValidToken turns false once the token expires', () => {
    vi.useFakeTimers();
    try {
      const { store } = create();
      store.useToken(fakeJwt({ exp: Math.floor(Date.now() / 1000) + 60 }));
      expect(store.hasValidToken()).toBe(true);

      vi.advanceTimersByTime(61_000);

      expect(store.hasValidToken()).toBe(false);
    } finally {
      vi.useRealTimers();
    }
  });
});
