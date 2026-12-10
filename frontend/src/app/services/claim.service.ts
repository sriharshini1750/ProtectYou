import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Claim } from '../models/claim';

@Injectable({ providedIn: 'root' })
export class ClaimService {
  private readonly http = inject(HttpClient);

  getClaimsByAdjusterId(adjusterId: string): Observable<Claim[]> {
    return this.http.get<Claim[]>(`/api/claims/adjuster/${encodeURIComponent(adjusterId)}`);
  }

  getClaimById(claimId: string): Observable<Claim> {
    return this.http.get<Claim>(`/api/claims/${encodeURIComponent(claimId)}`);
  }
}
