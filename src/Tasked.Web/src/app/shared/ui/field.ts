import {
  ChangeDetectionStrategy,
  Component,
  booleanAttribute,
  computed,
  contentChild,
  effect,
  input,
} from '@angular/core';
import { LucideCircleExclamationPoint } from '@lucide/angular';
import { TkControl } from './control';

let nextId = 0;

/** Label, control, hint or error, and an optional counter, wired for assistive tech (design.md § 2 Field). */
@Component({
  selector: 'tk-field',
  imports: [LucideCircleExclamationPoint],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-1.5' },
  template: `
    <label [for]="control()?.id" class="text-sm font-medium text-fg">
      {{ label() }}
      @if (required()) {
        <span class="text-fg-subtle" aria-hidden="true">*</span>
        <span class="sr-only">required</span>
      }
    </label>
    <ng-content />
    @if (error() || hint() || counter() !== null) {
      <div class="flex items-start justify-between gap-3">
        @if (error(); as message) {
          <p [id]="messageId" class="flex items-start gap-1.5 text-sm text-danger">
            <svg
              lucideCircleAlert
              [size]="16"
              [strokeWidth]="1.75"
              class="mt-0.5 shrink-0"
              aria-hidden="true"
            ></svg>
            {{ message }}
          </p>
        } @else if (hint(); as text) {
          <p [id]="messageId" class="text-sm text-fg-subtle">{{ text }}</p>
        } @else {
          <span></span>
        }
        @if (counter() !== null) {
          <p class="text-sm text-fg-subtle tabular-nums" aria-live="polite">
            {{ counter() }} / {{ max() }}
          </p>
        }
      </div>
    }
  `,
})
export class TkField {
  readonly label = input.required<string>();
  readonly hint = input<string | null>(null);
  readonly error = input<string | null>(null);
  readonly required = input(false, { transform: booleanAttribute });
  /** Current length, for a `120 / 2000` counter. */
  readonly counter = input<number | null>(null);
  readonly max = input<number | null>(null);

  protected readonly control = contentChild(TkControl);
  protected readonly messageId = `tk-field-message-${++nextId}`;
  readonly #hasMessage = computed(() => this.error() !== null || this.hint() !== null);

  constructor() {
    effect(() => {
      const control = this.control();
      if (control) {
        control.describedBy.set(this.#hasMessage() ? this.messageId : null);
        control.invalid.set(this.error() !== null);
      }
    });
  }
}
