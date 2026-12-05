import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { LucideLoaderCircle } from '@lucide/angular';

/** design.md § 2 Feedback: spinner. */
@Component({
  selector: 'tk-spinner',
  imports: [LucideLoaderCircle],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'status', 'aria-label': 'Loading', class: 'inline-flex text-fg-subtle' },
  template: `<svg
    lucideLoaderCircle
    [size]="size()"
    [strokeWidth]="1.75"
    class="animate-spin"
    aria-hidden="true"
  ></svg>`,
})
export class TkSpinner {
  readonly size = input<16 | 20>(16);
}

/** design.md § 2 Feedback: skeleton block; size it with classes on the host. */
@Component({
  selector: 'tk-skeleton',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'block rounded-md bg-surface-muted motion-safe:animate-pulse',
    'aria-hidden': 'true',
  },
  template: '',
})
export class TkSkeleton {}

/** design.md § 2 Feedback: empty state. Project the icon with `[tk-empty-icon]` and the action with `[tk-empty-action]`. */
@Component({
  selector: 'tk-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col items-center px-4 py-12 text-center' },
  template: `
    <div class="mb-3 text-fg-subtle"><ng-content select="[tk-empty-icon]" /></div>
    <p class="text-base font-medium text-fg">{{ title() }}</p>
    @if (text()) {
      <p class="mt-1 text-sm text-fg-muted">{{ text() }}</p>
    }
    <div class="mt-4 empty:hidden"><ng-content select="[tk-empty-action]" /></div>
  `,
})
export class TkEmptyState {
  readonly title = input.required<string>();
  readonly text = input<string | null>(null);
}
