import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { LucideCircleCheck, LucideCircleExclamationPoint, LucideX } from '@lucide/angular';
import { TkIconButton } from '../../shared/ui/button';
import { ToastService } from '../notifications/toast.service';

/**
 * Renders the toasts (design.md § 2 Toast). Screen readers hear them through ToastService's LiveAnnouncer,
 * so this region is not itself live (it would announce twice).
 */
@Component({
  selector: 'tk-toast-host',
  imports: [TkIconButton, LucideCircleCheck, LucideCircleExclamationPoint, LucideX],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class:
      'pointer-events-none fixed inset-x-4 bottom-4 z-50 flex flex-col items-center gap-2 sm:inset-x-auto sm:right-4 sm:items-end',
  },
  template: `
    @for (toast of toasts.toasts(); track toast.id) {
      <div
        class="pointer-events-auto flex w-full max-w-sm items-start gap-3 rounded-lg border border-border bg-surface p-3 shadow-overlay"
      >
        @if (toast.tone === 'success') {
          <svg
            lucideCircleCheck
            [size]="20"
            [strokeWidth]="1.75"
            class="mt-0.5 shrink-0 text-success"
            aria-hidden="true"
          ></svg>
        } @else {
          <svg
            lucideCircleAlert
            [size]="20"
            [strokeWidth]="1.75"
            class="mt-0.5 shrink-0 text-danger"
            aria-hidden="true"
          ></svg>
        }
        <div class="min-w-0 flex-1 pt-0.5 text-sm text-fg">
          <p>{{ toast.message }}</p>
          @if (toast.reference) {
            <p class="mt-1 text-xs break-all text-fg-subtle">Reference: {{ toast.reference }}</p>
          }
        </div>
        <button
          tk-icon-button
          size="sm"
          type="button"
          aria-label="Dismiss"
          (click)="toasts.dismiss(toast.id)"
        >
          <svg lucideX [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
        </button>
      </div>
    }
  `,
})
export class ToastHost {
  protected readonly toasts = inject(ToastService);
}
