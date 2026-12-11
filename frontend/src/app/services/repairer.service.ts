import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ClaimType, Repairer } from '../models/claim';

@Injectable({ providedIn: 'root' })
export class RepairerService {
  private readonly http = inject(HttpClient);

  getRepairers(type?: ClaimType): Observable<Repairer[]> {
    const params = type ? new HttpParams().set('type', type) : undefined;
    return this.http.get<Repairer[]>('/api/repairers', { params });
  }
}
