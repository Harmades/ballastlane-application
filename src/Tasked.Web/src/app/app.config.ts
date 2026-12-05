import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { ApiConfig } from './core/api/api-config';
import { AuthStore } from './core/auth/auth.store';
import { apiVersionInterceptor } from './core/http/api-version.interceptor';
import { authInterceptor } from './core/http/auth.interceptor';
import { errorInterceptor } from './core/http/error.interceptor';
import { timeZoneInterceptor } from './core/http/time-zone.interceptor';

/** TR-F08: the API base URL, then the signed-in user (if a stored token survived), before the first route. */
async function initialise(): Promise<void> {
  // Inject before the first await: the injection context ends there.
  const config = inject(ApiConfig);
  const auth = inject(AuthStore);
  await config.load();
  if (auth.hasValidToken()) {
    try {
      await auth.loadUser();
    } catch {
      // A rejected token was already cleared by the error interceptor; the guards take it from here.
    }
  }
}

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideRouter(routes, withComponentInputBinding()),
    // TR-F10: this order.
    provideHttpClient(
      withFetch(),
      withInterceptors([
        apiVersionInterceptor,
        timeZoneInterceptor,
        authInterceptor,
        errorInterceptor,
      ]),
    ),
    provideAppInitializer(initialise),
  ],
};
