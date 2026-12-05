import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiConfig } from '../api/api-config';
import type { Registration, TokenResponse, User } from '../api/api-types';

/** The Identity API: register, sign in (OAuth password grant, TR-40) and the current profile. */
@Injectable({ providedIn: 'root' })
export class AuthApi {
  readonly #http = inject(HttpClient);
  readonly #config = inject(ApiConfig);

  register(registration: Registration): Observable<User> {
    return this.#http.post<User>(this.#config.url('/users'), registration);
  }

  token(email: string, password: string): Observable<TokenResponse> {
    const body = new URLSearchParams({
      grant_type: 'password',
      username: email,
      password,
    }).toString();
    return this.#http.post<TokenResponse>(this.#config.url('/auth/token'), body, {
      headers: new HttpHeaders({ 'Content-Type': 'application/x-www-form-urlencoded' }),
    });
  }

  me(): Observable<User> {
    return this.#http.get<User>(this.#config.url('/users/me'));
  }
}
