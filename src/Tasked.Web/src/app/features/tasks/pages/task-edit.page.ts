import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideArrowLeft, LucideCircleExclamationPoint, LucideTrash } from '@lucide/angular';
import { firstValueFrom } from 'rxjs';
import { ApiError, GENERIC_ERROR_MESSAGE } from '../../../core/api/api-error';
import type { Task, TaskPatch } from '../../../core/api/api-types';
import { ToastService } from '../../../core/notifications/toast.service';
import { TkBanner } from '../../../shared/ui/banner';
import { TkButton } from '../../../shared/ui/button';
import { TkCard } from '../../../shared/ui/card';
import { TkDialogService } from '../../../shared/ui/dialog';
import { TkEmptyState, TkSkeleton } from '../../../shared/ui/feedback';
import { localToday } from '../../../shared/utils/dates';
import { type FieldErrors, TaskForm, type TaskFormValue } from '../components/task-form';
import { TasksApi } from '../data-access/tasks.api';

type PageState = 'loading' | 'ready' | 'notFound' | 'error';

/** Only the fields that changed, as a JSON Merge Patch (RFC 7396). */
function changes(task: Task, value: TaskFormValue): TaskPatch {
  const patch: Record<string, unknown> = {};
  for (const key of ['title', 'description', 'status', 'dueDate'] as const) {
    if (value[key] !== task[key]) {
      patch[key] = value[key];
    }
  }
  return patch as TaskPatch;
}

/** Edit task (AC-15, AC-16, AC-18, TR-F12, design.md § 4). */
@Component({
  selector: 'tk-task-edit-page',
  imports: [
    RouterLink,
    TkBanner,
    TkButton,
    TkCard,
    TkEmptyState,
    TkSkeleton,
    TaskForm,
    LucideArrowLeft,
    LucideCircleExclamationPoint,
    LucideTrash,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'mx-auto flex max-w-160 flex-col gap-4' },
  template: `
    <a
      routerLink="/tasks"
      queryParamsHandling="preserve"
      class="inline-flex items-center gap-1.5 self-start rounded-md text-sm font-medium text-fg-muted hover:text-fg"
    >
      <svg lucideArrowLeft [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
      My tasks
    </a>
    @switch (state()) {
      @case ('notFound') {
        <h1 class="sr-only">Task not found</h1>
        <tk-card>
          <tk-empty-state title="Task not found" text="This task doesn't exist or was deleted.">
            <svg
              tk-empty-icon
              lucideCircleAlert
              [size]="40"
              [strokeWidth]="1.5"
              aria-hidden="true"
            ></svg>
            <a tk-empty-action tk-button routerLink="/tasks" queryParamsHandling="preserve"
              >Back to my tasks</a
            >
          </tk-empty-state>
        </tk-card>
      }
      @case ('error') {
        <h1 class="text-2xl font-semibold text-fg">Edit task</h1>
        <tk-banner tone="danger" title="Couldn't load this task.">
          Check your connection and try again.
          <button tk-banner-action tk-button size="sm" type="button" (click)="load()">Retry</button>
        </tk-banner>
      }
      @default {
        <h1 class="text-2xl font-semibold text-fg">Edit task</h1>
        @if (conflict()) {
          <tk-banner tone="warning" title="This task was changed elsewhere.">
            Reload to see the latest version.
            <button tk-banner-action tk-button size="sm" type="button" (click)="load()">
              Reload
            </button>
          </tk-banner>
        }
        <tk-card>
          @if (task(); as current) {
            <tk-task-form
              mode="edit"
              [today]="today"
              [task]="current"
              [saving]="saving()"
              [serverErrors]="serverErrors()"
              [cancelQuery]="query()"
              (save)="save($event)"
            >
              <button
                tk-form-start
                tk-button
                variant="ghost"
                type="button"
                class="text-danger! hover:bg-danger-subtle!"
                (click)="confirmDelete(current)"
              >
                <svg lucideTrash2 [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
                Delete
              </button>
            </tk-task-form>
          } @else {
            <div class="flex flex-col gap-5" aria-label="Loading task">
              <tk-skeleton class="h-10" />
              <tk-skeleton class="h-24" />
              <tk-skeleton class="h-10" />
            </div>
          }
        </tk-card>
      }
    }
  `,
})
export class TaskEditPage {
  /** The `:taskId` route parameter (withComponentInputBinding). */
  readonly taskId = input.required<string>();

  readonly #api = inject(TasksApi);
  readonly #router = inject(Router);
  readonly #toasts = inject(ToastService);
  readonly #dialog = inject(TkDialogService);
  readonly #title = inject(Title);

  protected readonly today = localToday();
  protected readonly query = toSignal(inject(ActivatedRoute).queryParams, { initialValue: {} });
  protected readonly state = signal<PageState>('loading');
  protected readonly task = signal<Task | null>(null);
  protected readonly saving = signal(false);
  protected readonly conflict = signal(false);
  protected readonly serverErrors = signal<FieldErrors | null>(null);

  constructor() {
    effect(() => {
      this.taskId();
      untracked(() => void this.load());
    });
  }

  /** Loads (or, after a 412, reloads) the task; the form resets to the server copy. */
  protected async load(): Promise<void> {
    this.state.set('loading');
    this.conflict.set(false);
    this.serverErrors.set(null);
    try {
      this.task.set(await firstValueFrom(this.#api.get(this.taskId())));
      this.state.set('ready');
    } catch (error) {
      this.#failed(error);
    }
  }

  protected async save(value: TaskFormValue): Promise<void> {
    const task = this.task();
    if (!task || this.saving()) {
      return;
    }

    const patch = changes(task, value);
    if (Object.keys(patch).length === 0) {
      await this.#backToList();
      return;
    }

    this.saving.set(true);
    try {
      await firstValueFrom(this.#api.update(task.id, patch, task.etag));
      this.#toasts.success('Changes saved');
      await this.#backToList();
    } catch (error) {
      if (error instanceof ApiError && error.code === 'PreconditionFailed') {
        this.conflict.set(true); // AC-16: the user's edits stay in the form until they reload
      } else if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0) {
        this.serverErrors.set(error.fieldErrors);
      } else {
        this.#failed(error);
      }
    } finally {
      this.saving.set(false);
    }
  }

  protected async confirmDelete(task: Task): Promise<void> {
    const confirmed = await this.#dialog.confirm({
      title: 'Delete task?',
      message: `'${task.title}' will be permanently deleted.`,
      confirmLabel: 'Delete',
      tone: 'danger',
    });
    if (!confirmed) {
      return;
    }

    try {
      await firstValueFrom(this.#api.remove(task.id));
      this.#toasts.success('Task deleted');
      await this.#backToList();
    } catch (error) {
      this.#failed(error);
    }
  }

  #failed(error: unknown): void {
    if (error instanceof ApiError && error.status === 404) {
      this.state.set('notFound'); // AC-18: someone else's task looks exactly like a missing one
      this.#title.setTitle('Not found · Tasked');
    } else if (this.state() === 'loading') {
      this.state.set('error');
    } else {
      this.#toasts.error(
        GENERIC_ERROR_MESSAGE,
        error instanceof ApiError ? error.traceId : undefined,
      );
    }
  }

  #backToList(): Promise<boolean> {
    return this.#router.navigate(['/tasks'], { queryParamsHandling: 'preserve' });
  }
}
