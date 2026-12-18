import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthSession } from './auth-session';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthSession).accessToken();
  const session = inject(AuthSession);
  const router = inject(Router);
  const secured = token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
  return next(secured).pipe(catchError((error: unknown) => {
    if (token && error instanceof HttpErrorResponse && error.status === 401) {
      session.clear();
      void router.navigateByUrl(session.role() === 'Admin' ? '/admin/login' : '/sign-in');
    }
    return throwError(() => error);
  }));
};
