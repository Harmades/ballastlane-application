import { ChangeDetectionStrategy, Component } from '@angular/core';
import { LucideChevronDown } from '@lucide/angular';

/** Wraps a native `select[tk-select]` with its chevron overlay (design.md § 2). */
@Component({
  selector: 'tk-select-box',
  imports: [LucideChevronDown],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'relative block' },
  template: `
    <ng-content />
    <svg
      lucideChevronDown
      [size]="16"
      [strokeWidth]="1.75"
      class="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-fg-subtle"
      aria-hidden="true"
    ></svg>
  `,
})
export class TkSelectBox {}
