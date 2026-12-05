import { Directive, ElementRef, computed, inject, signal } from '@angular/core';

let nextId = 0;

const BASE =
  'block w-full rounded-md border border-border-strong bg-surface px-3 text-base text-fg placeholder:text-fg-subtle transition-colors duration-[120ms] hover:border-fg-subtle focus:border-accent aria-invalid:border-danger disabled:bg-surface-muted disabled:text-fg-disabled';

/**
 * `input[tk-input]`, `textarea[tk-textarea]`, `select[tk-select]` (design.md § 2 Text inputs).
 * A surrounding `tk-field` sets `aria-describedby` and `aria-invalid` through the signals below.
 */
@Directive({
  selector: 'input[tk-input], textarea[tk-textarea], select[tk-select]',
  host: {
    '[id]': 'id',
    '[class]': 'classes()',
    '[attr.aria-describedby]': 'describedBy()',
    '[attr.aria-invalid]': 'invalid() || null',
  },
})
export class TkControl {
  readonly #tag = (inject(ElementRef).nativeElement as HTMLElement).tagName;

  readonly id = `tk-control-${++nextId}`;
  readonly describedBy = signal<string | null>(null);
  readonly invalid = signal(false);

  protected readonly classes = computed(() => {
    switch (this.#tag) {
      case 'TEXTAREA':
        return `${BASE} min-h-24 py-2`;
      case 'SELECT':
        return `${BASE} h-10 appearance-none pr-9`;
      default:
        return `${BASE} h-10`;
    }
  });
}
