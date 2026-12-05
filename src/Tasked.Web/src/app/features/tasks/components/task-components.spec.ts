import { ComponentRef, Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { Task } from '../../../core/api/api-types';
import { DueDate } from './due-date';
import { StatusBadge } from './status-badge';
import { TaskForm, TaskFormValue } from './task-form';
import { TaskRow } from './task-row';

const today = '2026-12-05';

function task(overrides: Partial<Task> = {}): Task {
  return {
    id: 't1',
    title: 'Send meeting notes',
    description: 'Include the action items',
    status: 'inProgress',
    dueDate: '2026-12-10',
    ownerId: 'u1',
    createdAt: '2026-12-01T00:00:00Z',
    updatedAt: '2026-12-01T00:00:00Z',
    etag: '"1"',
    ...overrides,
  };
}

async function mount<T>(type: Type<T>, inputs: Record<string, unknown>) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture: ComponentFixture<T> = TestBed.createComponent(type);
  const ref: ComponentRef<T> = fixture.componentRef;
  for (const [name, value] of Object.entries(inputs)) {
    ref.setInput(name, value);
  }

  await fixture.whenStable();
  return { fixture, el: fixture.nativeElement as HTMLElement };
}

describe('status-badge', () => {
  it.each([
    ['notStarted', 'Not started', 'bg-surface-muted'],
    ['inProgress', 'In progress', 'bg-accent-subtle'],
    ['completed', 'Completed', 'bg-success-subtle'],
    ['archived', 'archived', 'bg-surface-muted'],
  ])('%s → %s', async (status, text, tone) => {
    const { el } = await mount(StatusBadge, { status });
    expect(el.textContent?.trim()).toBe(text);
    expect(el.innerHTML).toContain(tone);
  });
});

describe('due-date (design.md § 3)', () => {
  it.each([
    ['2026-12-05', 'inProgress', 'Today'],
    ['2026-12-06', 'notStarted', 'Tomorrow'],
    ['2026-12-08', 'notStarted', 'Tue, Dec 8'],
    ['2026-12-24', 'notStarted', 'Dec 24'],
    ['2027-01-03', 'notStarted', 'Jan 3, 2027'],
  ])('%s (%s) reads "%s"', async (dueDate, status, text) => {
    const { el } = await mount(DueDate, { dueDate, status, today });
    expect(el.textContent?.trim()).toBe(text);
  });

  it('AC-14 an overdue task shows the overdue label in danger, with an icon', async () => {
    const { el } = await mount(DueDate, { dueDate: '2026-12-02', status: 'inProgress', today });
    expect(el.textContent).toContain('Overdue · Dec 2');
    expect(el.innerHTML).toContain('text-danger');
    expect(el.querySelector('svg')).not.toBeNull();
  });

  it('a completed past task is never shown as overdue', async () => {
    const { el } = await mount(DueDate, { dueDate: '2026-12-02', status: 'completed', today });
    expect(el.textContent).not.toContain('Overdue');
  });
});

describe('task-row', () => {
  it('quick complete emits toggle and is labelled for the current state', async () => {
    const { fixture, el } = await mount(TaskRow, { task: task(), today });
    const toggled: Task[] = [];
    fixture.componentInstance.toggleComplete.subscribe((t: Task) => toggled.push(t));

    const button = el.querySelector('button[aria-label="Mark as completed"]') as HTMLButtonElement;
    button.click();

    expect(toggled.map((t) => t.id)).toEqual(['t1']);
  });

  it('completed tasks are struck through and offer "Mark as not started"', async () => {
    const { el } = await mount(TaskRow, { task: task({ status: 'completed' }), today });
    expect(el.querySelector('button[aria-label="Mark as not started"]')).not.toBeNull();
    expect(el.innerHTML).toContain('line-through');
  });

  it('edit and delete actions are labelled with the task title', async () => {
    const { el } = await mount(TaskRow, { task: task(), today });
    expect(el.querySelector('a[aria-label="Edit Send meeting notes"]')).not.toBeNull();
    expect(el.querySelector('button[aria-label="Delete Send meeting notes"]')).not.toBeNull();
  });
});

describe('task-form (TR-F11)', () => {
  function field(el: HTMLElement, label: string): HTMLInputElement {
    const labelEl = Array.from(el.querySelectorAll('label')).find((l) =>
      l.textContent?.includes(label),
    );
    return el.querySelector(`#${labelEl?.htmlFor}`) as HTMLInputElement;
  }

  function type(input: HTMLInputElement | HTMLTextAreaElement, value: string) {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    input.dispatchEvent(new Event('blur'));
  }

  it('AC-10 creates with trimmed values and the default status', async () => {
    const { fixture, el } = await mount(TaskForm, { today, mode: 'create' });
    const saved: TaskFormValue[] = [];
    fixture.componentInstance.save.subscribe((v: TaskFormValue) => saved.push(v));

    type(field(el, 'Title'), '  Book flights  ');
    type(field(el, 'Due date'), '2026-12-15');
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(saved).toEqual([
      { title: 'Book flights', description: null, status: 'notStarted', dueDate: '2026-12-15' },
    ]);
  });

  it('AC-11 an empty title and a past due date block the submit and show field errors', async () => {
    const { fixture, el } = await mount(TaskForm, { today, mode: 'create' });
    const saved: TaskFormValue[] = [];
    fixture.componentInstance.save.subscribe((v: TaskFormValue) => saved.push(v));

    type(field(el, 'Due date'), '2026-12-01');
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(saved).toEqual([]);
    expect(el.textContent).toContain('Title is required.');
    expect(el.textContent).toContain('Due date must be today or later.');
    expect(document.activeElement).toBe(field(el, 'Title'));
  });

  it('BR-T-08 editing keeps an unchanged past due date valid', async () => {
    const { fixture, el } = await mount(TaskForm, {
      today,
      mode: 'edit',
      task: task({ dueDate: '2026-12-01' }),
    });
    const saved: TaskFormValue[] = [];
    fixture.componentInstance.save.subscribe((v: TaskFormValue) => saved.push(v));

    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(saved).toHaveLength(1);
  });

  it('shows server field errors under the matching field', async () => {
    const { fixture, el } = await mount(TaskForm, { today, mode: 'create' });

    fixture.componentRef.setInput('serverErrors', {
      title: ['Title must be at most 200 characters.'],
    });
    await fixture.whenStable();

    expect(el.textContent).toContain('Title must be at most 200 characters.');
    expect(field(el, 'Title').getAttribute('aria-invalid')).toBe('true');
  });
});
