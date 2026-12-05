import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiError, GENERIC_ERROR_MESSAGE } from '../../../core/api/api-error';
import { AuthStore } from '../../../core/auth/auth.store';
import { TkBanner } from '../../../shared/ui/banner';
import { TkButton } from '../../../shared/ui/button';
import { TkControl } from '../../../shared/ui/control';
import { TkField } from '../../../shared/ui/field';
import { errorMessage } from '../../../shared/utils/forms';
import { AuthLayout } from './auth-layout.component';

/** Where to go after signing in: only same-app paths, never another origin. */
export function safeReturnUrl(returnUrl: string | undefined): string {
  return returnUrl?.startsWith('/') && !returnUrl.startsWith('//') ? returnUrl : '/tasks';
}

/** Sign in (AC-04, AC-05, design.md § 4). */
@Component({
  selector: 'tk-login-page',
  imports: [ReactiveFormsModule, RouterLink, AuthLayout, TkBanner, TkButton, TkControl, TkField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <tk-auth-layout heading="Sign in">
      @if (failure(); as message) {
        <tk-banner class="mb-5" tone="danger" [title]="message" />
      }
      <form [formGroup]="form" novalidate class="flex flex-col gap-5" (ngSubmit)="submit()">
        <tk-field label="Email" required [error]="errorFor('email')">
          <input tk-input type="email" formControlName="email" autocomplete="username" />
        </tk-field>
        <tk-field label="Password" required [error]="errorFor('password')">
          <input
            tk-input
            type="password"
            formControlName="password"
            autocomplete="current-password"
          />
        </tk-field>
        <button
          tk-button
          variant="primary"
          type="submit"
          fullWidth
          [loading]="busy()"
          [disabled]="busy()"
        >
          Sign in
        </button>
      </form>
      <span tk-auth-footer
        >New here?
        <a routerLink="/register" class="font-medium text-accent hover:underline"
          >Create an account</a
        ></span
      >
    </tk-auth-layout>
  `,
})
export class LoginPage {
  /** Bound from the query string (withComponentInputBinding). */
  readonly returnUrl = input<string>();

  readonly #auth = inject(AuthStore);
  readonly #router = inject(Router);
  readonly #host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly form = new FormGroup({
    email: new FormControl('', { nonNullable: true, validators: Validators.required }),
    password: new FormControl('', { nonNullable: true, validators: Validators.required }),
  });
  readonly #events = toSignal(this.form.events);
  readonly #submitted = signal(false);
  protected readonly busy = signal(false);
  protected readonly failure = signal<string | null>(null);

  protected errorFor(name: 'email' | 'password'): string | null {
    this.#events();
    return errorMessage(this.form.controls[name], this.#submitted());
  }

  protected async submit(): Promise<void> {
    this.#submitted.set(true);
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy()) {
      this.#host.nativeElement.querySelector<HTMLElement>('input.ng-invalid')?.focus();
      return;
    }

    this.busy.set(true);
    this.failure.set(null);
    try {
      const { email, password } = this.form.getRawValue();
      await this.#auth.signIn(email.trim(), password);
      await this.#router.navigateByUrl(safeReturnUrl(this.returnUrl()));
    } catch (error) {
      this.failure.set(LoginPage.messageFor(error));
    } finally {
      this.busy.set(false);
    }
  }

  private static messageFor(error: unknown): string {
    if (!(error instanceof ApiError)) {
      return GENERIC_ERROR_MESSAGE;
    }
    if (error.code === 'invalid_grant') {
      return 'Invalid email or password'; // BR-U-07: never says which one
    }
    if (error.status === 429) {
      return 'Too many sign-in attempts. Please wait a minute and try again.';
    }
    return error.status === 0 ? error.message : GENERIC_ERROR_MESSAGE;
  }
}
