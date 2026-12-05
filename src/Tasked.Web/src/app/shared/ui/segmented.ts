import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  input,
  model,
  viewChildren,
} from '@angular/core';
import { TkControl } from './control';
import { TkSelectBox } from './select-box';

export interface SegmentOption {
  readonly value: string;
  readonly label: string;
}

/**
 * A single-choice radiogroup with arrow-key navigation (design.md § 2 Segmented control).
 * Below 640 px it collapses into a select with the same options.
 */
@Component({
  selector: 'tk-segmented',
  imports: [TkControl, TkSelectBox],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    <div
      role="radiogroup"
      [attr.aria-label]="label()"
      class="hidden rounded-md bg-surface-muted p-1 sm:inline-flex"
    >
      @for (option of options(); track option.value; let i = $index) {
        <button
          #radio
          type="button"
          role="radio"
          [attr.aria-checked]="option.value === value()"
          [tabindex]="option.value === value() ? 0 : -1"
          [class]="
            option.value === value()
              ? 'h-8 rounded-md border border-border bg-surface px-3 text-sm font-medium text-fg'
              : 'h-8 rounded-md border border-transparent px-3 text-sm font-medium text-fg-muted hover:text-fg'
          "
          (click)="value.set(option.value)"
          (keydown)="onKeydown($event, i)"
        >
          {{ option.label }}
        </button>
      }
    </div>
    <tk-select-box class="sm:hidden">
      <select
        tk-select
        [attr.aria-label]="label()"
        [value]="value()"
        (change)="value.set($any($event.target).value)"
      >
        @for (option of options(); track option.value) {
          <option [value]="option.value" [selected]="option.value === value()">
            {{ option.label }}
          </option>
        }
      </select>
    </tk-select-box>
  `,
})
export class TkSegmented {
  readonly label = input.required<string>();
  readonly options = input.required<readonly SegmentOption[]>();
  readonly value = model.required<string>();

  private readonly radios = viewChildren<ElementRef<HTMLButtonElement>>('radio');

  protected onKeydown(event: KeyboardEvent, index: number): void {
    const step = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[event.key];
    if (step === undefined) {
      return;
    }

    event.preventDefault();
    const options = this.options();
    const next = (index + step + options.length) % options.length;
    const option = options[next];
    if (option) {
      this.value.set(option.value);
      this.radios()[next]?.nativeElement.focus();
    }
  }
}
