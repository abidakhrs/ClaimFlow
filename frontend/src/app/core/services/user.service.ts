import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { OfficerOption } from '../models/models';

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly http = inject(HttpClient);

  officers(): Observable<OfficerOption[]> {
    return this.http.get<OfficerOption[]>('/api/users/officers');
  }
}
