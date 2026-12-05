import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiConfig } from '../../../core/api/api-config';
import type { PagedTasks, Task, TaskDraft, TaskPatch } from '../../../core/api/api-types';

export interface TaskListQuery {
  readonly filter?: string;
  readonly orderby: string;
}

/** Typed calls for the Tasks API (TR-F01: data-access is the only place that calls HttpClient). */
@Injectable({ providedIn: 'root' })
export class TasksApi {
  readonly #http = inject(HttpClient);
  readonly #config = inject(ApiConfig);

  list(query: TaskListQuery): Observable<PagedTasks> {
    const params: Record<string, string> = { orderby: query.orderby };
    if (query.filter !== undefined) {
      params['filter'] = query.filter;
    }

    return this.#http.get<PagedTasks>(this.#config.url('/tasks'), { params });
  }

  /** The next page: nextLink is absolute and already carries every query parameter. */
  next(nextLink: string): Observable<PagedTasks> {
    return this.#http.get<PagedTasks>(nextLink);
  }

  get(id: string): Observable<Task> {
    return this.#http.get<Task>(this.#config.url(`/tasks/${encodeURIComponent(id)}`));
  }

  create(draft: TaskDraft): Observable<Task> {
    return this.#http.post<Task>(this.#config.url('/tasks'), draft);
  }

  /** JSON Merge Patch; `etag` becomes If-Match so a concurrent change answers 412 (TR-F12). */
  update(id: string, patch: TaskPatch, etag?: string): Observable<Task> {
    let headers = new HttpHeaders({ 'Content-Type': 'application/merge-patch+json' });
    if (etag !== undefined) {
      headers = headers.set('If-Match', etag);
    }

    return this.#http.patch<Task>(this.#config.url(`/tasks/${encodeURIComponent(id)}`), patch, {
      headers,
    });
  }

  remove(id: string): Observable<undefined> {
    return this.#http.delete<undefined>(this.#config.url(`/tasks/${encodeURIComponent(id)}`));
  }
}
