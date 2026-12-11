import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import {
  CaseloadSummary,
  Claim,
  ClaimEvent,
  ClaimFile,
  ClaimMessage,
  ClaimQuery,
  ClaimUpdate,
  MessageDirection,
  PagedResult,
} from '../models/claim';

@Injectable({ providedIn: 'root' })
export class ClaimService {
  private readonly http = inject(HttpClient);

  getClaimsByAdjusterId(adjusterId: string, query: ClaimQuery = {}): Observable<PagedResult<Claim>> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<PagedResult<Claim>>(
      `/api/claims/adjuster/${encodeURIComponent(adjusterId)}`,
      { params },
    );
  }

  getClaimById(claimId: string): Observable<Claim> {
    return this.http.get<Claim>(`/api/claims/${encodeURIComponent(claimId)}`);
  }

  updateClaim(claimId: string, update: ClaimUpdate): Observable<Claim> {
    return this.http.patch<Claim>(`/api/claims/${encodeURIComponent(claimId)}`, update);
  }

  getCaseloadSummary(adjusterId: string): Observable<CaseloadSummary> {
    return this.http.get<CaseloadSummary>(
      `/api/claims/adjuster/${encodeURIComponent(adjusterId)}/summary`,
    );
  }

  getEvents(claimId: string): Observable<ClaimEvent[]> {
    return this.http.get<ClaimEvent[]>(`/api/claims/${encodeURIComponent(claimId)}/events`);
  }

  getFiles(claimId: string): Observable<ClaimFile[]> {
    return this.http.get<ClaimFile[]>(`/api/claims/${encodeURIComponent(claimId)}/files`);
  }

  uploadFile(claimId: string, file: File): Observable<ClaimFile> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<ClaimFile>(`/api/claims/${encodeURIComponent(claimId)}/files`, form);
  }

  getMessages(claimId: string): Observable<ClaimMessage[]> {
    return this.http.get<ClaimMessage[]>(`/api/claims/${encodeURIComponent(claimId)}/messages`);
  }

  addMessage(claimId: string, body: string, direction: MessageDirection): Observable<ClaimMessage> {
    return this.http.post<ClaimMessage>(`/api/claims/${encodeURIComponent(claimId)}/messages`, {
      body,
      direction,
    });
  }
}
