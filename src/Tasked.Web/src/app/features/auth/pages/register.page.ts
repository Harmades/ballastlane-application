import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiError, GENERIC_ERROR_MESSAGE } from '../../../core/api/api-error';
import { AuthStore } from '../../../core/auth/auth.store';
import { TkBanner } from '../../../shared/ui/banner';
import { TkButton } from '../../../shared/ui/button';
import { TkControl } from '../../../shared/ui/control';
import { TkField } from '../../../shared/ui/field';
import { applyServerErrors, errorMessage } from '../../../shared/utils/forms';
import { AuthLayout } from './auth-layout.component';

type Field = 'displayName' | 'email' | 'password';

// Client checks mirror BR-U-01, BR-U-03 and BR-U-04; the API stays authoritative.
const EMAIL_SHAPE = /^[^\s@]+@[^\s@]+$/;

function displayNameRule(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value.trim();
  if (value === '') {
    return { message: 'Display name is required.' };
  }
  return value.length > 100 ? { message: 'Display name must be at most 100 characters.' } : null;
}

function emailRule(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value.trim();
  if (value === '') {
    return { message: 'Email is required.' };
  }
  if (value.length > 254 || !EMAIL_SHAPE.test(value)) {
    return { message: 'Enter a valid email address.' };
  }
  return null;
}

function passwordRule(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value;
  if (value.length < 8 || value.length > 128) {
    return { message: 'Password must be 8 to 128 characters.' };
  }
  if (!/\p{L}/u.test(value)) {
    return { message: 'Password must contain at least one letter.' };
  }
  return /\p{Nd}/u.test(value) ? null : { message: 'Password must contain at least one digit.' };
}

/** Create account, then sign in automatically (AC-01..03, design.md § 4). */
@Component({
  selector: 'tk-register-page',
  imports: [ReactiveFormsModule, RouterLink, AuthLayout, TkBanner, TkButton, TkControl, TkField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <tk-auth-layout heading="Create account">
      @if (failure(); as message) {
        <tk-banner class="mb-5" tone="danger" [title]="message" />
      }
      <form [formGroup]="form" novalidate class="flex flex-col gap-5" (ngSubmit)="submit()">
        <tk-field label="Display name" required [error]="errorFor('displayName')">
          <input tk-input type="text" formControlName="displayName" autocomplete="name" />
        </tk-field>
        <tk-field label="Email" required [error]="errorFor('email')">
          <input tk-input type="email" formControlName="email" autocomplete="email" />
        </tk-field>
        <tk-field
          label="Password"
          required
          hint="At least 8 characters, with a letter and a number"
          [error]="errorFor('password')"
        >
          <input tk-input type="password" formControlName="password" autocomplete="new-password" />
        </tk-field>
        <button
          tk-button
          variant="primary"
          type="submit"
          fullWidth
          [loading]="busy()"
          [disabled]="busy()"
        >
          Create account
        </button>
      </form>
      <span tk-auth-footer
        >Already have an account?
        <a routerLink="/login" class="font-medium text-accent hover:underline">Sign in</a></span
      >
    </tk-auth-layout>
  `,
})
export class RegisterPage {
  readonly #auth = inject(AuthStore);
  readonly #router = inject(Router);
  readonly #host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly form = new FormGroup({
    displayName: new FormControl('', { nonNullable: true, validators: displayNameRule }),
    email: new FormControl('', { nonNullable: true, validators: emailRule }),
    password: new FormControl('', { nonNullable: true, validators: passwordRule }),
  });
  readonly #events = toSignal(this.form.events);
  readonly #submitted = signal(false);
  protected readonly busy = signal(false);
  protected readonly failure = signal<string | null>(null);

  protected errorFor(name: Field): string | null {
    this.#events();
    return errorMessage(this.form.controls[name], this.#submitted());
  }

  protected async submit(): Promise<void> {
    this.#submitted.set(true);
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy()) {
      this.#focusFirstInvalid();
      return;
    }

    this.busy.set(true);
    this.failure.set(null);
    try {
      const { displayName, email, password } = this.form.getRawValue();
      await this.#auth.register({ displayName: displayName.trim(), email: email.trim(), password });
      await this.#router.navigateByUrl('/tasks');
    } catch (error) {
      this.#show(error);
    } finally {
      this.busy.set(false);
    }
  }

  #show(error: unknown): void {
    if (error instanceof ApiError && error.code === 'EmailAlreadyRegistered') {
      applyServerErrors(this.form, { email: ['This email is already registered'] }); // AC-02
    } else if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0) {
      const unmatched = applyServerErrors(this.form, error.fieldErrors); // AC-03
      this.failure.set(unmatched[0] ?? null);
    } else {
      this.failure.set(
        error instanceof ApiError && error.status === 0 ? error.message : GENERIC_ERROR_MESSAGE,
      );
      return;
    }
    this.#focusFirstInvalid();
  }

  #focusFirstInvalid(): void {
    const name = (['displayName', 'email', 'password'] as const).find(
      (n) => this.form.controls[n].invalid,
    );
    if (name) {
      this.#host.nativeElement.querySelector<HTMLElement>(`[formcontrolname="${name}"]`)?.focus();
    }
  }
}
