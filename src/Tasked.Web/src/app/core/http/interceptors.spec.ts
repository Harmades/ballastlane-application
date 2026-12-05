import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiConfig, API_VERSION } from '../api/api-config';
import { ApiError } from '../api/api-error';
import { AuthStore } from '../auth/auth.store';
import { fakeJwt } from '../auth/jwt.testing';
import { apiVersionInterceptor } from './api-version.interceptor';
import { authInterceptor } from './auth.interceptor';
import { errorInterceptor } from './error.interceptor';
import { timeZoneInterceptor } from './time-zone.interceptor';

describe('HTTP interceptors (TR-F10)', () => {
  const api = 'https://api.test';
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthStore;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(
          withInterceptors([
            apiVersionInterceptor,
            timeZoneInterceptor,
            authInterceptor,
            errorInterceptor,
          ]),
        ),
        provideHttpClientTesting(),
      ],
    });
    TestBed.inject(ApiConfig).use({ apiBaseUrl: api });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthStore);
  });

  afterEach(() => backend.verify());

  it('adds api-version to API calls only', () => {
    http.get(`${api}/tasks`).subscribe();
    http.get('/config.json').subscribe();

    expect(
      backend
        .expectOne(`${api}/tasks?api-version=${API_VERSION}`)
        .request.params.get('api-version'),
    ).toBe(API_VERSION);
    expect(backend.expectOne('/config.json').request.params.has('api-version')).toBe(false);
  });

  it('keeps an api-version already present in a nextLink', () => {
    http.get(`${api}/tasks?api-version=${API_VERSION}&skip=20`).subscribe();

    const request = backend.expectOne((r) => r.url.startsWith(`${api}/tasks`));
    expect(request.request.urlWithParams).toBe(`${api}/tasks?api-version=${API_VERSION}&skip=20`);
  });

  it('L-01 sends the browser time zone on writes', () => {
    http.post(`${api}/tasks`, {}).subscribe();
    http.get(`${api}/tasks`).subscribe();

    const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    expect(backend.expectOne((r) => r.method === 'POST').request.headers.get('x-timezone')).toBe(
      zone,
    );
    expect(backend.expectOne((r) => r.method === 'GET').request.headers.has('x-timezone')).toBe(
      false,
    );
  });

  it('adds the bearer token, except on the token endpoint', () => {
    auth.useToken(fakeJwt({ exp: Date.now() / 1000 + 600 }));

    http.get(`${api}/tasks`).subscribe();
    http.post(`${api}/auth/token`, '').subscribe();

    expect(
      backend.expectOne((r) => r.url.endsWith('/tasks')).request.headers.get('Authorization'),
    ).toMatch(/^Bearer /);
    expect(
      backend.expectOne((r) => r.url.endsWith('/auth/token')).request.headers.has('Authorization'),
    ).toBe(false);
  });

  it('turns errors into ApiError', async () => {
    const result = firstValueFrom(http.get(`${api}/tasks/1`));
    backend
      .expectOne((r) => r.url.endsWith('/tasks/1'))
      .flush(
        { code: 'TaskNotFound', status: 404, title: 'Not Found', type: 'about:blank' },
        { status: 404, statusText: 'Not Found' },
      );

    await expect(result).rejects.toMatchObject({ code: 'TaskNotFound', status: 404 });
    await expect(result).rejects.toBeInstanceOf(ApiError);
  });

  it('AC-07 a 401 signs out and redirects to login with a returnUrl', async () => {
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    auth.useToken(fakeJwt({ exp: Date.now() / 1000 + 600 }));

    const result = firstValueFrom(http.get(`${api}/tasks`));
    backend
      .expectOne((r) => r.url.endsWith('/tasks'))
      .flush({ code: 'Unauthenticated' }, { status: 401, statusText: 'Unauthorized' });

    await expect(result).rejects.toMatchObject({ status: 401 });
    expect(auth.isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { returnUrl: '/' } });
  });

  it('does not redirect on a failed sign-in', async () => {
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate');

    const result = firstValueFrom(http.post(`${api}/auth/token`, ''));
    backend
      .expectOne((r) => r.url.endsWith('/auth/token'))
      .flush({ error: 'invalid_grant' }, { status: 401, statusText: 'Unauthorized' });

    await expect(result).rejects.toMatchObject({ code: 'invalid_grant' });
    expect(navigate).not.toHaveBeenCalled();
  });
});
