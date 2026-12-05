import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideCircle, LucideCircleCheck, LucidePencil, LucideTrash } from '@lucide/angular';
import type { Task } from '../../../core/api/api-types';
import { TkIconButton } from '../../../shared/ui/button';
import type { IsoDate } from '../../../shared/utils/dates';
import { DueDate } from './due-date';
import { StatusBadge } from './status-badge';

/** The desktop list row (design.md § 3 Task list, ≥ 768 px). */
@Component({
  selector: 'tk-task-row',
  imports: [
    RouterLink,
    TkIconButton,
    StatusBadge,
    DueDate,
    LucideCircle,
    LucideCircleCheck,
    LucidePencil,
    LucideTrash,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex items-center gap-3 px-4 py-3 hover:bg-surface-muted' },
  template: `
    @let t = task();
    <button
      type="button"
      class="inline-flex size-8 shrink-0 items-center justify-center rounded-full pointer-coarse:size-11"
      [class]="completed() ? 'text-success' : 'text-fg-subtle hover:text-fg-muted'"
      [attr.aria-label]="completed() ? 'Mark as not started' : 'Mark as completed'"
      (click)="toggleComplete.emit(t)"
    >
      @if (completed()) {
        <svg lucideCircleCheck [size]="20" [strokeWidth]="1.75" aria-hidden="true"></svg>
      } @else {
        <svg lucideCircle [size]="20" [strokeWidth]="1.75" aria-hidden="true"></svg>
      }
    </button>
    <div class="min-w-0 flex-1">
      <p
        class="truncate text-sm font-medium"
        [class]="completed() ? 'text-fg-subtle line-through' : 'text-fg'"
      >
        {{ t.title }}
      </p>
      @if (t.description) {
        <p class="truncate text-sm text-fg-muted">{{ t.description }}</p>
      }
    </div>
    <tk-status-badge class="shrink-0" [status]="t.status" />
    <tk-due-date
      class="w-40 shrink-0 justify-end"
      [dueDate]="t.dueDate"
      [status]="t.status"
      [today]="today()"
    />
    <div class="flex shrink-0 items-center gap-1">
      <a
        tk-icon-button
        size="sm"
        [routerLink]="['/tasks', t.id, 'edit']"
        queryParamsHandling="preserve"
        [attr.aria-label]="'Edit ' + t.title"
      >
        <svg lucidePencil [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
      </a>
      <button
        tk-icon-button
        size="sm"
        type="button"
        [attr.aria-label]="'Delete ' + t.title"
        (click)="deleteTask.emit(t)"
      >
        <svg lucideTrash2 [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
      </button>
    </div>
  `,
})
export class TaskRow {
  readonly task = input.required<Task>();
  readonly today = input.required<IsoDate>();
  readonly toggleComplete = output<Task>();
  readonly deleteTask = output<Task>();

  protected readonly completed = computed(() => this.task().status === 'completed');
}
