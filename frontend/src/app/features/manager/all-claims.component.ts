import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ClaimService } from '../../core/services/claim.service';
import {
  ClaimStatus,
  ClaimSummary,
  ClaimType,
  STATUS_LABELS,
  STATUS_ORDER
} from '../../core/models/models';
import { ClaimTableComponent } from '../../shared/components/claim-table/claim-table.component';

@Component({
  selector: 'app-all-claims',
  standalone: true,
  imports: [ClaimTableComponent, FormsModule],
  template: `
    <div class="page-header">
      <div>
        <h1>All claims</h1>
        <p class="muted">Browse and filter every claim in the system.</p>
      </div>
    </div>

    <div class="filters">
      <div class="form-field" style="margin:0">
        <label for="status">Status</label>
        <select id="status" [(ngModel)]="status" (ngModelChange)="load(1)">
          <option value="">All</option>
          @for (s of statuses; track s) {
            <option [value]="s">{{ labels[s] }}</option>
          }
        </select>
      </div>
      <div class="form-field" style="margin:0">
        <label for="type">Type</label>
        <select id="type" [(ngModel)]="type" (ngModelChange)="load(1)">
          <option value="">All</option>
          <option value="Motor">Motor</option>
          <option value="Property">Property</option>
        </select>
      </div>
    </div>

    @if (error()) {
      <div class="alert error">{{ error() }}</div>
    }

    <div class="card">
      @if (loading()) {
        <p class="muted">Loading claims…</p>
      } @else {
        <app-claim-table [claims]="claims()" />
        @if (page().totalPages > 1) {
          <div class="pager">
            <button class="btn sm" [disabled]="page().page <= 1" (click)="load(page().page - 1)">Previous</button>
            <span>Page {{ page().page }} of {{ page().totalPages }} · {{ page().total }}</span>
            <button class="btn sm" [disabled]="page().page >= page().totalPages" (click)="load(page().page + 1)">Next</button>
          </div>
        }
      }
    </div>
  `
})
export class AllClaimsComponent implements OnInit {
  private readonly service = inject(ClaimService);

  readonly statuses = STATUS_ORDER;
  readonly labels = STATUS_LABELS;
  readonly claims = signal<ClaimSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly page = signal({ page: 1, totalPages: 1, total: 0 });

  status: ClaimStatus | '' = '';
  type: ClaimType | '' = '';

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    this.loading.set(true);
    this.error.set(null);
    this.service.listAll(this.status, this.type, page).subscribe({
      next: (res) => {
        this.claims.set(res.items);
        this.page.set({ page: res.page, totalPages: res.totalPages, total: res.totalCount });
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load claims.');
        this.loading.set(false);
      }
    });
  }
}
