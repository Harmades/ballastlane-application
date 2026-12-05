import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideCircleExclamationPoint } from '@lucide/angular';
import { TkButton } from '../../shared/ui/button';
import { TkCard } from '../../shared/ui/card';
import { TkEmptyState } from '../../shared/ui/feedback';

/** The `**` route (design.md § 4). */
@Component({
  selector: 'tk-not-found-page',
  imports: [RouterLink, TkButton, TkCard, TkEmptyState, LucideCircleExclamationPoint],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="sr-only">Page not found</h1>
    <tk-card>
      <tk-empty-state title="Page not found" text="The page you're looking for doesn't exist.">
        <svg
          tk-empty-icon
          lucideCircleAlert
          [size]="40"
          [strokeWidth]="1.5"
          aria-hidden="true"
        ></svg>
        <a tk-empty-action tk-button routerLink="/tasks">Back to my tasks</a>
      </tk-empty-state>
    </tk-card>
  `,
})
export class NotFoundPage {}
