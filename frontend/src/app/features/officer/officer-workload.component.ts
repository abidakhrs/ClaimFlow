import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ClaimService } from '../../core/services/claim.service';
import { ClaimStatus, ClaimSummary, STATUS_LABELS, STATUS_ORDER } from '../../core/models/models';
import { ClaimTableComponent } from '../../shared/components/claim-table/claim-table.component';

@Component({
  selector: 'app-officer-workload',
  standalone: true,
  imports: [ClaimTableComponent, FormsModule],
  template: `
    <div class="page-header">
      <div>
        <h1>My workload</h1>
        <p class="muted">Claims currently assigned to you.</p>
      </div>
    </div>

    <div class="filters">
      <div class="form-field" style="margin:0">
        <label for="status">Filter by status</label>
        <select id="status" [(ngModel)]="selected" (ngModelChange)="load(1)">
          <option value="">All statuses</option>
          @for (s of statuses; track s) {
            <option [value]="s">{{ labels[s] }}</option>
          }
        </select>
      </div>
    </div>

    @if (error()) {
      <div class="alert error">{{ error() }}</div>
    }

    <div class="card">
      @if (loading()) {
        <p class="muted">Loading workload…</p>
      } @else {
        <app-claim-table [claims]="claims()" emptyText="No claims currently assigned to you." />
      }
    </div>
  `
})
export class OfficerWorkloadComponent implements OnInit {
  private readonly service = inject(ClaimService);

  readonly statuses = STATUS_ORDER;
  readonly labels = STATUS_LABELS;
  readonly claims = signal<ClaimSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  selected: ClaimStatus | '' = '';

  ngOnInit(): void {
    this.load(1);
  }

  load(_page: number): void {
    this.loading.set(true);
    this.error.set(null);
    this.service.workload(this.selected).subscribe({
      next: (res) => {
        this.claims.set(res.items);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load workload.');
        this.loading.set(false);
      }
    });
  }
}
