import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TkButton } from './button';
import { TkControl } from './control';
import { TkField } from './field';
import { TkSegmented } from './segmented';
import { TkSwitch } from './switch';

@Component({
  imports: [TkButton, TkField, TkControl, TkSegmented, TkSwitch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button tk-button variant="primary" [loading]="loading()" (click)="clicks.set(clicks() + 1)">
      Save
    </button>
    <tk-field label="Title" hint="Keep it short" [error]="error()" required>
      <input tk-input />
    </tk-field>
    <tk-segmented label="Status" [options]="options" [(value)]="status" />
    <tk-switch label="Overdue only" [(checked)]="overdue" />
  `,
})
class Host {
  readonly loading = signal(false);
  readonly clicks = signal(0);
  readonly error = signal<string | null>(null);
  readonly status = signal('all');
  readonly overdue = signal(false);
  readonly options = [
    { value: 'all', label: 'All' },
    { value: 'notStarted', label: 'Not started' },
    { value: 'completed', label: 'Completed' },
  ];
}

describe('shared/ui primitives (design.md § 2)', () => {
  async function render() {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    return { fixture, host: fixture.componentInstance, el: fixture.nativeElement as HTMLElement };
  }

  it('button: variant classes, and loading blocks clicks and sets aria-busy', async () => {
    const { fixture, host, el } = await render();
    const button = el.querySelector('button[tk-button]') as HTMLButtonElement;
    expect(button.className).toContain('bg-accent');

    host.loading.set(true);
    await fixture.whenStable();
    button.click();

    expect(button.getAttribute('aria-busy')).toBe('true');
    expect(host.clicks()).toBe(0);
  });

  it('field: label, hint and error are wired to the projected control', async () => {
    const { fixture, host, el } = await render();
    const input = el.querySelector('input') as HTMLInputElement;
    const label = el.querySelector('label') as HTMLLabelElement;
    expect(label.htmlFor).toBe(input.id);
    expect(label.textContent).toContain('required');
    expect(el.querySelector(`#${input.getAttribute('aria-describedby')}`)?.textContent).toContain(
      'Keep it short',
    );
    expect(input.getAttribute('aria-invalid')).toBeNull();

    host.error.set('Title is required.');
    await fixture.whenStable();

    expect(input.getAttribute('aria-invalid')).toBe('true');
    expect(el.querySelector(`#${input.getAttribute('aria-describedby')}`)?.textContent).toContain(
      'Title is required.',
    );
  });

  it('segmented: a radiogroup navigated with arrow keys', async () => {
    const { fixture, host, el } = await render();
    const radios = Array.from(el.querySelectorAll<HTMLButtonElement>('[role="radio"]'));
    expect(el.querySelector('[role="radiogroup"]')?.getAttribute('aria-label')).toBe('Status');
    expect(radios[0]?.getAttribute('aria-checked')).toBe('true');

    radios[0]?.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    await fixture.whenStable();

    expect(host.status()).toBe('notStarted');
    expect(radios[1]?.getAttribute('aria-checked')).toBe('true');

    radios[1]?.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true }));
    radios[0]?.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true }));
    await fixture.whenStable();
    expect(host.status()).toBe('completed'); // wraps around
  });

  it('switch: role switch toggled by click', async () => {
    const { fixture, host, el } = await render();
    const toggle = el.querySelector('[role="switch"]') as HTMLButtonElement;
    expect(toggle.getAttribute('aria-checked')).toBe('false');

    toggle.click();
    await fixture.whenStable();

    expect(host.overdue()).toBe(true);
    expect(toggle.getAttribute('aria-checked')).toBe('true');
  });
});
