import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiError, AuthService } from '../../core/services/auth.service';
import { AuthStore } from '../../core/services/auth.store';
import { UserRole } from '../../core/models/models';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="auth-wrap">
      <div class="card auth-card">
        <h1>Create an account</h1>

        @if (error()) {
          <div class="alert error">{{ error() }}</div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()">
          <div class="row">
            <div class="form-field" style="flex:1">
              <label for="firstName">First name</label>
              <input id="firstName" formControlName="firstName" />
            </div>
            <div class="form-field" style="flex:1">
              <label for="lastName">Last name</label>
              <input id="lastName" formControlName="lastName" />
            </div>
          </div>
          <div class="form-field">
            <label for="email">Email</label>
            <input id="email" type="email" formControlName="email" />
          </div>
          <div class="form-field">
            <label for="password">Password (min 8 characters)</label>
            <input id="password" type="password" formControlName="password" />
          </div>
          <div class="form-field">
            <label for="role">Role</label>
            <select id="role" formControlName="role">
              @for (r of roles; track r) {
                <option [value]="r">{{ r }}</option>
              }
            </select>
            <span class="muted">Demo seeding is open; in production, role assignment should be restricted.</span>
          </div>
          <button class="btn" type="submit" [disabled]="loading() || form.invalid">
            {{ loading() ? 'Creating…' : 'Create account' }}
          </button>
        </form>

        <p class="muted">Already registered? <a routerLink="/login">Sign in</a></p>
      </div>
    </div>
  `,
  styles: [
    `
      .auth-wrap { display: flex; justify-content: center; padding-top: 40px; }
      .auth-card { width: 100%; max-width: 480px; }
    `
  ]
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);

  readonly roles: UserRole[] = ['Claimant', 'Officer', 'Manager'];
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    role: ['Claimant' as UserRole, [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.loading.set(true);
    this.error.set(null);
    this.auth.register(this.form.getRawValue()).subscribe({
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
