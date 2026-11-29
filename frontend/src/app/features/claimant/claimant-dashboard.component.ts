import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClaimService } from '../../core/services/claim.service';
import { ClaimSummary } from '../../core/models/models';
import { ClaimTableComponent } from '../../shared/components/claim-table/claim-table.component';

@Component({
  selector: 'app-claimant-dashboard',
  standalone: true,
  imports: [ClaimTableComponent, RouterLink],
  template: `
    <div class="page-header">
      <div>
        <h1>My Claims</h1>
        <p class="muted">Submit new claims and track their progress.</p>
      </div>
      <a class="btn" routerLink="/claimant/new">New claim</a>
    </div>

    @if (error()) {
      <div class="alert error">{{ error() }}</div>
    }

    <div class="card">
      @if (loading()) {
        <p class="muted">Loading claims…</p>
      } @else {
        <app-claim-table [claims]="claims()" emptyText="You have not submitted any claims yet." />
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
export class ClaimantDashboardComponent implements OnInit {
  private readonly service = inject(ClaimService);

  readonly claims = signal<ClaimSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly page = signal({ page: 1, totalPages: 1 });

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number): void {
    this.loading.set(true);
    this.service.mine(page).subscribe({
      next: (res) => {
        this.claims.set(res.items);
        this.page.set({ page: res.page, totalPages: res.totalPages });
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load your claims.');
        this.loading.set(false);
      }
    });
  }
}
