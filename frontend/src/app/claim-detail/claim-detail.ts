import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ActivatedRoute } from '@angular/router';
import { Subject, catchError, debounceTime, filter, map, merge, of, switchMap, tap } from 'rxjs';

import {
  CLAIM_PRIORITIES,
  CLAIM_STATUSES,
  Claim,
  ClaimUpdate,
  Repairer,
  humanize,
} from '../models/claim';
import { ClaimService } from '../services/claim.service';
import { RepairerService } from '../services/repairer.service';

export type EditableCard = 'claimant' | 'claim' | 'financials' | 'assignment';
export type AutosaveState = 'idle' | 'saving' | 'saved' | 'error';

const DESCRIPTION_AUTOSAVE_MS = 800;

@Component({
  selector: 'app-claim-detail',
  imports: [
    CurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSnackBarModule,
  ],
  templateUrl: './claim-detail.html',
  styleUrl: './claim-detail.css',
})
export class ClaimDetail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly claimService = inject(ClaimService);
  private readonly repairerService = inject(RepairerService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly destroyRef = inject(DestroyRef);

  protected readonly statuses = CLAIM_STATUSES;
  protected readonly priorities = CLAIM_PRIORITIES;
  protected readonly humanize = humanize;

  protected readonly claim = signal<Claim | null>(null);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly editing = signal<EditableCard | null>(null);
  protected readonly error = signal<string | null>(null);

  // Only repairers who handle this claim's type (Motor or Property) are offered.
  protected readonly repairers = signal<Repairer[]>([]);
  protected readonly repairerName = computed(() => {
    const id = this.claim()?.repairerId;
    if (!id) return null;
    return this.repairers().find((r) => r.id === id)?.name ?? id;
  });

  protected readonly form = this.fb.group({
    status: this.fb.control<Claim['status']>('New'),
    priority: this.fb.control<Claim['priority']>('Medium'),
    claimantName: this.fb.control('', Validators.required),
    claimantEmail: this.fb.control('', Validators.email),
    estimatedAmount: this.fb.control<number | null>(null, Validators.min(0)),
    repairerId: this.fb.control(''),
  });

  // Description autosaves on its own, so it lives outside the card form and is never reset by card saves.
  protected readonly description = new FormControl('', { nonNullable: true });
  protected readonly descriptionState = signal<AutosaveState>('idle');
  private readonly descriptionBlur$ = new Subject<void>();
  private lastSavedDescription = '';

  // Each card saves only its own fields, so a PATCH never touches what the adjuster didn't edit.
  private readonly cardFields: Record<EditableCard, (keyof typeof this.form.controls)[]> = {
    claimant: ['claimantName', 'claimantEmail'],
    claim: ['status', 'priority'],
    financials: ['estimatedAmount'],
    assignment: ['repairerId'],
  };

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.claimService.getClaimById(id).subscribe({
      next: (claim) => {
        this.setClaim(claim);
        this.lastSavedDescription = claim.description ?? '';
        this.description.setValue(this.lastSavedDescription, { emitEvent: false });
        this.loading.set(false);
        this.startDescriptionAutosave(claim.id);
        this.repairerService.getRepairers(claim.type).subscribe({
          next: (repairers) => this.repairers.set(repairers),
          error: () => this.snackBar.open('Unable to load repairers', 'Close', { duration: 5000 }),
        });
      },
      error: (err) => {
        this.error.set(err.status === 404 ? 'Claim not found.' : 'Unable to load claim.');
        this.loading.set(false);
      },
    });
  }

  protected startEdit(card: EditableCard): void {
    // Opening another card discards unsaved changes in the previous one.
    this.reset();
    this.editing.set(card);
  }

  protected cancelEdit(): void {
    this.reset();
    this.editing.set(null);
  }

  protected isCardInvalid(card: EditableCard): boolean {
    return this.cardFields[card].some((field) => this.form.controls[field].invalid);
  }

  protected isCardPristine(card: EditableCard): boolean {
    return this.cardFields[card].every((field) => this.form.controls[field].pristine);
  }

  protected save(card: EditableCard): void {
    const claim = this.claim();
    if (!claim || this.isCardInvalid(card)) return;

    const v = this.form.getRawValue();
    const all: ClaimUpdate = {
      status: v.status,
      priority: v.priority,
      claimantName: v.claimantName,
      claimantEmail: v.claimantEmail,
      estimatedAmount: v.estimatedAmount ?? undefined,
      // An empty string would violate the repairers foreign key, so omit it.
      repairerId: v.repairerId || undefined,
    };
    const update: ClaimUpdate = {};
    for (const field of this.cardFields[card]) {
      Object.assign(update, { [field]: all[field] });
    }

    this.saving.set(true);
    this.claimService.updateClaim(claim.id, update).subscribe({
      next: (updated) => {
        this.setClaim(updated);
        this.saving.set(false);
        this.editing.set(null);
        this.snackBar.open('Claim updated', 'Close', { duration: 3000 });
      },
      error: (err) => {
        this.saving.set(false);
        // A 400 carries the business-rule message (e.g. an invalid status change) in ProblemDetails.detail.
        const message =
          err.status === 400 && err.error?.detail ? err.error.detail : 'Unable to save changes';
        this.snackBar.open(message, 'Close', { duration: 5000 });
      },
    });
  }

  protected flushDescription(): void {
    this.descriptionBlur$.next();
  }

  // Saves after typing pauses, or straight away when the field loses focus.
  // switchMap drops an older in-flight save, so the latest text always wins.
  private startDescriptionAutosave(claimId: string): void {
    const typed$ = this.description.valueChanges.pipe(debounceTime(DESCRIPTION_AUTOSAVE_MS));
    const blurred$ = this.descriptionBlur$.pipe(map(() => this.description.value));

    merge(typed$, blurred$)
      .pipe(
        filter((text) => text !== this.lastSavedDescription),
        tap(() => this.descriptionState.set('saving')),
        switchMap((text) =>
          this.claimService.updateClaim(claimId, { description: text }).pipe(
            map((updated) => ({ updated, text })),
            catchError(() => of(null)),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        if (!result) {
          this.descriptionState.set('error');
          return;
        }
        this.lastSavedDescription = result.text;
        // Update the read-only parts of the page without touching any card that is being edited.
        this.claim.set(result.updated);
        this.descriptionState.set('saved');
      });
  }

  private reset(): void {
    const claim = this.claim();
    if (claim) this.setClaim(claim);
  }

  private setClaim(claim: Claim): void {
    this.claim.set(claim);
    this.form.reset({
      status: claim.status,
      priority: claim.priority,
      claimantName: claim.claimantName,
      claimantEmail: claim.claimantEmail ?? '',
      estimatedAmount: claim.estimatedAmount ?? null,
      repairerId: claim.repairerId ?? '',
    });
  }
}
