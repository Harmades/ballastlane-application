import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  booleanAttribute,
  computed,
  inject,
  input,
} from '@angular/core';
import { LucideLoaderCircle } from '@lucide/angular';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'danger';
export type ButtonSize = 'sm' | 'md';

const BASE =
  'inline-flex items-center justify-center gap-2 rounded-md font-medium text-sm transition-colors duration-[120ms] ease-(--ease-standard) disabled:opacity-50 disabled:cursor-not-allowed aria-busy:cursor-progress';

const VARIANTS: Record<ButtonVariant, string> = {
  primary: 'bg-accent text-on-accent hover:bg-accent-hover active:bg-accent-active',
  secondary:
    'bg-surface text-fg border border-border-strong hover:bg-surface-muted active:bg-border',
  ghost: 'text-fg-muted hover:bg-surface-muted hover:text-fg active:bg-border',
  danger: 'bg-danger text-on-accent hover:bg-danger-hover',
};

const SIZES: Record<ButtonSize, string> = {
  sm: 'h-8 px-3 pointer-coarse:h-11',
  md: 'h-10 px-4',
};

/** `<button tk-button>` (design.md § 2 Button). While `loading`, a spinner shows and clicks are swallowed. */
@Component({
  selector: 'button[tk-button], a[tk-button]',
  imports: [LucideLoaderCircle],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class]': 'classes()',
    '[attr.aria-busy]': 'loading() || null',
  },
  template: `
    @if (loading()) {
      <svg
        lucideLoaderCircle
        [size]="16"
        [strokeWidth]="1.75"
        class="animate-spin"
        aria-hidden="true"
      ></svg>
    }
    <ng-content />
  `,
})
export class TkButton {
  readonly variant = input<ButtonVariant>('secondary');
  readonly size = input<ButtonSize>('md');
  readonly loading = input(false, { transform: booleanAttribute });
  readonly fullWidth = input(false, { transform: booleanAttribute });

  protected readonly classes = computed(
    () =>
      `${BASE} ${VARIANTS[this.variant()]} ${SIZES[this.size()]} ${this.fullWidth() ? 'w-full' : ''}`,
  );

  constructor() {
    // A capture listener on the element runs before the consumer's (click) binding, so it can swallow the click.
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const guard = (event: Event) => {
      if (this.loading()) {
        event.preventDefault();
        event.stopImmediatePropagation();
      }
    };
    element.addEventListener('click', guard, { capture: true });
    inject(DestroyRef).onDestroy(() =>
      element.removeEventListener('click', guard, { capture: true }),
    );
  }
}

/** `<button tk-icon-button aria-label="…">`: square, ghost by default (design.md § 2 Icon button). */
@Component({
  selector: 'button[tk-icon-button], a[tk-icon-button]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': 'classes()' },
  template: '<ng-content />',
})
export class TkIconButton {
  readonly size = input<ButtonSize>('md');
  readonly tone = input<'neutral' | 'danger'>('neutral');

  protected readonly classes = computed(() => {
    const size = this.size() === 'sm' ? 'size-8' : 'size-10';
    const tone =
      this.tone() === 'danger'
        ? 'text-danger hover:bg-danger-subtle'
        : 'text-fg-muted hover:bg-surface-muted hover:text-fg';
    return `inline-flex shrink-0 items-center justify-center rounded-md transition-colors duration-[120ms] pointer-coarse:size-11 disabled:opacity-50 ${size} ${tone}`;
  });
}
