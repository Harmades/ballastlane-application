import type { AbstractControl, FormGroup } from '@angular/forms';

/** Generic messages for Angular's built-in validators; our own validators return `{ message }`. */
const BUILT_IN: Readonly<Record<string, string>> = {
  required: 'This field is required.',
  email: 'Enter a valid email address.',
};

/**
 * TR-F11: ProblemDetails field errors go onto the matching controls as `{ server: message }`, marked touched
 * so they show at once. Angular re-runs validators on the next edit, which clears them. Returns the messages
 * that match no control.
 */
export function applyServerErrors(
  form: FormGroup,
  errors: Readonly<Record<string, readonly string[]>>,
): string[] {
  const unmatched: string[] = [];
  for (const [field, messages] of Object.entries(errors)) {
    const control = form.get(field);
    const message = messages[0];
    if (message === undefined) {
      continue;
    }

    if (control) {
      control.setErrors({ ...control.errors, server: message });
      control.markAsTouched();
    } else {
      unmatched.push(...messages);
    }
  }

  return unmatched;
}

/** The message to show under a control, or null while it is valid or not yet touched (design.md § 2 Field). */
export function errorMessage(control: AbstractControl, submitted: boolean): string | null {
  const errors = control.errors;
  if (errors === null || !(control.touched || submitted)) {
    return null;
  }

  if (typeof errors['server'] === 'string') {
    return errors['server'];
  }
  if (typeof errors['message'] === 'string') {
    return errors['message'];
  }

  const known = Object.keys(errors).find((key) => key in BUILT_IN);
  return known ? (BUILT_IN[known] ?? null) : null;
}
