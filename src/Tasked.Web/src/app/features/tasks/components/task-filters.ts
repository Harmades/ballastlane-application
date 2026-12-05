import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TkControl } from '../../../shared/ui/control';
import { TkSegmented } from '../../../shared/ui/segmented';
import { TkSelectBox } from '../../../shared/ui/select-box';
import { TkSwitch } from '../../../shared/ui/switch';
import {
  SORT_OPTIONS,
  type StatusFilter,
  type TaskFilters,
  type TaskSort,
} from '../data-access/task-filter';
import { STATUS_OPTIONS } from './status-badge';

/** design.md § 3 Task filters: emits the whole filter state on every change. */
@Component({
  selector: 'tk-task-filters',
  imports: [TkSegmented, TkSwitch, TkSelectBox, TkControl],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-center' },
  template: `
    <tk-segmented
      label="Status"
      [options]="statusOptions"
      [value]="filters().status"
      (valueChange)="change({ status: $any($event) })"
    />
    <div class="flex items-center justify-between gap-4 sm:contents">
      <tk-switch
        label="Overdue only"
        [checked]="filters().overdue"
        (checkedChange)="change({ overdue: $event })"
      />
      <label class="flex items-center gap-2 sm:ml-auto">
        <span class="text-sm text-fg-muted">Sort</span>
        <tk-select-box>
          <select
            tk-select
            aria-label="Sort"
            class="h-8! text-sm"
            (change)="change({ sort: $any($event.target).value })"
          >
            @for (option of sortOptions; track option.value) {
              <option [value]="option.value" [selected]="option.value === filters().sort">
                {{ option.label }}
              </option>
            }
          </select>
        </tk-select-box>
      </label>
    </div>
  `,
})
export class TaskFilterBar {
  readonly filters = input.required<TaskFilters>();
  readonly filtersChange = output<TaskFilters>();

  protected readonly statusOptions = [{ value: 'all', label: 'All' }, ...STATUS_OPTIONS];
  protected readonly sortOptions = SORT_OPTIONS;

  protected change(
    patch: Partial<{ status: StatusFilter; overdue: boolean; sort: TaskSort }>,
  ): void {
    this.filtersChange.emit({ ...this.filters(), ...patch });
  }
}
