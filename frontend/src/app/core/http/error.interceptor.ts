import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ToastService } from '../../shared/toast.service';
import { AuthService } from '../auth/auth.service';
import { LOGIN_URL } from '../auth/auth.interceptor';
import { toProblem } from './problem-details';

/**
 * Handles the errors that are the same everywhere. The 400 and 409 (and any other response with
 * a ProblemDetails) go on to the component, which shows them in context. The error is always rethrown.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const toast = inject(ToastService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && req.url.startsWith('/api')) {
        if (error.status === 401 && req.url !== LOGIN_URL) {
          auth.expire();
        } else if (error.status === 403) {
          toast.error('No tienes permiso para esta acción');
        } else if ((error.status === 0 || error.status >= 500) && !toProblem(error)) {
          toast.error('No se pudo conectar con el servidor');
        }
      }
      return throwError(() => error);
    }),
  );
};
