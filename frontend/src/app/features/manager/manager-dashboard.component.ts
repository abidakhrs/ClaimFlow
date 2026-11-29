import { Component, OnInit, inject, signal } from '@angular/core';
import { ReportingService } from '../../core/services/reporting.service';
import { LiabilityExposure, OfficerWorkload, OutstandingSummary } from '../../core/models/models';
import { ZarPipe } from '../../shared/pipes/zar.pipe';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ClaimStatus } from '../../core/models/models';

@Component({
  selector: 'app-manager-dashboard',
  standalone: true,
  imports: [ZarPipe, StatusBadgeComponent],
  template: `
    <div class="page-header">
      <div>
        <h1>Management dashboard</h1>
        <p class="muted">Outstanding claims, workload and liability exposure.</p>
      </div>
    </div>

    @if (error()) {
      <div class="alert error">{{ error() }}</div>
    }

    @if (exposure(); as exp) {
      <div class="grid cols-4" style="margin-bottom:20px">
        <div class="stat">
          <div class="label">Outstanding claims</div>
          <div class="value">{{ exp.outstandingClaimCount }}</div>
        </div>
        <div class="stat">
          <div class="label">Estimated liability</div>
          <div class="value">{{ exp.totalExposure | zar }}</div>
        </div>
        <div class="stat">
          <div class="label">Awaiting pickup</div>
          <div class="value">{{ summary()?.awaitingPickupCount ?? 0 }}</div>
        </div>
        <div class="stat">
          <div class="label">Awaiting claimant info</div>
          <div class="value">{{ summary()?.awaitingClaimantInfoCount ?? 0 }}</div>
        </div>
      </div>

      <div class="alert info">{{ exp.note }}</div>
    }

    <div class="grid cols-2">
      <div class="card">
        <h2>Claims by status (outstanding)</h2>
        <table class="data-table">
          <thead><tr><th>Status</th><th>Count</th><th>Estimated</th></tr></thead>
          <tbody>
            @for (row of summary()?.byStatus ?? []; track row.status) {
              <tr>
                <td><app-status-badge [status]="asStatus(row.status)" /></td>
                <td>{{ row.count }}</td>
                <td>{{ row.estimatedAmount | zar }}</td>
              </tr>
            } @empty {
              <tr><td colspan="3" class="muted">No outstanding claims.</td></tr>
            }
          </tbody>
        </table>
      </div>

      <div class="card">
        <h2>Officer workload</h2>
        <table class="data-table">
          <thead>
            <tr>
              <th>Officer</th><th>Assigned</th><th>In review</th><th>Info required</th><th>Exposure</th>
            </tr>
          </thead>
          <tbody>
            @for (o of workload(); track o.officerId) {
              <tr>
                <td>{{ o.officerName }}</td>
                <td>{{ o.totalAssigned }}</td>
                <td>{{ o.underReview }}</td>
                <td>{{ o.additionalInformationRequired }}</td>
                <td>{{ o.assignedExposure | zar }}</td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="muted">No officers found.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `
})
export class ManagerDashboardComponent implements OnInit {
  private readonly reports = inject(ReportingService);

  readonly exposure = signal<LiabilityExposure | null>(null);
  readonly summary = signal<OutstandingSummary | null>(null);
  readonly workload = signal<OfficerWorkload[]>([]);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.reports.liabilityExposure().subscribe({
      next: (e) => this.exposure.set(e),
      error: () => this.error.set('Unable to load liability exposure.')
    });
    this.reports.outstanding().subscribe({
      next: (s) => this.summary.set(s),
      error: () => this.error.set('Unable to load outstanding summary.')
    });
    this.reports.officerWorkload().subscribe({
      next: (w) => this.workload.set(w),
      error: () => this.error.set('Unable to load officer workload.')
    });
  }

  asStatus(value: string): ClaimStatus {
    return value as ClaimStatus;
  }
}
