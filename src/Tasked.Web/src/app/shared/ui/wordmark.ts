import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideCheck } from '@lucide/angular';

/** The "▣ Tasked" wordmark, linking to the task list (design.md § 3 App shell). */
@Component({
  selector: 'tk-wordmark',
  imports: [RouterLink, LucideCheck],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a
      routerLink="/tasks"
      class="inline-flex items-center gap-2 rounded-md text-base font-semibold text-fg"
    >
      <span
        class="inline-flex size-5 items-center justify-center rounded-sm bg-accent text-white"
        aria-hidden="true"
      >
        <svg lucideCheck [size]="14" [strokeWidth]="2.5"></svg>
      </span>
      Tasked
    </a>
  `,
})
export class TkWordmark {}
