import {
  ChangeDetectionStrategy,
  Component,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  untracked,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LucideInbox, LucidePlus } from '@lucide/angular';
import type { Task } from '../../../core/api/api-types';
import { TkBanner } from '../../../shared/ui/banner';
import { TkButton } from '../../../shared/ui/button';
import { TkCard } from '../../../shared/ui/card';
import { TkDialogService } from '../../../shared/ui/dialog';
import { TkEmptyState, TkSkeleton, TkSpinner } from '../../../shared/ui/feedback';
import { localToday } from '../../../shared/utils/dates';
import { TaskCard } from '../components/task-card';
import { TaskFilterBar } from '../components/task-filters';
import { TaskRow } from '../components/task-row';
import {
  DEFAULT_FILTERS,
  type TaskFilters,
  filtersFromQuery,
  filtersToQuery,
} from '../data-access/task-filter';
import { TasksStore } from '../data-access/tasks.store';

/** The most pages a shared link may ask to restore. */
const MAX_RESTORED_PAGES = 10;

/** My tasks (design.md § 4): filters, sort and loaded pages live in the query string (TR-F09). */
@Component({
  selector: 'tk-task-list-page',
  imports: [
    RouterLink,
    TkBanner,
    TkButton,
    TkCard,
    TkEmptyState,
    TkSkeleton,
    TkSpinner,
    TaskCard,
    TaskFilterBar,
    TaskRow,
    LucideInbox,
    LucidePlus,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-5' },
  template: `
    <div class="flex items-center justify-between gap-4">
      <div class="flex items-center gap-3">
        <h1 class="text-2xl font-semibold text-fg">My tasks</h1>
        @if (store.state() === 'reloading') {
          <tk-spinner [size]="20" />
        }
      </div>
      <a tk-button variant="primary" routerLink="new" queryParamsHandling="preserve">
        <svg lucidePlus [size]="16" [strokeWidth]="2" aria-hidden="true"></svg>
        New task
      </a>
    </div>

    <tk-task-filters [filters]="filters()" (filtersChange)="applyFilters($event)" />

    @switch (store.state()) {
      @case ('loading') {
        <tk-card flush>
          <ul aria-label="Loading tasks">
            @for (i of skeletons; track i) {
              <li class="flex items-center gap-3 border-b border-border px-4 py-4 last:border-b-0">
                <tk-skeleton class="size-5 rounded-full" />
                <tk-skeleton class="h-4 flex-1" />
                <tk-skeleton class="hidden h-4 w-20 md:block" />
                <tk-skeleton class="hidden h-4 w-24 md:block" />
              </li>
            }
          </ul>
        </tk-card>
      }
      @case ('error') {
        <tk-banner tone="danger" title="Couldn't load your tasks.">
          Check your connection and try again.
          <button tk-banner-action tk-button size="sm" type="button" (click)="store.retry()">
            Retry
          </button>
        </tk-banner>
      }
      @default {
        @if (store.isEmptyBecauseOfFilters()) {
          <tk-card>
            <tk-empty-state title="No tasks match these filters">
              <svg
                tk-empty-icon
                lucideInbox
                [size]="40"
                [strokeWidth]="1.5"
                aria-hidden="true"
              ></svg>
              <button
                tk-empty-action
                tk-button
                variant="ghost"
                type="button"
                (click)="applyFilters(defaults)"
              >
                Clear filters
              </button>
            </tk-empty-state>
          </tk-card>
        } @else if (store.isEmpty()) {
          <tk-card>
            <tk-empty-state title="No tasks yet" text="Create your first task to get started.">
              <svg
                tk-empty-icon
                lucideInbox
                [size]="40"
                [strokeWidth]="1.5"
                aria-hidden="true"
              ></svg>
              <a tk-empty-action tk-button routerLink="new" queryParamsHandling="preserve"
                >New task</a
              >
            </tk-empty-state>
          </tk-card>
        } @else {
          <div
            [class]="
              store.state() === 'reloading' ? 'opacity-60 transition-opacity' : 'transition-opacity'
            "
          >
            <tk-card flush class="hidden md:block">
              <ul aria-label="Tasks">
                @for (task of store.items(); track task.id) {
                  <li
                    [id]="'task-row-' + task.id"
                    tabindex="-1"
                    class="border-b border-border last:border-b-0"
                  >
                    <tk-task-row
                      [task]="task"
                      [today]="today"
                      (toggleComplete)="store.toggleComplete($event)"
                      (deleteTask)="confirmDelete($event)"
                    />
                  </li>
                }
              </ul>
            </tk-card>
            <ul aria-label="Tasks" class="flex flex-col gap-3 md:hidden">
              @for (task of store.items(); track task.id) {
                <li [id]="'task-card-' + task.id" tabindex="-1">
                  <tk-task-card
                    [task]="task"
                    [today]="today"
                    (toggleComplete)="store.toggleComplete($event)"
                    (deleteTask)="confirmDelete($event)"
                  />
                </li>
              }
            </ul>
          </div>
          @if (store.hasMore()) {
            <div class="flex justify-center">
              <button tk-button type="button" [loading]="store.loadingMore()" (click)="loadMore()">
                Load more
              </button>
            </div>
          }
        }
      }
    }
  `,
})
export class TaskListPage {
  // Query parameters, bound by withComponentInputBinding (TR-F09).
  readonly status = input<string>();
  readonly overdue = input<string>();
  readonly sort = input<string>();
  readonly pages = input<string>();

  protected readonly store = inject(TasksStore);
  readonly #router = inject(Router);
  readonly #dialog = inject(TkDialogService);
  readonly #injector = inject(Injector);

  /** Pages currently shown, mirrored to `?pages=` so a reload restores them. */
  #pagesShown = 1;

  protected readonly today = localToday();
  protected readonly defaults = DEFAULT_FILTERS;
  protected readonly skeletons = [1, 2, 3, 4, 5];
  protected readonly filters = computed(() =>
    filtersFromQuery({ status: this.status(), overdue: this.overdue(), sort: this.sort() }),
  );

  constructor() {
    // Reload whenever the filters in the URL change; `pages` is read once, to restore a shared view.
    effect(() => {
      const filters = this.filters();
      untracked(() => void this.#load(filters));
    });
  }

  protected applyFilters(filters: TaskFilters): void {
    void this.#router.navigate([], { queryParams: { ...filtersToQuery(filters), pages: null } });
  }

  protected async loadMore(): Promise<void> {
    const before = this.store.items().length;
    await this.store.loadMore();
    const first = this.store.items()[before];
    if (!first) {
      return;
    }

    this.#pagesShown++;
    void this.#router.navigate([], {
      queryParams: { pages: this.#pagesShown },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
    // design.md § 3 Paging: focus moves to the first new row.
    afterNextRender(
      () => {
        const row = document.getElementById(`task-row-${first.id}`);
        const card = document.getElementById(`task-card-${first.id}`);
        (row?.offsetParent ? row : card)?.focus();
      },
      { injector: this.#injector },
    );
  }

  protected async confirmDelete(task: Task): Promise<void> {
    const confirmed = await this.#dialog.confirm({
      title: 'Delete task?',
      message: `'${task.title}' will be permanently deleted.`,
      confirmLabel: 'Delete',
      tone: 'danger',
    });
    if (confirmed) {
      await this.store.remove(task);
    }
  }

  async #load(filters: TaskFilters): Promise<void> {
    await this.store.load(filters);
    this.#pagesShown = 1;
    const wanted = Math.min(Number(untracked(this.pages)) || 1, MAX_RESTORED_PAGES);
    while (this.#pagesShown < wanted && this.store.hasMore()) {
      await this.store.loadMore();
      this.#pagesShown++;
    }
  }
}
