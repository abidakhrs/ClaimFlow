import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiError } from '../../core/services/auth.service';
import { ClaimService } from '../../core/services/claim.service';
import { ClaimSummary } from '../../core/models/models';
import { ClaimTableComponent } from '../../shared/components/claim-table/claim-table.component';

@Component({
  selector: 'app-officer-queue',
  standalone: true,
  imports: [ClaimTableComponent],
  template: `
    <div class="page-header">
      <div>
        <h1>Incoming claim queue</h1>
        <p class="muted">Unassigned claims waiting to be picked up.</p>
      </div>
    </div>

    @if (error()) {
      <div class="alert error">{{ error() }}</div>
    }
    @if (message()) {
      <div class="alert success">{{ message() }}</div>
    }

    <div class="card">
      @if (loading()) {
        <p class="muted">Loading queue…</p>
      } @else {
        <app-claim-table
          [claims]="claims()"
          [showPickUp]="true"
          emptyText="The queue is empty. Well done!"
          (pickUp)="pickUp($event)" />
        @if (page().totalPages > 1) {
          <div class="pager">
            <button class="btn sm" [disabled]="page().page <= 1" (click)="load(page().page - 1)">Previous</button>
            <span>Page {{ page().page }} of {{ page().totalPages }}</span>
            <button class="btn sm" [disabled]="page().page >= page().totalPages" (click)="load(page().page + 1)">Next</button>
          </div>
        }
      }
    </div>
  `
})
export class OfficerQueueComponent implements OnInit {
  private readonly service = inject(ClaimService);
  private readonly router = inject(Router);

  readonly claims = signal<ClaimSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly page = signal({ page: 1, totalPages: 1 });

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    this.loading.set(true);
    this.error.set(null);
    this.service.queue(page).subscribe({
      next: (res) => {
        this.claims.set(res.items);
        this.page.set({ page: res.page, totalPages: res.totalPages });
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load the queue.');
        this.loading.set(false);
      }
    });
  }

  pickUp(claim: ClaimSummary): void {
    this.error.set(null);
    this.message.set(null);
    this.service.pickUp(claim.id).subscribe({
      next: (detail) => {
        void this.router.navigate(['/claims', detail.id]);
      },
      error: (err: ApiError) => {
        this.error.set(err.message);
        this.load(this.page().page);
      }
    });
  }
}
