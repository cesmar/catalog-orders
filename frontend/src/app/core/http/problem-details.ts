import { HttpErrorResponse } from '@angular/common/http';
import { FormGroup } from '@angular/forms';

/** Body of the error responses of the API (RFC 9457). `errors` has camelCase keys. */
export interface ProblemDetails {
  title: string;
  status?: number;
  code?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** Returns the ProblemDetails of a failed call, or null if the response is not one. */
export function toProblem(error: unknown): ProblemDetails | null {
  if (!(error instanceof HttpErrorResponse)) {
    return null;
  }

  const body: unknown = error.error;
  return typeof body === 'object' &&
    body !== null &&
    'title' in body &&
    typeof (body as { title: unknown }).title === 'string'
    ? (body as ProblemDetails)
    : null;
}

/** Message to show: the title of the ProblemDetails (and its detail, if any), or the fallback. */
export function problemMessage(error: unknown, fallback: string): string {
  const problem = toProblem(error);
  if (!problem) {
    return fallback;
  }
  return problem.detail ? `${problem.title} ${problem.detail}` : problem.title;
}

/**
 * Shows the errors of the server under each field: the key of `errors` is the name of the control.
 * Returns the messages of the keys that match no control (for example `items[productId=5]`),
 * so the caller can show them somewhere else.
 */
export function applyServerErrors(form: FormGroup, errors: Record<string, string[]> | undefined): string[] {
  const unmatched: string[] = [];

  for (const [field, messages] of Object.entries(errors ?? {})) {
    const control = form.get(field);
    if (control) {
      control.setErrors({ server: messages.join(' ') });
      control.markAsTouched();
    } else {
      unmatched.push(...messages);
    }
  }

  return unmatched;
}

/** 400, 404 and 409 are shown by the component in context; the interceptor does not handle them. */
export function isContextError(error: unknown): error is HttpErrorResponse {
  return error instanceof HttpErrorResponse && [400, 404, 409].includes(error.status);
}
