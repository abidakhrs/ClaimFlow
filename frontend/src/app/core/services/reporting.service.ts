import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  LiabilityExposure,
  OfficerWorkload,
  OutstandingSummary
} from '../models/models';

@Injectable({ providedIn: 'root' })
export class ReportingService {
  private readonly http = inject(HttpClient);

  liabilityExposure(): Observable<LiabilityExposure> {
    return this.http.get<LiabilityExposure>('/api/reports/liability-exposure');
  }

  outstanding(): Observable<OutstandingSummary> {
    return this.http.get<OutstandingSummary>('/api/reports/outstanding');
  }

  officerWorkload(): Observable<OfficerWorkload[]> {
    return this.http.get<OfficerWorkload[]>('/api/reports/officer-workload');
  }
}
