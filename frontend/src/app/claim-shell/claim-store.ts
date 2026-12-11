import { Injectable, inject, signal } from '@angular/core';
import { Observable, shareReplay, tap } from 'rxjs';

import { Claim } from '../models/claim';
import { ClaimService } from '../services/claim.service';

// Holds the open claim for the claim pages (Summary, Files, Messages, History).
// Provided by ClaimShell, so each open claim gets its own instance and it is dropped on leaving.
// The header reads it, and Summary writes saved changes back so the header stays current.
@Injectable()
export class ClaimStore {
  private readonly claimService = inject(ClaimService);
  private loadedId: string | null = null;
  private request$: Observable<Claim> | null = null;

  readonly claim = signal<Claim | null>(null);

  load(id: string): Observable<Claim> {
    if (this.loadedId !== id || !this.request$) {
      this.loadedId = id;
      this.request$ = this.claimService.getClaimById(id).pipe(
        tap((claim) => this.claim.set(claim)),
        shareReplay(1),
      );
    }
    return this.request$;
  }

  set(claim: Claim): void {
    this.claim.set(claim);
  }
}
