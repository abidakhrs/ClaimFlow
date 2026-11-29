import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiError, AuthService } from '../../core/services/auth.service';
import { AuthStore } from '../../core/services/auth.store';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="auth-wrap">
      <div class="card auth-card">
        <h1>Sign in to ClaimFlow</h1>
        <p class="muted">Manage and track insurance claims.</p>

        @if (error()) {
          <div class="alert error">{{ error() }}</div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()">
          <div class="form-field">
            <label for="email">Email</label>
            <input id="email" type="email" formControlName="email" autocomplete="username" />
            @if (form.controls.email.touched && form.controls.email.invalid) {
              <span class="error-text">Enter a valid email address.</span>
            }
          </div>
          <div class="form-field">
            <label for="password">Password</label>
            <input id="password" type="password" formControlName="password" autocomplete="current-password" />
            @if (form.controls.password.touched && form.controls.password.invalid) {
              <span class="error-text">Password is required.</span>
            }
          </div>
          <button class="btn" type="submit" [disabled]="loading()">
            {{ loading() ? 'Signing in…' : 'Sign in' }}
          </button>
        </form>

        <p class="muted">No account? <a routerLink="/register">Register</a></p>

        <div class="demo">
          <strong>Demo accounts</strong> (password <code>Passw0rd!</code>)
          <ul>
            <li>claimant&#64;claimflow.local — Claimant</li>
            <li>officer&#64;claimflow.local — Officer</li>
            <li>manager&#64;claimflow.local — Manager</li>
          </ul>
        </div>
      </div>
    </div>
  `,
  styles: [
    `
      .auth-wrap { display: flex; justify-content: center; padding-top: 60px; }
      .auth-card { width: 100%; max-width: 420px; }
      .demo { margin-top: 20px; font-size: 13px; border-top: 1px solid #e5e7eb; padding-top: 14px; }
      .demo ul { margin: 8px 0 0; padding-left: 18px; }
      .demo li { margin-bottom: 2px; }
    `
  ]
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.loading.set(true);
    this.error.set(null);
    this.auth.login(this.form.getRawValue()).subscribe({
      next: (res) => {
        this.auth.apply(res);
        void this.router.navigate([this.store.homeRoute()]);
      },
      error: (err: ApiError) => {
        this.error.set(err.message);
        this.loading.set(false);
      }
    });
  }
}
