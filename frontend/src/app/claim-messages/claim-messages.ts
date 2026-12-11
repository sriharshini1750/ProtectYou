import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';

import { ClaimStore } from '../claim-shell/claim-store';
import { ClaimMessage, MessageDirection, Repairer } from '../models/claim';
import { ClaimService } from '../services/claim.service';
import { RepairerService } from '../services/repairer.service';

const MAX_MESSAGE_LENGTH = 2000;

@Component({
  selector: 'app-claim-messages',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSnackBarModule,
  ],
  templateUrl: './claim-messages.html',
  styleUrl: './claim-messages.css',
})
export class ClaimMessages implements OnInit {
  private readonly store = inject(ClaimStore);
  private readonly claimService = inject(ClaimService);
  private readonly repairerService = inject(RepairerService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly maxLength = MAX_MESSAGE_LENGTH;
  protected readonly claim = this.store.claim;
  protected readonly messages = signal<ClaimMessage[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly sending = signal(false);
  protected readonly repairer = signal<Repairer | null>(null);
  protected readonly hasRepairer = computed(() => !!this.claim()?.repairerId);

  protected readonly body = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(MAX_MESSAGE_LENGTH)],
  });

  ngOnInit(): void {
    const claim = this.claim();
    if (!claim) return;

    if (claim.repairerId) {
      this.repairerService.getRepairers(claim.type).subscribe((repairers) =>
        this.repairer.set(repairers.find((r) => r.id === claim.repairerId) ?? null),
      );
    }

    this.claimService.getMessages(claim.id).subscribe({
      next: (messages) => {
        this.messages.set(messages);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load messages.');
        this.loading.set(false);
      },
    });
  }

  protected send(direction: MessageDirection): void {
    const claim = this.claim();
    const text = this.body.value.trim();
    if (!claim || !text || this.body.invalid || this.sending()) return;

    this.sending.set(true);
    this.claimService.addMessage(claim.id, text, direction).subscribe({
      next: (message) => {
        this.messages.set([...this.messages(), message]);
        this.body.reset();
        this.sending.set(false);
      },
      error: (err) => {
        this.sending.set(false);
        const message = err.status === 400 && err.error?.detail ? err.error.detail : 'Unable to send message';
        this.snackBar.open(message, 'Close', { duration: 5000 });
      },
    });
  }

  // Ctrl/Cmd + Enter sends, plain Enter adds a new line.
  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
      event.preventDefault();
      this.send('ToRepairer');
    }
  }
}
