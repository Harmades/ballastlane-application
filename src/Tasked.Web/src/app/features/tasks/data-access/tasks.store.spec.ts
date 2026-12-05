import { TestBed } from '@angular/core/testing';
import { Observable, Subject, of, throwError } from 'rxjs';
import type { PagedTasks, Task } from '../../../core/api/api-types';
import { ApiError } from '../../../core/api/api-error';
import { ToastService } from '../../../core/notifications/toast.service';
import { DEFAULT_FILTERS } from './task-filter';
import { TasksApi } from './tasks.api';
import { TasksStore } from './tasks.store';

function task(id: string, overrides: Partial<Task> = {}): Task {
  return {
    id,
    title: `Task ${id}`,
    description: null,
    status: 'notStarted',
    dueDate: '2026-12-10',
    ownerId: 'u1',
    createdAt: '2026-12-01T00:00:00Z',
    updatedAt: '2026-12-01T00:00:00Z',
    etag: '"1"',
    ...overrides,
  };
}

class FakeTasksApi {
  list = vi.fn<(query: { filter?: string; orderby: string }) => Observable<PagedTasks>>();
  next = vi.fn<(nextLink: string) => Observable<PagedTasks>>();
  update = vi.fn<(id: string, patch: object, etag?: string) => Observable<Task>>();
  remove = vi.fn<(id: string) => Observable<void>>();
}

describe('TasksStore (TR-F05, TR-F16)', () => {
  let api: FakeTasksApi;
  let store: TasksStore;
  const first = (): Task => {
    const item = store.items()[0];
    if (!item) {
      throw new Error('The store has no items.');
    }
    return item;
  };
  let toasts: ToastService;

  beforeEach(() => {
    api = new FakeTasksApi();
    TestBed.configureTestingModule({
      providers: [TasksStore, { provide: TasksApi, useValue: api }],
    });
    store = TestBed.inject(TasksStore);
    toasts = TestBed.inject(ToastService);
  });

  it('AC-12 loads the first page sorted by due date', async () => {
    api.list.mockReturnValue(
      of({ value: [task('a')], nextLink: 'https://api.test/tasks?skip=20' }),
    );

    await store.load(DEFAULT_FILTERS);

    expect(api.list).toHaveBeenCalledWith({ filter: undefined, orderby: 'dueDate asc' });
    expect(store.items().map((t) => t.id)).toEqual(['a']);
    expect(store.hasMore()).toBe(true);
    expect(store.state()).toBe('ready');
  });

  it('AC-13 sends the status filter as an OData expression', async () => {
    api.list.mockReturnValue(of({ value: [] }));

    await store.load({ ...DEFAULT_FILTERS, status: 'completed' });

    expect(api.list).toHaveBeenCalledWith({
      filter: "status eq 'completed'",
      orderby: 'dueDate asc',
    });
    expect(store.isEmptyBecauseOfFilters()).toBe(true);
  });

  it('keeps rows visible while reloading after a filter change', async () => {
    api.list.mockReturnValueOnce(of({ value: [task('a')] }));
    await store.load(DEFAULT_FILTERS);
    const pending = new Subject<PagedTasks>();
    api.list.mockReturnValueOnce(pending);

    const reloading = store.load({ ...DEFAULT_FILTERS, status: 'inProgress' });

    expect(store.state()).toBe('reloading');
    expect(store.items()).toHaveLength(1);
    pending.next({ value: [] });
    pending.complete();
    await reloading;
    expect(store.items()).toHaveLength(0);
  });

  it('ignores a stale response that arrives after a newer load', async () => {
    const slow = new Subject<PagedTasks>();
    api.list.mockReturnValueOnce(slow).mockReturnValueOnce(of({ value: [task('new')] }));

    const first = store.load(DEFAULT_FILTERS);
    await store.load({ ...DEFAULT_FILTERS, status: 'completed' });
    slow.next({ value: [task('old')] });
    slow.complete();
    await first;

    expect(store.items().map((t) => t.id)).toEqual(['new']);
  });

  it('shows an error state when the list fails', async () => {
    api.list.mockReturnValue(throwError(() => new ApiError(500, 'InternalError', 'Boom', {})));

    await store.load(DEFAULT_FILTERS);

    expect(store.state()).toBe('error');
  });

  it('loads more through nextLink and appends', async () => {
    api.list.mockReturnValue(of({ value: [task('a')], nextLink: 'https://api.test/next' }));
    api.next.mockReturnValue(of({ value: [task('b')] }));
    await store.load(DEFAULT_FILTERS);

    await store.loadMore();

    expect(api.next).toHaveBeenCalledWith('https://api.test/next');
    expect(store.items().map((t) => t.id)).toEqual(['a', 'b']);
    expect(store.hasMore()).toBe(false);
  });

  it('completes a task optimistically and keeps the server copy', async () => {
    api.list.mockReturnValue(of({ value: [task('a')] }));
    await store.load(DEFAULT_FILTERS);
    const saved = new Subject<Task>();
    api.update.mockReturnValue(saved);

    const toggling = store.toggleComplete(first());

    expect(first().status).toBe('completed');
    expect(api.update).toHaveBeenCalledWith('a', { status: 'completed' }, '"1"');
    saved.next(task('a', { status: 'completed', etag: '"2"' }));
    saved.complete();
    await toggling;
    expect(first().etag).toBe('"2"');
  });

  it('rolls back a failed toggle and shows an error toast', async () => {
    api.list.mockReturnValue(of({ value: [task('a', { status: 'completed' })] }));
    await store.load(DEFAULT_FILTERS);
    api.update.mockReturnValue(
      throwError(() => new ApiError(412, 'PreconditionFailed', 'Changed', {})),
    );
    const error = vi.spyOn(toasts, 'error');

    await store.toggleComplete(first());

    expect(first().status).toBe('completed');
    expect(error).toHaveBeenCalled();
  });

  it('AC-17 removes a deleted task and confirms with a toast', async () => {
    api.list.mockReturnValue(of({ value: [task('a'), task('b')] }));
    await store.load(DEFAULT_FILTERS);
    api.remove.mockReturnValue(of(undefined));
    const success = vi.spyOn(toasts, 'success');

    await store.remove(first());

    expect(store.items().map((t) => t.id)).toEqual(['b']);
    expect(success).toHaveBeenCalledWith('Task deleted');
  });
});
