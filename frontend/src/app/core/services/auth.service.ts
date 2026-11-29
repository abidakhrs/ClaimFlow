import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { AuthResponse, LoginRequest, RegisterRequest, UserProfile } from '../models/models';
import { AuthStore } from './auth.store';

export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly code?: string,
    public readonly details?: Record<string, string[]>
  ) {
    super(message);
  }
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly store = inject(AuthStore);

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>('/api/auth/login', request)
      .pipe(catchError(this.toApiError));
  }

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>('/api/auth/register', request)
      .pipe(catchError(this.toApiError));
  }

  me(): Observable<UserProfile> {
    return this.http.get<UserProfile>('/api/auth/me').pipe(catchError(this.toApiError));
  }

  apply(response: AuthResponse): void {
    this.store.setSession(response.token, response.user);
  }

  logout(): void {
    this.store.clear();
  }

  private toApiError = (error: HttpErrorResponse) => {
    const body = error.error;
    const message =
      (body && typeof body === 'object' && (body.message as string)) ||
      (typeof body === 'string' && body) ||
      error.message ||
      'Unexpected error';
    return throwError(
      () => new ApiError(message, error.status, body?.error, body?.errors)
    );
  };
}
