import { Dialog, DialogRef, DIALOG_DATA } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { TkButton } from './button';

export interface ConfirmOptions {
  readonly title: string;
  readonly message: string;
  readonly confirmLabel: string;
  readonly tone?: 'primary' | 'danger';
}

/** The confirm dialog body (design.md § 2 Dialog). */
@Component({
  selector: 'tk-confirm-dialog',
  imports: [TkButton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block w-[calc(100vw-32px)] max-w-110 rounded-lg bg-surface p-6 shadow-overlay' },
  template: `
    <h2 id="tk-dialog-title" class="text-lg font-semibold text-fg">{{ data.title }}</h2>
    <p class="mt-2 text-sm text-fg-muted">{{ data.message }}</p>
    <div class="mt-6 flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
      <button tk-button type="button" (click)="ref.close(false)">Cancel</button>
      <button tk-button type="button" [variant]="data.tone ?? 'primary'" (click)="ref.close(true)">
        {{ data.confirmLabel }}
      </button>
    </div>
  `,
})
export class ConfirmDialog {
  protected readonly data = inject<ConfirmOptions>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
}

/** Opens dialogs on CDK Dialog: focus trap, Esc, backdrop close and focus restore come with it. */
@Injectable({ providedIn: 'root' })
export class TkDialogService {
  readonly #dialog = inject(Dialog);

  async confirm(options: ConfirmOptions): Promise<boolean> {
    const ref = this.#dialog.open<boolean, ConfirmOptions>(ConfirmDialog, {
      data: options,
      ariaLabelledBy: 'tk-dialog-title',
      role: 'alertdialog',
      backdropClass: 'tk-dialog-backdrop',
      restoreFocus: true,
      autoFocus: 'first-tabbable',
    });
    return (await firstValueFrom(ref.closed)) === true;
  }
}
