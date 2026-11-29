import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiError } from '../../core/services/auth.service';
import { ClaimService } from '../../core/services/claim.service';
import { ClaimType } from '../../core/models/models';

@Component({
  selector: 'app-submit-claim',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="page-header">
      <h1>Submit a claim</h1>
      <a routerLink="/claimant">Back to my claims</a>
    </div>

    @if (error()) {
      <div class="alert error">{{ error() }}</div>
    }

    <form class="card" [formGroup]="form" (ngSubmit)="submit()">
      <div class="grid cols-2">
        <div class="form-field">
          <label for="type">Claim type</label>
          <select id="type" formControlName="type">
            @for (t of types; track t) {
              <option [value]="t">{{ t }}</option>
            }
          </select>
        </div>
        <div class="form-field">
          <label for="incidentDate">Incident date</label>
          <input id="incidentDate" type="date" formControlName="incidentDate" [max]="today" />
          @if (form.controls.incidentDate.touched && form.controls.incidentDate.invalid) {
            <span class="error-text">Incident date is required and cannot be in the future.</span>
          }
        </div>
      </div>

      <div class="form-field">
        <label for="title">Title</label>
        <input id="title" formControlName="title" maxlength="200" placeholder="Short summary of the claim" />
      </div>

      <div class="form-field">
        <label for="description">Description</label>
        <textarea id="description" formControlName="description" rows="5" maxlength="4000"
          placeholder="Describe what happened, the damage caused and any other relevant details."></textarea>
        @if (form.controls.description.touched && form.controls.description.invalid) {
          <span class="error-text">Please provide at least 10 characters.</span>
        }
      </div>

      <div class="grid cols-2">
        <div class="form-field">
          <label for="incidentLocation">Incident location</label>
          <input id="incidentLocation" formControlName="incidentLocation" maxlength="300" />
        </div>
        <div class="form-field">
          <label for="estimatedAmount">Estimated amount (MYR)</label>
          <input id="estimatedAmount" type="number" min="1" step="0.01" formControlName="estimatedAmount" />
          @if (form.controls.estimatedAmount.touched && form.controls.estimatedAmount.invalid) {
            <span class="error-text">Enter an amount greater than zero.</span>
          }
        </div>
      </div>

      <div class="row end">
        <button class="btn" type="submit" [disabled]="loading()">
          {{ loading() ? 'Submitting…' : 'Submit claim' }}
        </button>
      </div>
    </form>
  `
})
export class SubmitClaimComponent {
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(ClaimService);
  private readonly router = inject(Router);

  readonly types: ClaimType[] = ['Motor', 'Property'];
  readonly today = new Date().toISOString().slice(0, 10);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    type: ['Motor' as ClaimType, [Validators.required]],
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(4000)]],
    incidentDate: ['', [Validators.required]],
    incidentLocation: ['', [Validators.required, Validators.maxLength(300)]],
    estimatedAmount: [0, [Validators.required, Validators.min(1)]]
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.loading.set(true);
    this.error.set(null);

    this.service
      .submit({
        ...raw,
        incidentDate: new Date(raw.incidentDate).toISOString()
      })
      .subscribe({
        next: (claim) => {
          void this.router.navigate(['/claims', claim.id]);
        },
        error: (err: ApiError) => {
          this.error.set(err.message);
          this.loading.set(false);
        }
      });
  }
}
