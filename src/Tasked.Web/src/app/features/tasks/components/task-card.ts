import { CdkMenuTrigger } from '@angular/cdk/menu';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  LucideCircle,
  LucideCircleCheck,
  LucideEllipsis,
  LucidePencil,
  LucideTrash,
} from '@lucide/angular';
import type { Task } from '../../../core/api/api-types';
import { TkIconButton } from '../../../shared/ui/button';
import { TkMenu, TkMenuItem } from '../../../shared/ui/menu';
import type { IsoDate } from '../../../shared/utils/dates';
import { DueDate } from './due-date';
import { StatusBadge } from './status-badge';

/** The mobile list card (design.md § 3 Task list, < 768 px); actions live in a ⋯ menu. */
@Component({
  selector: 'tk-task-card',
  imports: [
    RouterLink,
    CdkMenuTrigger,
    TkIconButton,
    TkMenu,
    TkMenuItem,
    StatusBadge,
    DueDate,
    LucideCircle,
    LucideCircleCheck,
    LucideEllipsis,
    LucidePencil,
    LucideTrash,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex items-start gap-3 rounded-lg border border-border bg-surface p-4' },
  template: `
    @let t = task();
    <button
      type="button"
      class="-m-1.5 inline-flex size-11 shrink-0 items-center justify-center rounded-full"
      [class]="completed() ? 'text-success' : 'text-fg-subtle'"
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
      <div class="mt-2 flex flex-wrap items-center gap-2">
        <tk-status-badge [status]="t.status" />
        <tk-due-date [dueDate]="t.dueDate" [status]="t.status" [today]="today()" />
      </div>
    </div>
    <button
      tk-icon-button
      type="button"
      [attr.aria-label]="'Actions for ' + t.title"
      [cdkMenuTriggerFor]="menu"
    >
      <svg lucideEllipsis [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
    </button>
    <ng-template #menu>
      <div tk-menu>
        <a tk-menu-item [routerLink]="['/tasks', t.id, 'edit']" queryParamsHandling="preserve">
          <svg lucidePencil [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
          Edit
        </a>
        <button
          tk-menu-item
          tone="danger"
          type="button"
          (cdkMenuItemTriggered)="deleteTask.emit(t)"
        >
          <svg lucideTrash2 [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
          Delete
        </button>
      </div>
    </ng-template>
  `,
})
export class TaskCard {
  readonly task = input.required<Task>();
  readonly today = input.required<IsoDate>();
  readonly toggleComplete = output<Task>();
  readonly deleteTask = output<Task>();

  protected readonly completed = computed(() => this.task().status === 'completed');
}
