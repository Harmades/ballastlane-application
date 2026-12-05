import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TkCard } from '../../../shared/ui/card';
import { TkWordmark } from '../../../shared/ui/wordmark';

/** Wordmark over a 400 px card, offset 15vh from the top (design.md § 3 Auth layout). */
@Component({
  selector: 'tk-auth-layout',
  imports: [TkCard, TkWordmark],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex min-h-dvh flex-col items-center bg-bg px-4 pt-[15vh] pb-12' },
  template: `
    <tk-wordmark class="mb-6" />
    <main class="w-full max-w-100">
      <tk-card>
        <h1 class="mb-6 text-xl font-semibold text-fg">{{ heading() }}</h1>
        <ng-content />
      </tk-card>
      <p class="mt-6 text-center text-sm text-fg-muted"><ng-content select="[tk-auth-footer]" /></p>
    </main>
  `,
})
export class AuthLayout {
  readonly heading = input.required<string>();
}
