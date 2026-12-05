import type { TaskStatus } from '../../../core/api/api-types';
import type { IsoDate } from '../../../shared/utils/dates';

export type StatusFilter = 'all' | TaskStatus;

export const SORT_OPTIONS = [
  { value: 'dueDate asc', label: 'Due date ↑' },
  { value: 'dueDate desc', label: 'Due date ↓' },
  { value: 'createdAt asc', label: 'Created ↑' },
  { value: 'createdAt desc', label: 'Created ↓' },
  { value: 'title asc', label: 'Title A–Z' },
  { value: 'title desc', label: 'Title Z–A' },
] as const;

export type TaskSort = (typeof SORT_OPTIONS)[number]['value'];

export interface TaskFilters {
  readonly status: StatusFilter;
  readonly overdue: boolean;
  readonly sort: TaskSort;
}

export const DEFAULT_FILTERS: TaskFilters = { status: 'all', overdue: false, sort: 'dueDate asc' };

const STATUSES: readonly StatusFilter[] = ['all', 'notStarted', 'inProgress', 'completed'];

/** The OData `filter` expression for the UI state (api-conventions § Filtering), or undefined for "everything". */
export function toODataFilter(filters: TaskFilters, today: IsoDate): string | undefined {
  const parts: string[] = [];
  if (filters.status !== 'all') {
    parts.push(`status eq '${filters.status.replace(/'/g, "''")}'`);
  }

  if (filters.overdue) {
    parts.push(`status ne 'completed' and dueDate lt ${today}`);
  }

  return parts.length > 0 ? parts.join(' and ') : undefined;
}

export interface FilterQuery {
  readonly status?: string | null;
  readonly overdue?: string | null;
  readonly sort?: string | null;
}

/** TR-F09: the list view lives in the query string. Unknown values fall back to the defaults. */
export function filtersFromQuery(query: FilterQuery): TaskFilters {
  const status = STATUSES.find((s) => s === query.status) ?? DEFAULT_FILTERS.status;
  const sort = SORT_OPTIONS.find((o) => o.value === query.sort)?.value ?? DEFAULT_FILTERS.sort;
  return { status, overdue: query.overdue === 'true', sort };
}

/** Defaults become null, so they disappear from the URL. */
export function filtersToQuery(filters: TaskFilters): Record<keyof FilterQuery, string | null> {
  return {
    status: filters.status === DEFAULT_FILTERS.status ? null : filters.status,
    overdue: filters.overdue ? 'true' : null,
    sort: filters.sort === DEFAULT_FILTERS.sort ? null : filters.sort,
  };
}

export function isDefaultFilters(filters: TaskFilters): boolean {
  return filters.status === DEFAULT_FILTERS.status && filters.overdue === DEFAULT_FILTERS.overdue;
}
