import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { ApiError } from './auth.service';
import {
  ClaimDetail,
  ClaimStatus,
  ClaimSummary,
  ClaimType,
  DocumentInfo,
  PagedResult,
  SubmitClaimRequest
} from '../models/models';

@Injectable({ providedIn: 'root' })
export class ClaimService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/claims';

  submit(request: SubmitClaimRequest): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(this.base, request).pipe(catchError(this.toApiError));
  }

  mine(page = 1, pageSize = 20): Observable<PagedResult<ClaimSummary>> {
    return this.http
      .get<PagedResult<ClaimSummary>>(`${this.base}/mine`, {
        params: new HttpParams().set('page', page).set('pageSize', pageSize)
      })
      .pipe(catchError(this.toApiError));
  }

  listAll(status?: ClaimStatus | '', type?: ClaimType | '', page = 1, pageSize = 20): Observable<PagedResult<ClaimSummary>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (status) params = params.set('status', status);
    if (type) params = params.set('type', type);
    return this.http.get<PagedResult<ClaimSummary>>(this.base, { params }).pipe(catchError(this.toApiError));
  }

  queue(page = 1, pageSize = 20): Observable<PagedResult<ClaimSummary>> {
    return this.http
      .get<PagedResult<ClaimSummary>>(`${this.base}/queue`, {
        params: new HttpParams().set('page', page).set('pageSize', pageSize)
      })
      .pipe(catchError(this.toApiError));
  }

  workload(status?: ClaimStatus | '', page = 1, pageSize = 50): Observable<PagedResult<ClaimSummary>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (status) params = params.set('status', status);
    return this.http.get<PagedResult<ClaimSummary>>(`${this.base}/workload`, { params }).pipe(catchError(this.toApiError));
  }

  get(id: number): Observable<ClaimDetail> {
    return this.http.get<ClaimDetail>(`${this.base}/${id}`).pipe(catchError(this.toApiError));
  }

  pickUp(id: number): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/${id}/pick-up`, {}).pipe(catchError(this.toApiError));
  }

  startReview(id: number): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/${id}/start-review`, {}).pipe(catchError(this.toApiError));
  }

  requestInformation(id: number, message: string): Observable<ClaimDetail> {
    return this.http
      .post<ClaimDetail>(`${this.base}/${id}/request-information`, { message })
      .pipe(catchError(this.toApiError));
  }

  respond(id: number, requestId: number, response: string): Observable<ClaimDetail> {
    return this.http
      .post<ClaimDetail>(`${this.base}/${id}/information-requests/${requestId}/respond`, { response })
      .pipe(catchError(this.toApiError));
  }

  decide(id: number, decision: 'Approve' | 'Reject', remarks: string): Observable<ClaimDetail> {
    return this.http
      .post<ClaimDetail>(`${this.base}/${id}/decision`, { decision, remarks })
      .pipe(catchError(this.toApiError));
  }

  settle(id: number): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/${id}/settle`, {}).pipe(catchError(this.toApiError));
  }

  assign(id: number, officerId: string): Observable<ClaimDetail> {
    return this.http
      .post<ClaimDetail>(`${this.base}/${id}/assign`, { officerId })
      .pipe(catchError(this.toApiError));
  }

  uploadDocument(id: number, file: File): Observable<DocumentInfo> {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<DocumentInfo>(`${this.base}/${id}/documents`, form).pipe(catchError(this.toApiError));
  }

  downloadDocument(claimId: number, documentId: number): Observable<Blob> {
    return this.http
      .get(`${this.base}/${claimId}/documents/${documentId}`, { responseType: 'blob' })
      .pipe(catchError(this.toApiError));
  }

  private toApiError = (error: unknown) => {
    const status = (error as { status?: number })?.status ?? 0;
    const body = (error as { error?: unknown })?.error;
    const message =
      (body && typeof body === 'object' ? (body as { message?: string }).message : undefined) ||
      'Request failed';
    const code = body && typeof body === 'object' ? (body as { error?: string }).error : undefined;
    return throwError(() => new ApiError(message, status, code));
  };
}
