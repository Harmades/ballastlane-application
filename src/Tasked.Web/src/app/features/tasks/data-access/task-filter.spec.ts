import {
  DEFAULT_FILTERS,
  filtersFromQuery,
  filtersToQuery,
  isDefaultFilters,
  toODataFilter,
} from './task-filter';

describe('task-filter', () => {
  const today = '2026-12-05';

  it('has no filter expression for the default view', () => {
    expect(toODataFilter(DEFAULT_FILTERS, today)).toBeUndefined();
  });

  it('AC-13 filters by status with a quoted literal', () => {
    expect(toODataFilter({ ...DEFAULT_FILTERS, status: 'inProgress' }, today)).toBe(
      "status eq 'inProgress'",
    );
  });

  it('AC-14 the overdue view is not completed and due before today', () => {
    expect(toODataFilter({ ...DEFAULT_FILTERS, overdue: true }, today)).toBe(
      "status ne 'completed' and dueDate lt 2026-12-05",
    );
  });

  it('combines status and overdue with and', () => {
    expect(toODataFilter({ status: 'notStarted', overdue: true, sort: 'dueDate asc' }, today)).toBe(
      "status eq 'notStarted' and status ne 'completed' and dueDate lt 2026-12-05",
    );
  });

  it('TR-F09 round-trips through the query string, omitting defaults', () => {
    const filters = { status: 'completed', overdue: true, sort: 'title desc' } as const;
    const query = filtersToQuery(filters);
    expect(query).toEqual({ status: 'completed', overdue: 'true', sort: 'title desc' });
    expect(filtersFromQuery(query)).toEqual(filters);
    expect(filtersToQuery(DEFAULT_FILTERS)).toEqual({ status: null, overdue: null, sort: null });
  });

  it('falls back to defaults for unknown query values', () => {
    expect(filtersFromQuery({ status: 'archived', overdue: 'yes', sort: 'status asc' })).toEqual(
      DEFAULT_FILTERS,
    );
    expect(isDefaultFilters(filtersFromQuery({}))).toBe(true);
  });
});
