import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import {
  LucideCircleExclamationPoint,
  LucideInfo,
  LucideTriangleExclamationPoint,
} from '@lucide/angular';

export type BannerTone = 'info' | 'warning' | 'danger';

const TONES: Record<BannerTone, string> = {
  info: 'bg-accent-subtle text-accent-subtle-fg border-accent-subtle',
  warning: 'bg-warning-subtle text-warning-subtle-fg border-warning-subtle',
  danger: 'bg-danger-subtle text-danger-subtle-fg border-danger-subtle',
};

/** design.md § 2 Banner. Project the optional action with `[tk-banner-action]`. */
@Component({
  selector: 'tk-banner',
  imports: [LucideInfo, LucideTriangleExclamationPoint, LucideCircleExclamationPoint],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.role]': "tone() === 'danger' ? 'alert' : 'status'", class: 'block' },
  template: `
    <div [class]="classes()">
      @switch (tone()) {
        @case ('info') {
          <svg
            lucideInfo
            [size]="20"
            [strokeWidth]="1.75"
            class="mt-0.5 shrink-0"
            aria-hidden="true"
          ></svg>
        }
        @case ('warning') {
          <svg
            lucideAlertTriangle
            [size]="20"
            [strokeWidth]="1.75"
            class="mt-0.5 shrink-0"
            aria-hidden="true"
          ></svg>
        }
        @case ('danger') {
          <svg
            lucideCircleAlert
            [size]="20"
            [strokeWidth]="1.75"
            class="mt-0.5 shrink-0"
            aria-hidden="true"
          ></svg>
        }
      }
      <div class="min-w-0 flex-1 text-sm">
        <p class="font-medium">{{ title() }}</p>
        <div><ng-content /></div>
      </div>
      <ng-content select="[tk-banner-action]" />
    </div>
  `,
})
export class TkBanner {
  readonly tone = input<BannerTone>('info');
  readonly title = input.required<string>();

  protected readonly classes = computed(
    () => `flex items-start gap-3 rounded-lg border p-4 ${TONES[this.tone()]}`,
  );
}
