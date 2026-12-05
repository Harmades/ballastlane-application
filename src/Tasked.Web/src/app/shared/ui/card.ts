import { ChangeDetectionStrategy, Component, booleanAttribute, input } from '@angular/core';

/** design.md § 2 Card. `flush` drops the body padding, for lists of rows. */
@Component({
  selector: 'tk-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block rounded-lg border border-border bg-surface' },
  template: `
    <ng-content select="[tk-card-header]" />
    <div [class]="flush() ? '' : 'p-4 sm:p-6'">
      <ng-content />
    </div>
    <ng-content select="[tk-card-footer]" />
  `,
})
export class TkCard {
  readonly flush = input(false, { transform: booleanAttribute });
}
