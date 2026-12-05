import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TkBadge, type BadgeTone } from '../../../shared/ui/badge';

export const STATUS_OPTIONS = [
  { value: 'notStarted', label: 'Not started' },
  { value: 'inProgress', label: 'In progress' },
  { value: 'completed', label: 'Completed' },
] as const;

const TONES: Readonly<Record<string, BadgeTone>> = {
  notStarted: 'neutral',
  inProgress: 'accent',
  completed: 'success',
};

/** design.md § 3 Status badge. Unknown values (the enum is extensible) show as-is, neutral. */
@Component({
  selector: 'tk-status-badge',
  imports: [TkBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<tk-badge [tone]="tone()">{{ label() }}</tk-badge>`,
})
export class StatusBadge {
  readonly status = input.required<string>();

  protected readonly tone = computed(() => TONES[this.status()] ?? 'neutral');
  protected readonly label = computed(
    () => STATUS_OPTIONS.find((o) => o.value === this.status())?.label ?? this.status(),
  );
}
