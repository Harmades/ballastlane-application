import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { Registration, User } from '../api/api-types';
import { AuthApi } from './auth.api';
import { tokenExpiry } from './jwt';

export const TOKEN_STORAGE_KEY = 'tasked.token';

/**
 * The signed-in session (TR-F05, TR-F13). The token is mirrored to sessionStorage (never localStorage) and
 * dropped once expired; the API stays the judge of validity.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  readonly #api = inject(AuthApi);
  readonly #token = signal<string | null>(restoreToken());
  readonly #user = signal<User | null>(null);

  readonly token = this.#token.asReadonly();
  readonly user = this.#user.asReadonly();
  readonly isAuthenticated = computed(() => this.#token() !== null);

  /** False once the token's `exp` has passed, even before the API says so. */
  hasValidToken(): boolean {
    const token = this.#token();
    if (token === null) {
      return false;
    }

    const expiry = tokenExpiry(token);
    if (expiry === null || expiry <= Date.now()) {
      this.signOut();
      return false;
    }

    return true;
  }

  async signIn(email: string, password: string): Promise<void> {
    const response = await firstValueFrom(this.#api.token(email, password));
    this.useToken(response.access_token);
    await this.loadUser();
  }

  /** Creates the account, then signs in with it (design.md § 4). */
  async register(registration: Registration): Promise<void> {
    await firstValueFrom(this.#api.register(registration));
    await this.signIn(registration.email, registration.password);
  }

  async loadUser(): Promise<void> {
    if (this.#token() !== null && this.#user() === null) {
      this.#user.set(await firstValueFrom(this.#api.me()));
    }
  }

  useToken(token: string): void {
    sessionStorage.setItem(TOKEN_STORAGE_KEY, token);
    this.#user.set(null);
    this.#token.set(token);
  }

  signOut(): void {
    sessionStorage.removeItem(TOKEN_STORAGE_KEY);
    this.#token.set(null);
    this.#user.set(null);
  }
}

/** The stored token, unless it is missing, malformed or expired (TR-F13). */
function restoreToken(): string | null {
  const token = sessionStorage.getItem(TOKEN_STORAGE_KEY);
  const expiry = token === null ? null : tokenExpiry(token);
  if (token === null || expiry === null || expiry <= Date.now()) {
    sessionStorage.removeItem(TOKEN_STORAGE_KEY);
    return null;
  }

  return token;
}
