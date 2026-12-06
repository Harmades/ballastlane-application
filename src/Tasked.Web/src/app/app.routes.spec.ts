import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { TOKEN_STORAGE_KEY } from './core/auth/auth.store';
import { fakeJwt } from './core/auth/jwt.testing';

/** TR-F09: `''` → `/tasks`, which the guards turn into `/login` for a guest. */
describe('app routes (TR-F09)', () => {
  // The first import of a lazy chunk is transformed on demand and can outlast a test's timeout;
  // load them once up front so each test measures the routing only.
  beforeAll(async () => {
    await Promise.all([
      import('./features/auth/auth.routes'),
      import('./features/auth/pages/login.page'),
      import('./core/layout/app-shell.component'),
      import('./core/layout/not-found.page'),
      import('./features/tasks/tasks.routes'),
      import('./features/tasks/pages/task-list.page'),
    ]);
  }, 60_000);

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
  });

  afterEach(() => sessionStorage.clear());

  it('a guest opening the root URL lands on sign in', async () => {
    await RouterTestingHarness.create('/');
    expect(TestBed.inject(Router).url).toBe('/login?returnUrl=%2Ftasks');
  });

  it('a signed-in user opening the root URL lands on the task list', async () => {
    sessionStorage.setItem(
      TOKEN_STORAGE_KEY,
      fakeJwt({ exp: Math.floor(Date.now() / 1000) + 3600 }),
    );
    await RouterTestingHarness.create('/');
    expect(TestBed.inject(Router).url).toBe('/tasks');
  });

  it('an unknown URL shows not found', async () => {
    const harness = await RouterTestingHarness.create('/nope');
    expect(harness.routeNativeElement?.textContent).toContain('Page not found');
  });
});
