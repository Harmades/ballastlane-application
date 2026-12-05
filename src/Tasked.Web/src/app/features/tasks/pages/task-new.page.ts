import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideArrowLeft } from '@lucide/angular';
import { firstValueFrom } from 'rxjs';
import { ApiError, GENERIC_ERROR_MESSAGE } from '../../../core/api/api-error';
import { ToastService } from '../../../core/notifications/toast.service';
import { TkCard } from '../../../shared/ui/card';
import { localToday } from '../../../shared/utils/dates';
import { type FieldErrors, TaskForm, type TaskFormValue } from '../components/task-form';
import { TasksApi } from '../data-access/tasks.api';

/** New task (AC-10, AC-11, design.md § 4). */
@Component({
  selector: 'tk-task-new-page',
  imports: [RouterLink, TkCard, TaskForm, LucideArrowLeft],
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
    <h1 class="text-2xl font-semibold text-fg">New task</h1>
    <tk-card>
      <tk-task-form
        mode="create"
        focusTitle
        [today]="today"
        [saving]="saving()"
        [serverErrors]="serverErrors()"
        [cancelQuery]="query()"
        (save)="create($event)"
      />
    </tk-card>
  `,
})
export class TaskNewPage {
  readonly #api = inject(TasksApi);
  readonly #router = inject(Router);
  readonly #toasts = inject(ToastService);

  protected readonly today = localToday();
  protected readonly query = toSignal(inject(ActivatedRoute).queryParams, { initialValue: {} });
  protected readonly saving = signal(false);
  protected readonly serverErrors = signal<FieldErrors | null>(null);

  protected async create(value: TaskFormValue): Promise<void> {
    if (this.saving()) {
      return;
    }

    this.saving.set(true);
    try {
      await firstValueFrom(this.#api.create(value));
      this.#toasts.success('Task created');
      await this.#router.navigate(['/tasks'], { queryParamsHandling: 'preserve' });
    } catch (error) {
      if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0) {
        this.serverErrors.set(error.fieldErrors);
      } else {
        this.#toasts.error(
          GENERIC_ERROR_MESSAGE,
          error instanceof ApiError ? error.traceId : undefined,
        );
      }
    } finally {
      this.saving.set(false);
    }
  }
}
