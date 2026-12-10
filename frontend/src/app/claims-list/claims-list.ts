import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';

import { Claim } from '../models/claim';
import { AuthService } from '../services/auth.service';
import { ClaimService } from '../services/claim.service';

@Component({
  selector: 'app-claims-list',
  imports: [CurrencyPipe, DatePipe],
  templateUrl: './claims-list.html',
  styleUrl: './claims-list.css',
})
export class ClaimsList implements OnInit {
  private readonly claimService = inject(ClaimService);
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly claims = signal<Claim[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.claimService.getClaimsByAdjusterId(this.auth.adjusterId()).subscribe({
      next: (claims) => {
        this.claims.set(claims);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load claims.');
        this.loading.set(false);
      },
    });
  }

  protected open(claim: Claim): void {
    const url = this.router.serializeUrl(this.router.createUrlTree(['/claims', claim.id]));
    window.open(url, '_blank', 'noopener');
  }
}
