import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';

let nextId = 0;

/** `role="switch"` with its label on the right (design.md § 2 Toggle). */
@Component({
  selector: 'tk-switch',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-flex items-center gap-2' },
  template: `
    <button
      type="button"
      role="switch"
      [id]="id"
      [attr.aria-checked]="checked()"
      [class]="
        'relative inline-flex h-5 w-9 shrink-0 items-center rounded-full transition-colors duration-[120ms] ' +
        (checked() ? 'bg-accent' : 'bg-border-strong')
      "
      (click)="checked.set(!checked())"
    >
      <span
        [class]="
          'inline-block size-4 rounded-full bg-white transition-transform duration-[120ms] ' +
          (checked() ? 'translate-x-4.5' : 'translate-x-0.5')
        "
      ></span>
    </button>
    <label [for]="id" class="text-sm font-medium text-fg-muted">{{ label() }}</label>
  `,
})
export class TkSwitch {
  readonly label = input.required<string>();
  readonly checked = model(false);
  protected readonly id = `tk-switch-${++nextId}`;
}
