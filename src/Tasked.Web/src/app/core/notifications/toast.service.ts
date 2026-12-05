import { LiveAnnouncer } from '@angular/cdk/a11y';
import { Injectable, inject, signal } from '@angular/core';

export type ToastTone = 'success' | 'error';

export interface Toast {
  readonly id: number;
  readonly tone: ToastTone;
  readonly message: string;
  readonly reference?: string;
}

const MAX_TOASTS = 3;
const SUCCESS_TIMEOUT_MS = 4000;

/** Confirmation of completed actions and unexpected errors (design.md § 2 Toast). Never validation errors. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly #announcer = inject(LiveAnnouncer);
  readonly #toasts = signal<readonly Toast[]>([]);
  #nextId = 1;

  readonly toasts = this.#toasts.asReadonly();

  success(message: string): void {
    const toast = this.#push({ tone: 'success', message });
    void this.#announcer.announce(message, 'polite');
    setTimeout(() => this.dismiss(toast.id), SUCCESS_TIMEOUT_MS);
  }

  /** Stays until closed; `reference` is the traceId to quote to support. */
  error(message: string, reference?: string): void {
    this.#push({ tone: 'error', message, reference });
    void this.#announcer.announce(message, 'assertive');
  }

  dismiss(id: number): void {
    this.#toasts.update((toasts) => toasts.filter((toast) => toast.id !== id));
  }

  #push(toast: Omit<Toast, 'id'>): Toast {
    const created = { ...toast, id: this.#nextId++ };
    this.#toasts.update((toasts) => [...toasts, created].slice(-MAX_TOASTS));
    return created;
  }
}
