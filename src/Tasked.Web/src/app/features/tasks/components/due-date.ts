import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { LucideCircleExclamationPoint } from '@lucide/angular';
import { type IsoDate, daysBetween, isOverdue, parseIsoDate } from '../../../shared/utils/dates';

type DueDateView =
  | { readonly kind: 'today' | 'tomorrow' }
  | { readonly kind: 'date' | 'overdue' | 'done'; readonly date: Date; readonly format: string };

/** design.md § 3 Due date: relative wording near today, the overdue label (BR-T-11) otherwise. */
@Component({
  selector: 'tk-due-date',
  imports: [DatePipe, LucideCircleExclamationPoint],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-flex items-center gap-1.5 whitespace-nowrap text-sm tabular-nums' },
  template: `
    @let v = view();
    @switch (v.kind) {
      @case ('today') {
        <span class="font-medium text-fg">Today</span>
      }
      @case ('tomorrow') {
        <span class="text-fg-muted">Tomorrow</span>
      }
      @case ('overdue') {
        <span class="inline-flex items-center gap-1.5 font-medium text-danger">
          <svg lucideCircleAlert [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
          Overdue · {{ v.date | date: v.format }}
          <span class="sr-only">(due {{ v.date | date: 'fullDate' }})</span>
        </span>
      }
      @case ('done') {
        <span class="text-fg-subtle">{{ v.date | date: v.format }}</span>
      }
      @default {
        <span class="text-fg-muted">{{ v.date | date: v.format }}</span>
      }
    }
  `,
})
export class DueDate {
  readonly dueDate = input.required<IsoDate>();
  readonly status = input.required<string>();
  readonly today = input.required<IsoDate>();

  protected readonly view = computed<DueDateView>(() => {
    const due = this.dueDate();
    const today = this.today();
    const days = daysBetween(today, due);
    const date = parseIsoDate(due);
    const format = due.slice(0, 4) === today.slice(0, 4) ? 'MMM d' : 'MMM d, y';

    if (isOverdue(due, this.status(), today)) {
      return { kind: 'overdue', date, format };
    }
    if (days < 0) {
      return { kind: 'done', date, format };
    }
    if (days === 0) {
      return { kind: 'today' };
    }
    if (days === 1) {
      return { kind: 'tomorrow' };
    }
    return { kind: 'date', date, format: days <= 6 ? 'EEE, MMM d' : format };
  });
}
