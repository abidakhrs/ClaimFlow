import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiError } from '../../core/services/auth.service';
import { AuthStore } from '../../core/services/auth.store';
import { ClaimService } from '../../core/services/claim.service';
import { UserService } from '../../core/services/user.service';
import { ClaimDetail, OfficerOption, STATUS_LABELS } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ZarPipe } from '../../shared/pipes/zar.pipe';

@Component({
  selector: 'app-claim-detail',
  standalone: true,
  imports: [ReactiveFormsModule, FormsModule, StatusBadgeComponent, ZarPipe, DatePipe, DecimalPipe, RouterLink],
  template: `
    <div class="page-header">
      <div>
        <a [routerLink]="backLink()" class="muted">← Back</a>
        @if (claim(); as c) {
          <h1>{{ c.reference }} · {{ c.title }}</h1>
        } @else {
          <h1>Claim</h1>
        }
      </div>
      @if (claim(); as c) {
        <app-status-badge [status]="c.status" />
      }
    </div>

    @if (error()) { <div class="alert error">{{ error() }}</div> }
    @if (message()) { <div class="alert success">{{ message() }}</div> }

    @if (claim(); as c) {
      <div class="grid cols-2">
        <div>
          <div class="card">
            <h2>Claim details</h2>
            <dl class="kv">
              <dt>Reference</dt><dd>{{ c.reference }}</dd>
              <dt>Type</dt><dd>{{ c.type }}</dd>
              <dt>Status</dt><dd>{{ labels[c.status] }}</dd>
              <dt>Claimant</dt><dd>{{ c.claimantName }}</dd>
              <dt>Assigned officer</dt><dd>{{ c.assignedOfficerName || 'Unassigned' }}</dd>
              <dt>Incident date</dt><dd>{{ c.incidentDate | date: 'yyyy-MM-dd' }}</dd>
              <dt>Location</dt><dd>{{ c.incidentLocation }}</dd>
              <dt>Estimated amount</dt><dd><strong>{{ c.estimatedAmount | zar }}</strong></dd>
              <dt>Submitted</dt><dd>{{ c.createdAt | date: 'medium' }}</dd>
              @if (c.decidedAt) { <dt>Decided</dt><dd>{{ c.decidedAt | date: 'medium' }}</dd> }
              @if (c.settledAt) { <dt>Settled</dt><dd>{{ c.settledAt | date: 'medium' }}</dd> }
            </dl>
            <h3 style="margin-top:18px">Description</h3>
            <p>{{ c.description }}</p>
            @if (c.currentReviewRemarks) {
              <h3>Decision remarks</h3>
              <p>{{ c.currentReviewRemarks }}</p>
            }
          </div>

          <div class="card">
            <h2>Documents</h2>
            <table class="data-table">
              <thead><tr><th>File</th><th>Size</th><th>Uploaded</th><th></th></tr></thead>
              <tbody>
                @for (d of c.documents; track d.id) {
                  <tr>
                    <td>{{ d.fileName }}</td>
                    <td>{{ (d.sizeBytes / 1024) | number: '1.0-0' }} KB</td>
                    <td>{{ d.uploadedAt | date: 'yyyy-MM-dd' }}</td>
                    <td><button type="button" class="link" (click)="download(d.id, d.fileName)">Download</button></td>
                  </tr>
                } @empty {
                  <tr><td colspan="4" class="muted">No documents uploaded.</td></tr>
                }
              </tbody>
            </table>

            @if (canUpload()) {
              <div class="row" style="margin-top:14px; align-items:center">
                <input type="file" (change)="onFileSelected($event)" />
                <button class="btn sm" type="button" [disabled]="!selectedFile || uploading()" (click)="upload()">
                  {{ uploading() ? 'Uploading…' : 'Upload' }}
                </button>
              </div>
              <p class="muted">Allowed: PDF, JPG, PNG, DOC, DOCX (max 10 MB).</p>
            }
          </div>

          <div class="card">
            <h2>Information requests</h2>
            @for (r of c.informationRequests; track r.id) {
              <div class="request">
                <p><strong>Officer request:</strong> {{ r.message }}</p>
                @if (r.response) {
                  <p><strong>Your response:</strong> {{ r.response }}</p>
                } @else {
                  <p class="muted">Awaiting response.</p>
                  @if (isClaimant() && c.status === 'AdditionalInformationRequired') {
                    <form [formGroup]="responseForm" (ngSubmit)="respond(r.id)">
                      <div class="form-field">
                        <textarea formControlName="response" rows="3" placeholder="Provide the requested information."></textarea>
                      </div>
                      <button class="btn sm" type="submit" [disabled]="responseForm.invalid || busy()">Send response</button>
                    </form>
                  }
                }
              </div>
            } @empty {
              <p class="muted">No information has been requested.</p>
            }
          </div>
        </div>

        <div>
          <div class="card">
            <h2>Actions</h2>
            @if (isOfficer()) {
              @if (!isMyClaim() && !c.assignedOfficerId && c.status !== 'Rejected' && c.status !== 'Settled') {
                <button class="btn" [disabled]="busy()" (click)="pickUp()">Pick up claim</button>
              }
              @if (isMyClaim()) {
                <div class="action-list">
                  @if (c.status === 'Submitted') {
                    <button class="btn" [disabled]="busy()" (click)="startReview()">Start review</button>
                  }
                  @if (c.status === 'UnderReview' || c.status === 'AdditionalInformationRequired') {
                    <form [formGroup]="infoForm" (ngSubmit)="requestInfo()" class="action-block">
                      <h3>Request information</h3>
                      <div class="form-field">
                        <textarea formControlName="message" rows="3" placeholder="What do you need from the claimant?"></textarea>
                      </div>
                      <button class="btn sm" type="submit" [disabled]="infoForm.invalid || busy()">Request info</button>
                    </form>
                    <form [formGroup]="decisionForm" (ngSubmit)="decide()" class="action-block">
                      <h3>Make a decision</h3>
                      <div class="form-field">
                        <label for="decision">Decision</label>
                        <select id="decision" formControlName="decision">
                          <option value="Approve">Approve</option>
                          <option value="Reject">Reject</option>
                        </select>
                      </div>
                      <div class="form-field">
                        <label for="remarks">Remarks</label>
                        <textarea id="remarks" formControlName="remarks" rows="3"></textarea>
                      </div>
                      <button class="btn sm" type="submit" [disabled]="decisionForm.invalid || busy()">Submit decision</button>
                    </form>
                  }
                  @if (c.status === 'Approved') {
                    <button class="btn success" [disabled]="busy()" (click)="settle()">Settle claim</button>
                  }
                </div>
              } @else if (c.assignedOfficerId) {
                <p class="muted">This claim is assigned to {{ c.assignedOfficerName }}.</p>
              }
            }

            @if (isManager()) {
              @if (c.status !== 'Rejected' && c.status !== 'Settled') {
                <form (ngSubmit)="assign()" #assignForm="ngForm">
                  <div class="form-field">
                    <label for="officer">Assign to officer</label>
                    <select id="officer" name="officer" [(ngModel)]="selectedOfficerId">
                      <option value="">Select officer…</option>
                      @for (o of officers(); track o.id) {
                        <option [value]="o.id">{{ o.fullName }}</option>
                      }
                    </select>
                  </div>
                  <button class="btn sm" type="submit" [disabled]="!selectedOfficerId || busy()">Assign</button>
                </form>
              }
              @if (c.status === 'Approved') {
                <button class="btn success" style="margin-top:12px" [disabled]="busy()" (click)="settle()">Settle claim</button>
              }
            }
          </div>

          <div class="card">
            <h2>Status history</h2>
            <ul class="timeline">
              @for (h of c.statusHistory; track $index) {
                <li>
                  <strong>{{ labels[h.toStatus] }}</strong>
                  @if (h.fromStatus) { <span class="muted"> (from {{ labels[h.fromStatus] }})</span> }
                  <div class="muted">{{ h.changedAt | date: 'medium' }}</div>
                  @if (h.remarks) { <div>{{ h.remarks }}</div> }
                </li>
              }
            </ul>
          </div>

          @if (c.assignmentHistory.length) {
            <div class="card">
              <h2>Assignment history</h2>
              <ul class="timeline">
                @for (a of c.assignmentHistory; track $index) {
                  <li>
                    <strong>{{ a.action }}</strong>
                    <div class="muted">{{ a.performedAt | date: 'medium' }}</div>
                  </li>
                }
              </ul>
            </div>
          }
        </div>
      </div>
    } @else if (!error()) {
      <p class="muted">Loading claim…</p>
    }
  `,
  styles: [
    `
      .action-list { display: flex; flex-direction: column; gap: 12px; }
      .action-block { border-top: 1px solid #e5e7eb; padding-top: 12px; }
      .action-block h3 { font-size: 15px; }
      .request { border-bottom: 1px solid #e5e7eb; padding: 10px 0; }
      .request:last-child { border-bottom: none; }
      .link { background: none; border: none; padding: 0; color: #6d28d9; cursor: pointer; font: inherit; }
    `
  ]
})
export class ClaimDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(ClaimService);
  private readonly users = inject(UserService);
  private readonly store = inject(AuthStore);
  private readonly fb = inject(FormBuilder);

  readonly labels = STATUS_LABELS;
  readonly claim = signal<ClaimDetail | null>(null);
  readonly officers = signal<OfficerOption[]>([]);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly busy = signal(false);
  readonly uploading = signal(false);
  readonly selectedFile = signal<File | null>(null);

  selectedOfficerId = '';

  readonly infoForm = this.fb.nonNullable.group({
    message: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(2000)]]
  });
  readonly decisionForm = this.fb.nonNullable.group({
    decision: ['Approve' as 'Approve' | 'Reject', [Validators.required]],
    remarks: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(2000)]]
  });
  readonly responseForm = this.fb.nonNullable.group({
    response: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(2000)]]
  });

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    this.load(id);
    if (this.isManager()) {
      this.users.officers().subscribe({ next: (o) => this.officers.set(o) });
    }
  }

  isClaimant(): boolean { return this.store.hasRole('Claimant'); }
  isOfficer(): boolean { return this.store.hasRole('Officer'); }
  isManager(): boolean { return this.store.hasRole('Manager'); }
  isMyClaim(): boolean {
    const c = this.claim();
    const user = this.store.user();
    return !!c && !!user && c.assignedOfficerId === user.id;
  }
  canUpload(): boolean {
    const c = this.claim();
    if (!c) return false;
    if (c.status === 'Rejected' || c.status === 'Settled') return false;
    return this.isClaimant() || this.isOfficer() || this.isManager();
  }
  backLink(): string {
    if (this.isManager()) return '/manager/claims';
    if (this.isOfficer()) return '/officer/workload';
    return '/claimant';
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile.set(input.files && input.files.length ? input.files[0] : null);
  }

  upload(): void {
    const c = this.claim();
    const file = this.selectedFile();
    if (!c || !file) return;
    this.uploading.set(true);
    this.error.set(null);
    this.service.uploadDocument(c.id, file).subscribe({
      next: () => {
        this.uploading.set(false);
        this.selectedFile.set(null);
        this.message.set('Document uploaded.');
        this.load(c.id);
      },
      error: (err: ApiError) => {
        this.uploading.set(false);
        this.error.set(err.message);
      }
    });
  }

  download(documentId: number, fileName: string): void {
    const c = this.claim();
    if (!c) return;
    this.service.downloadDocument(c.id, documentId).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName;
        a.click();
        URL.revokeObjectURL(url);
      },
      error: () => this.error.set('Unable to download document.')
    });
  }

  private run(action: (id: number) => import('rxjs').Observable<ClaimDetail>, success: string): void {
    const c = this.claim();
    if (!c) return;
    this.busy.set(true);
    this.error.set(null);
    this.message.set(null);
    action(c.id).subscribe({
      next: (detail) => {
        this.claim.set(detail);
        this.message.set(success);
        this.busy.set(false);
      },
      error: (err: ApiError) => {
        this.error.set(err.message);
        this.busy.set(false);
      }
    });
  }

  pickUp(): void { this.run((id) => this.service.pickUp(id), 'Claim picked up.'); }
  startReview(): void { this.run((id) => this.service.startReview(id), 'Review started.'); }
  settle(): void { this.run((id) => this.service.settle(id), 'Claim settled.'); }

  requestInfo(): void {
    if (this.infoForm.invalid) return;
    const msg = this.infoForm.getRawValue().message;
    this.run((id) => this.service.requestInformation(id, msg), 'Information requested.');
    this.infoForm.reset({ message: '' });
  }

  decide(): void {
    if (this.decisionForm.invalid) return;
    const { decision, remarks } = this.decisionForm.getRawValue();
    this.run((id) => this.service.decide(id, decision, remarks), 'Decision recorded.');
  }

  respond(requestId: number): void {
    if (this.responseForm.invalid) return;
    const response = this.responseForm.getRawValue().response;
    this.run((id) => this.service.respond(id, requestId, response), 'Response submitted.');
    this.responseForm.reset({ response: '' });
  }

  assign(): void {
    if (!this.selectedOfficerId) return;
    const officerId = this.selectedOfficerId;
    this.run((id) => this.service.assign(id, officerId), 'Claim assigned.');
  }

  private load(id: number): void {
    this.error.set(null);
    this.service.get(id).subscribe({
      next: (c) => this.claim.set(c),
      error: (err: ApiError) => this.error.set(err.message)
    });
  }
}
