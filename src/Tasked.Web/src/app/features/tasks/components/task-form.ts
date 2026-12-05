import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  booleanAttribute,
  computed,
  effect,
  input,
  linkedSignal,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
} from '@angular/forms';
import { type Params, RouterLink } from '@angular/router';
import type { Task, TaskDraft, TaskStatus } from '../../../core/api/api-types';
import { TkButton } from '../../../shared/ui/button';
import { TkControl } from '../../../shared/ui/control';
import { TkField } from '../../../shared/ui/field';
import { TkSelectBox } from '../../../shared/ui/select-box';
import type { IsoDate } from '../../../shared/utils/dates';
import { STATUS_OPTIONS } from './status-badge';

export type TaskFormValue = TaskDraft;
export type FieldErrors = Readonly<Record<string, readonly string[]>>;

const TITLE_MAX = 200;
const DESCRIPTION_MAX = 2000;
const FIELDS = ['title', 'description', 'status', 'dueDate'] as const;
type FieldName = (typeof FIELDS)[number];

/**
 * New and edit task form (design.md § 3 Task form, TR-F11). Client checks mirror BR-T-01..08;
 * server field errors (ProblemDetails `errors`) show under the same fields until that field changes.
 */
@Component({
  selector: 'tk-task-form',
  imports: [ReactiveFormsModule, RouterLink, TkButton, TkControl, TkField, TkSelectBox],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="form" novalidate class="flex flex-col gap-5" (ngSubmit)="submit()">
      <tk-field label="Title" required [error]="errorFor('title')">
        <input
          #title
          tk-input
          type="text"
          formControlName="title"
          autocomplete="off"
          [maxlength]="titleMax"
        />
      </tk-field>
      <tk-field
        label="Description"
        [error]="errorFor('description')"
        [counter]="descriptionLength()"
        [max]="descriptionMax"
      >
        <textarea #description tk-textarea rows="4" formControlName="description"></textarea>
      </tk-field>
      <div class="grid gap-5 sm:grid-cols-2">
        <tk-field label="Status" [error]="errorFor('status')">
          <tk-select-box>
            <select #status tk-select formControlName="status">
              @for (option of statusOptions; track option.value) {
                <option [value]="option.value">{{ option.label }}</option>
              }
            </select>
          </tk-select-box>
        </tk-field>
        <tk-field label="Due date" required [error]="errorFor('dueDate')">
          <input #dueDate tk-input type="date" formControlName="dueDate" [attr.min]="minDate()" />
        </tk-field>
      </div>
      <div class="flex flex-col-reverse gap-2 pt-1 md:flex-row md:items-center">
        <div class="md:mr-auto"><ng-content select="[tk-form-start]" /></div>
        <a tk-button routerLink="/tasks" [queryParams]="cancelQuery()">Cancel</a>
        <button
          tk-button
          variant="primary"
          type="submit"
          [loading]="saving()"
          [disabled]="saving()"
        >
          {{ mode() === 'create' ? 'Create task' : 'Save changes' }}
        </button>
      </div>
    </form>
  `,
})
export class TaskForm {
  readonly today = input.required<IsoDate>();
  readonly mode = input<'create' | 'edit'>('create');
  readonly task = input<Task | null>(null);
  readonly serverErrors = input<FieldErrors | null>(null);
  readonly saving = input(false, { transform: booleanAttribute });
  readonly cancelQuery = input<Params | null>(null);
  readonly save = output<TaskFormValue>();

  protected readonly titleMax = TITLE_MAX;
  protected readonly descriptionMax = DESCRIPTION_MAX;
  protected readonly statusOptions = STATUS_OPTIONS;

  protected readonly form = new FormGroup({
    title: new FormControl('', { nonNullable: true, validators: (c) => this.titleRule(c) }),
    description: new FormControl('', {
      nonNullable: true,
      validators: (c) => this.descriptionRule(c),
    }),
    status: new FormControl<TaskStatus>('notStarted', { nonNullable: true }),
    dueDate: new FormControl('', { nonNullable: true, validators: (c) => this.dueDateRule(c) }),
  });

  /** Bumps on every form event, so signal-based views see value, touched and status changes. */
  readonly #events = toSignal(this.form.events);
  readonly #submitted = signal(false);
  /** Server errors, cleared field by field as the user edits. */
  readonly #server = linkedSignal(
    () => ({ ...(this.serverErrors() ?? {}) }) as Record<string, readonly string[]>,
  );

  protected readonly descriptionLength = computed(() => {
    this.#events();
    return this.form.controls.description.value.length;
  });

  /** For edits, a past date is allowed only while it is unchanged (BR-T-08), so `min` is dropped. */
  protected readonly minDate = computed(() => {
    const original = this.task()?.dueDate;
    return this.mode() === 'edit' && original !== undefined && original < this.today()
      ? null
      : this.today();
  });

  private readonly titleInput = viewChild.required<ElementRef<HTMLElement>>('title');
  private readonly descriptionInput = viewChild.required<ElementRef<HTMLElement>>('description');
  private readonly statusInput = viewChild.required<ElementRef<HTMLElement>>('status');
  private readonly dueDateInput = viewChild.required<ElementRef<HTMLElement>>('dueDate');
  readonly #inputs = {
    title: this.titleInput,
    description: this.descriptionInput,
    status: this.statusInput,
    dueDate: this.dueDateInput,
  };

  constructor() {
    effect(() => {
      const task = this.task();
      if (task) {
        this.form.reset({
          title: task.title,
          description: task.description ?? '',
          status: task.status,
          dueDate: task.dueDate,
        });
        this.#submitted.set(false);
      }
    });

    for (const name of FIELDS) {
      this.form.controls[name].valueChanges.subscribe(() => {
        if (this.#server()[name]) {
          this.#server.update((errors) =>
            Object.fromEntries(Object.entries(errors).filter(([key]) => key !== name)),
          );
        }
      });
    }
  }

  protected errorFor(name: FieldName): string | null {
    this.#events();
    const server = this.#server()[name]?.[0];
    if (server) {
      return server;
    }

    const control = this.form.controls[name];
    if (!control.invalid || !(control.touched || this.#submitted())) {
      return null;
    }
    return (Object.values(control.errors ?? {})[0] as string | undefined) ?? null;
  }

  protected submit(): void {
    this.#submitted.set(true);
    this.form.markAllAsTouched();
    const invalid = FIELDS.find((name) => this.form.controls[name].invalid);
    if (invalid) {
      this.#inputs[invalid]().nativeElement.focus();
      return;
    }

    const value = this.form.getRawValue();
    this.save.emit({
      title: value.title.trim(),
      description: value.description.trim() === '' ? null : value.description,
      status: value.status,
      dueDate: value.dueDate,
    });
  }

  private titleRule(control: AbstractControl<string>): ValidationErrors | null {
    const title = control.value.trim();
    if (title === '') {
      return { message: 'Title is required.' };
    }
    return title.length > TITLE_MAX
      ? { message: `Title must be at most ${TITLE_MAX} characters.` }
      : null;
  }

  private descriptionRule(control: AbstractControl<string>): ValidationErrors | null {
    return control.value.length > DESCRIPTION_MAX
      ? { message: `Description must be at most ${DESCRIPTION_MAX} characters.` }
      : null;
  }

  private dueDateRule(control: AbstractControl<string>): ValidationErrors | null {
    const due = control.value;
    if (due === '') {
      return { message: 'Due date is required.' };
    }

    const unchanged = this.mode() === 'edit' && due === this.task()?.dueDate;
    return !unchanged && due < this.today()
      ? { message: 'Due date must be today or later.' }
      : null;
  }
}
