import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthSession } from './auth-session';

export const authGuard: CanActivateFn = () => inject(AuthSession).accessToken()
  && inject(AuthSession).role() === 'Customer'
  ? true
  : inject(Router).createUrlTree(['/sign-in']);

export const adminGuard: CanActivateFn = () => inject(AuthSession).accessToken()
  && inject(AuthSession).role() === 'Admin'
  ? true
  : inject(Router).createUrlTree(['/admin/login']);
