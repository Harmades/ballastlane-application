import { LiveAnnouncer } from '@angular/cdk/a11y';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiError, GENERIC_ERROR_MESSAGE } from '../../../core/api/api-error';
import type { Task } from '../../../core/api/api-types';
import { ToastService } from '../../../core/notifications/toast.service';
import { localToday } from '../../../shared/utils/dates';
import { DEFAULT_FILTERS, TaskFilters, isDefaultFilters, toODataFilter } from './task-filter';
import { TasksApi } from './tasks.api';

export type ListState = 'loading' | 'reloading' | 'ready' | 'error';

/** The task list (TR-F05, TR-F06): provided on the tasks route, so it lives only while the user is there. */
@Injectable()
export class TasksStore {
  readonly #api = inject(TasksApi);
  readonly #toasts = inject(ToastService);
  readonly #announcer = inject(LiveAnnouncer);

  readonly #items = signal<readonly Task[]>([]);
  readonly #nextLink = signal<string | undefined>(undefined);
  readonly #state = signal<ListState>('loading');
  readonly #loadingMore = signal(false);
  readonly #filters = signal<TaskFilters>(DEFAULT_FILTERS);
  #generation = 0;

  readonly items = this.#items.asReadonly();
  readonly state = this.#state.asReadonly();
  readonly loadingMore = this.#loadingMore.asReadonly();
  readonly filters = this.#filters.asReadonly();
  readonly hasMore = computed(() => this.#nextLink() !== undefined);
  readonly isEmpty = computed(() => this.#state() === 'ready' && this.#items().length === 0);
  readonly isEmptyBecauseOfFilters = computed(
    () => this.isEmpty() && !isDefaultFilters(this.#filters()),
  );

  async load(filters: TaskFilters): Promise<void> {
    const generation = ++this.#generation;
    this.#filters.set(filters);
    this.#state.set(this.#items().length > 0 ? 'reloading' : 'loading');

    try {
      const page = await firstValueFrom(
        this.#api.list({ filter: toODataFilter(filters, localToday()), orderby: filters.sort }),
      );
      if (generation !== this.#generation) {
        return; // a newer load won
      }

      this.#items.set(page.value);
      this.#nextLink.set(page.nextLink);
      this.#state.set('ready');
      void this.#announcer.announce(
        page.value.length === 1 ? '1 task' : `${page.value.length} tasks`,
      );
    } catch {
      if (generation === this.#generation) {
        this.#state.set('error');
      }
    }
  }

  retry(): Promise<void> {
    return this.load(this.#filters());
  }

  async loadMore(): Promise<void> {
    const nextLink = this.#nextLink();
    if (nextLink === undefined || this.#loadingMore()) {
      return;
    }

    const generation = this.#generation;
    this.#loadingMore.set(true);
    try {
      const page = await firstValueFrom(this.#api.next(nextLink));
      if (generation === this.#generation) {
        this.#items.update((items) => [...items, ...page.value]);
        this.#nextLink.set(page.nextLink);
      }
    } catch (error) {
      this.#reportUnexpected(error);
    } finally {
      this.#loadingMore.set(false);
    }
  }

  /** Optimistic quick-complete (design.md § 3): rolled back with an error toast on failure. */
  async toggleComplete(task: Task): Promise<void> {
    const status = task.status === 'completed' ? 'notStarted' : 'completed';
    this.#replace({ ...task, status });

    try {
      this.#replace(await firstValueFrom(this.#api.update(task.id, { status }, task.etag)));
    } catch (error) {
      this.#replace(task);
      this.#reportUnexpected(error, "Couldn't update the task. Please try again.");
    }
  }

  async remove(task: Task): Promise<void> {
    try {
      await firstValueFrom(this.#api.remove(task.id));
      this.#items.update((items) => items.filter((item) => item.id !== task.id));
      this.#toasts.success('Task deleted');
    } catch (error) {
      this.#reportUnexpected(error);
    }
  }

  #replace(task: Task): void {
    this.#items.update((items) => items.map((item) => (item.id === task.id ? task : item)));
  }

  #reportUnexpected(error: unknown, message = GENERIC_ERROR_MESSAGE): void {
    this.#toasts.error(message, error instanceof ApiError ? error.traceId : undefined);
  }
}
