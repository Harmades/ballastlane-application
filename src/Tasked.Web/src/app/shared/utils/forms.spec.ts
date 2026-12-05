import { FormControl, FormGroup, Validators } from '@angular/forms';
import { applyServerErrors, errorMessage } from './forms';

function form() {
  return new FormGroup({
    email: new FormControl('', { nonNullable: true }),
    password: new FormControl('', { nonNullable: true, validators: Validators.required }),
  });
}

describe('forms (TR-F11)', () => {
  it('puts server messages on the matching controls as touched `server` errors', () => {
    const f = form();
    applyServerErrors(f, { email: ['This email is already registered'] });

    expect(f.controls.email.errors).toEqual({ server: 'This email is already registered' });
    expect(f.controls.email.touched).toBe(true);
  });

  it('returns the messages that match no control, so the page can show them elsewhere', () => {
    const f = form();
    expect(applyServerErrors(f, { email: ['Taken'], other: ['Something else'] })).toEqual([
      'Something else',
    ]);
  });

  it('a server error clears once the user edits the field', () => {
    const f = form();
    applyServerErrors(f, { email: ['Taken'] });
    f.controls.email.setValue('new@example.com');
    expect(f.controls.email.errors).toBeNull();
  });

  it('errorMessage reads the server message first, then the validator message, once touched', () => {
    const f = form();
    const password = f.controls.password;
    expect(errorMessage(password, false)).toBeNull();
    expect(errorMessage(password, true)).toBe('This field is required.');

    password.setErrors({ message: 'Password must be at least 8 characters.' });
    expect(errorMessage(password, true)).toBe('Password must be at least 8 characters.');

    password.setErrors({ message: 'x', server: 'From the server' });
    expect(errorMessage(password, true)).toBe('From the server');
  });
});
