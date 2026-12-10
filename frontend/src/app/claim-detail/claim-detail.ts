import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

import { Claim } from '../models/claim';
import { ClaimService } from '../services/claim.service';

@Component({
  selector: 'app-claim-detail',
  imports: [CurrencyPipe, DatePipe],
  templateUrl: './claim-detail.html',
  styleUrl: './claim-detail.css',
})
export class ClaimDetail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly claimService = inject(ClaimService);

  protected readonly claim = signal<Claim | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.claimService.getClaimById(id).subscribe({
      next: (claim) => {
        this.claim.set(claim);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err.status === 404 ? 'Claim not found.' : 'Unable to load claim.');
        this.loading.set(false);
      },
    });
  }
}
