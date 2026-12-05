import { CdkMenu, CdkMenuItem } from '@angular/cdk/menu';
import { Directive, input } from '@angular/core';

/** `<div tk-menu>` on CDK menu: the dropdown surface (design.md § 2 Menu). */
@Directive({
  selector: '[tk-menu]',
  hostDirectives: [CdkMenu],
  host: { class: 'block min-w-48 rounded-lg border border-border bg-surface p-1 shadow-overlay' },
})
export class TkMenu {}

/** `<button tk-menu-item>`: a 36 px item; `tone="danger"` for destructive actions. */
@Directive({
  selector: '[tk-menu-item]',
  hostDirectives: [{ directive: CdkMenuItem, outputs: ['cdkMenuItemTriggered'] }],
  host: {
    '[class]':
      "'flex h-9 w-full items-center gap-2 rounded-md px-3 text-left text-sm hover:bg-surface-muted focus:bg-surface-muted ' + (tone() === 'danger' ? 'text-danger' : 'text-fg')",
  },
})
export class TkMenuItem {
  readonly tone = input<'neutral' | 'danger'>('neutral');
}
