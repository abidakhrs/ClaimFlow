import { Component, computed, input } from '@angular/core';
import { ClaimStatus, STATUS_LABELS } from '../../../core/models/models';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `<span class="badge" [class]="cssClass()">{{ label() }}</span>`,
  styles: [
    `
      .badge {
        display: inline-block;
        padding: 2px 10px;
        border-radius: 999px;
        font-size: 12px;
        font-weight: 600;
        white-space: nowrap;
      }
      .submitted { background: #e0e7ff; color: #3730a3; }
      .under-review { background: #fef3c7; color: #92400e; }
      .info-required { background: #fee2e2; color: #991b1b; }
      .approved { background: #dcfce7; color: #166534; }
      .rejected { background: #f3f4f6; color: #4b5563; }
      .settled { background: #d1fae5; color: #065f46; }
    `
  ]
})
export class StatusBadgeComponent {
  readonly status = input.required<ClaimStatus>();
  readonly label = computed(() => STATUS_LABELS[this.status()]);
  readonly cssClass = computed(() =>
    this.status()
      .replace(/([A-Z])/g, '-$1')
      .toLowerCase()
      .replace(/^-/, '')
  );
}
