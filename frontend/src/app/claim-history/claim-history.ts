import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';

import { ClaimStore } from '../claim-shell/claim-store';
import { ClaimEvent, ClaimEventType } from '../models/claim';
import { ClaimService } from '../services/claim.service';

// Groups event types into a few colours so the timeline is easy to scan.
const EVENT_KIND: Record<ClaimEventType, 'status' | 'money' | 'people' | 'file' | 'message'> = {
  ClaimCreated: 'status',
  StatusChanged: 'status',
  PriorityChanged: 'status',
  RepairerAssigned: 'people',
  ClaimantUpdated: 'people',
  EstimateChanged: 'money',
  FileUploaded: 'file',
  MessageSent: 'message',
  MessageReceived: 'message',
};

@Component({
  selector: 'app-claim-history',
  imports: [DatePipe],
  templateUrl: './claim-history.html',
  styleUrl: './claim-history.css',
})
export class ClaimHistory implements OnInit {
  private readonly store = inject(ClaimStore);
  private readonly claimService = inject(ClaimService);

  protected readonly events = signal<ClaimEvent[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    const claim = this.store.claim();
    if (!claim) return;
    this.claimService.getEvents(claim.id).subscribe({
      next: (events) => {
        this.events.set(events);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load history.');
        this.loading.set(false);
      },
    });
  }

  protected kind(event: ClaimEvent): string {
    return EVENT_KIND[event.type] ?? 'status';
  }
}
