import { HttpBackend, HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** The only api-version this client speaks (TR-53). */
export const API_VERSION = '2026-12-01';

export interface RuntimeConfig {
  apiBaseUrl: string;
}

/** The API base URL from `config.json`, written at start-up from the Aspire environment (TR-F08). */
@Injectable({ providedIn: 'root' })
export class ApiConfig {
  // HttpBackend skips the interceptors: config.json is not an API call.
  readonly #http = new HttpClient(inject(HttpBackend));
  readonly #baseUrl = signal('');

  readonly baseUrl = this.#baseUrl.asReadonly();

  async load(): Promise<void> {
    this.use(await firstValueFrom(this.#http.get<RuntimeConfig>('/config.json')));
  }

  use(config: RuntimeConfig): void {
    this.#baseUrl.set(config.apiBaseUrl.replace(/\/+$/, ''));
  }

  url(path: string): string {
    return `${this.#baseUrl()}${path}`;
  }

  isApiRequest(url: string): boolean {
    const base = this.#baseUrl();
    return base.length > 0 && url.startsWith(base);
  }
}
