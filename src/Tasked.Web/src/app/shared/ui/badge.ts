import {
  ChangeDetectionStrategy,
  Component,
  booleanAttribute,
  computed,
  input,
} from '@angular/core';

export type BadgeTone = 'neutral' | 'accent' | 'success' | 'danger' | 'warning';

const TONES: Record<BadgeTone, { badge: string; dot: string }> = {
  neutral: { badge: 'bg-surface-muted text-fg-muted', dot: 'bg-fg-subtle' },
  accent: { badge: 'bg-accent-subtle text-accent-subtle-fg', dot: 'bg-accent' },
  success: { badge: 'bg-success-subtle text-success-subtle-fg', dot: 'bg-success' },
  danger: { badge: 'bg-danger-subtle text-danger-subtle-fg', dot: 'bg-danger' },
  warning: { badge: 'bg-warning-subtle text-warning-subtle-fg', dot: 'bg-warning' },
};

/** design.md § 2 Badge. */
@Component({
  selector: 'tk-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span [class]="classes()">
      @if (dot()) {
        <span [class]="dotClasses()" aria-hidden="true"></span>
      }
      <ng-content />
    </span>
  `,
})
export class TkBadge {
  readonly tone = input<BadgeTone>('neutral');
  readonly dot = input(false, { transform: booleanAttribute });

  protected readonly classes = computed(
    () =>
      `inline-flex items-center gap-1.5 whitespace-nowrap rounded-sm px-2 py-0.5 text-xs font-medium ${TONES[this.tone()].badge}`,
  );
  protected readonly dotClasses = computed(() => `size-1.5 rounded-full ${TONES[this.tone()].dot}`);
}
