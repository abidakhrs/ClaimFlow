import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClaimSummary } from '../../../core/models/models';
import { ZarPipe } from '../../pipes/zar.pipe';
import { StatusBadgeComponent } from '../status-badge/status-badge.component';

@Component({
  selector: 'app-claim-table',
  standalone: true,
  imports: [RouterLink, DatePipe, ZarPipe, StatusBadgeComponent],
  template: `
    <table class="data-table">
      <thead>
        <tr>
          <th>Reference</th>
          <th>Title</th>
          <th>Type</th>
          <th>Status</th>
          <th>Estimated</th>
          <th>Officer</th>
          <th>Submitted</th>
          <th></th>
        </tr>
      </thead>
      <tbody>
        @for (claim of claims(); track claim.id) {
          <tr>
            <td><strong>{{ claim.reference }}</strong></td>
            <td>{{ claim.title }}</td>
            <td>{{ claim.type }}</td>
            <td><app-status-badge [status]="claim.status" /></td>
            <td>{{ claim.estimatedAmount | zar }}</td>
            <td>{{ claim.assignedOfficerName || '—' }}</td>
            <td>{{ claim.createdAt | date: 'yyyy-MM-dd' }}</td>
            <td class="actions">
              <a [routerLink]="['/claims', claim.id]">Open</a>
              @if (showPickUp() && !claim.assignedOfficerName) {
                <button type="button" class="link" (click)="pickUp.emit(claim)">Pick up</button>
              }
            </td>
          </tr>
        } @empty {
          <tr><td colspan="8" class="empty">{{ emptyText() }}</td></tr>
        }
      </tbody>
    </table>
  `,
  styles: [
    `
      .actions { display: flex; gap: 12px; }
      .link { background: none; border: none; padding: 0; color: #6d28d9; cursor: pointer; font: inherit; }
      .empty { text-align: center; color: #6b7280; padding: 24px; }
    `
  ]
})
export class ClaimTableComponent {
  readonly claims = input<ClaimSummary[]>([]);
  readonly showPickUp = input(false);
  readonly emptyText = input('No claims found.');
  readonly pickUp = output<ClaimSummary>();
}
