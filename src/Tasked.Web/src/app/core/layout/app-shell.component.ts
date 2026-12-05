import { CdkMenuTrigger } from '@angular/cdk/menu';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  inject,
  viewChild,
} from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { LucideChevronDown, LucideLogOut } from '@lucide/angular';
import { TkMenu, TkMenuItem } from '../../shared/ui/menu';
import { TkWordmark } from '../../shared/ui/wordmark';
import { AuthStore } from '../auth/auth.store';
import { ToastHost } from './toast-host.component';

/** Skip link, sticky header with the user menu, the page outlet and the toasts (design.md § 3 App shell). */
@Component({
  selector: 'tk-app-shell',
  imports: [
    RouterOutlet,
    CdkMenuTrigger,
    TkMenu,
    TkMenuItem,
    TkWordmark,
    ToastHost,
    LucideChevronDown,
    LucideLogOut,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block min-h-dvh' },
  template: `
    <a
      href="#main"
      class="sr-only rounded-md bg-surface px-3 py-2 text-sm font-medium text-accent focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50"
      (click)="skipToContent($event)"
    >
      Skip to content
    </a>
    <header class="sticky top-0 z-10 border-b border-border bg-surface">
      <div class="mx-auto flex h-14 max-w-240 items-center justify-between px-4 lg:px-8">
        <tk-wordmark />
        @if (auth.user(); as user) {
          <button
            type="button"
            class="inline-flex h-10 items-center gap-2 rounded-md px-2 text-sm font-medium text-fg hover:bg-surface-muted"
            [cdkMenuTriggerFor]="userMenu"
            [attr.aria-label]="'Account menu for ' + user.displayName"
          >
            <span
              class="inline-flex size-8 items-center justify-center rounded-full bg-accent-subtle text-xs font-semibold text-accent-subtle-fg sm:hidden"
              aria-hidden="true"
              >{{ initials() }}</span
            >
            <span class="hidden max-w-48 truncate sm:inline">{{ user.displayName }}</span>
            <svg
              lucideChevronDown
              [size]="16"
              [strokeWidth]="1.75"
              class="text-fg-subtle"
              aria-hidden="true"
            ></svg>
          </button>
          <ng-template #userMenu>
            <div tk-menu>
              <p class="truncate px-3 py-2 text-sm text-fg-subtle">{{ user.email }}</p>
              <button tk-menu-item type="button" (cdkMenuItemTriggered)="signOut()">
                <svg lucideLogOut [size]="16" [strokeWidth]="1.75" aria-hidden="true"></svg>
                Sign out
              </button>
            </div>
          </ng-template>
        }
      </div>
    </header>
    <main
      #main
      id="main"
      tabindex="-1"
      class="mx-auto max-w-240 px-4 py-6 outline-none sm:py-8 lg:px-8"
    >
      <router-outlet />
    </main>
    <tk-toast-host />
  `,
})
export class AppShell {
  protected readonly auth = inject(AuthStore);
  readonly #router = inject(Router);
  private readonly main = viewChild.required<ElementRef<HTMLElement>>('main');

  protected readonly initials = computed(() =>
    (this.auth.user()?.displayName ?? '')
      .split(/\s+/)
      .filter((part) => part.length > 0)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase())
      .join(''),
  );

  /** Moves focus without touching the URL, which the router owns. */
  protected skipToContent(event: Event): void {
    event.preventDefault();
    this.main().nativeElement.focus();
  }

  protected signOut(): void {
    this.auth.signOut();
    void this.#router.navigate(['/login']);
  }
}
