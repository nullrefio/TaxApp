import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

/** Adds the bearer token to API calls and signs the filer out when the API rejects it. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const token = auth.accessToken;
  const authorized =
    token && request.url.startsWith('/api/')
      ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      const isAuthCall = request.url.endsWith('/account/token') || request.url.endsWith('/account');
      const rejected =
        error instanceof HttpErrorResponse && (error.status === 401 || error.status === 403);
      // A wrong password on sign-in is a 401 too; that page shows the message instead of signing out.
      if (rejected && token && !(isAuthCall && request.method === 'POST')) auth.signOut();
      return throwError(() => error);
    }),
  );
};
