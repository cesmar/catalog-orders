import { inject } from '@angular/core';
import { CanActivateChildFn, CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/** Every route except /login needs a valid session. It runs on each navigation. */
export const authGuard: CanActivateFn & CanActivateChildFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const state = auth.check();
  if (state === 'valid') {
    return true;
  }

  return router.createUrlTree(['/login'], {
    queryParams: state === 'expired' ? { expired: 1 } : {},
  });
};

/** Create and edit screens are for the Admin. The Operador goes back to the product list. */
export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isAdmin() ? true : inject(Router).createUrlTree(['/products']);
};
