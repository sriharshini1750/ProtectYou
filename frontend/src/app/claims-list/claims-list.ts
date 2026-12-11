import { CurrencyPipe, DatePipe, isPlatformBrowser } from '@angular/common';
import {
  Component,
  ElementRef,
  PLATFORM_ID,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { Subject, catchError, debounceTime, map, merge, of, switchMap, tap } from 'rxjs';

import {
  CLAIM_PRIORITIES,
  CLAIM_STATUSES,
  CLAIM_TYPES,
  CaseloadSummary,
  Claim,
  ClaimPriority,
  ClaimQuery,
  ClaimStatus,
  ClaimType,
  humanize,
} from '../models/claim';
import { AuthService } from '../services/auth.service';
import { ClaimService } from '../services/claim.service';

const PAGE_SIZE = 10;
// Start loading the next page this far before the bottom of the list scrolls into view.
const PRELOAD_MARGIN = '300px';

@Component({
  selector: 'app-claims-list',
  imports: [
    CurrencyPipe,
    DatePipe,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  templateUrl: './claims-list.html',
  styleUrl: './claims-list.css',
})
export class ClaimsList {
  private readonly claimService = inject(ClaimService);
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  private readonly platformId = inject(PLATFORM_ID);

  protected readonly claims = signal<Claim[]>([]);
  protected readonly loading = signal(true);
  protected readonly reloading = signal(false);
  protected readonly loaded = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly statuses = CLAIM_STATUSES;
  protected readonly priorities = CLAIM_PRIORITIES;
  protected readonly types = CLAIM_TYPES;
  protected readonly humanize = humanize;

  protected readonly search = signal('');
  protected readonly statusFilter = signal<ClaimStatus | ''>('');
  protected readonly priorityFilter = signal<ClaimPriority | ''>('');
  protected readonly typeFilter = signal<ClaimType | ''>('');
  protected readonly filtersOpen = signal(false);
  protected readonly dateSort = signal<'asc' | 'desc' | null>(null);

  protected readonly summary = signal<CaseloadSummary | null>(null);

  private readonly page = signal(1);
  protected readonly totalCount = signal(0);
  protected readonly hasMore = computed(() => this.claims().length < this.totalCount());

  protected readonly filtersActive = computed(
    () => !!this.statusFilter() || !!this.priorityFilter() || !!this.typeFilter(),
  );
  protected readonly searchOrFiltersActive = computed(
    () => this.filtersActive() || !!this.search().trim(),
  );

  private readonly filterQuery = computed<ClaimQuery>(() => {
    const sort = this.dateSort();
    return {
      search: this.search().trim() || undefined,
      status: this.statusFilter() || undefined,
      priority: this.priorityFilter() || undefined,
      type: this.typeFilter() || undefined,
      sortBy: sort ? 'IncidentDate' : undefined,
      descending: sort ? sort === 'desc' : undefined,
      pageSize: PAGE_SIZE,
    };
  });

  private readonly loadMore$ = new Subject<void>();
  private readonly sentinel = viewChild<ElementRef<HTMLElement>>('sentinel');

  constructor() {
    this.claimService.getCaseloadSummary(this.auth.adjusterId()).subscribe({
      next: (summary) => this.summary.set(summary),
      // The list still works without the summary, so a failure here only hides the strip.
      error: () => this.summary.set(null),
    });

    // A filter, search or sort change restarts the list at page 1; reaching the bottom asks for the next page.
    // switchMap cancels an in-flight request, so a stale page never lands on top of a new search.
    const firstPage$ = toObservable(this.filterQuery).pipe(
      debounceTime(250),
      map((query) => ({ ...query, page: 1 })),
    );
    const nextPage$ = this.loadMore$.pipe(
      map(() => ({ ...this.filterQuery(), page: this.page() + 1 })),
    );

    merge(firstPage$, nextPage$)
      .pipe(
        tap((query) => {
          this.loading.set(true);
          this.reloading.set(query.page === 1);
          this.error.set(null);
        }),
        switchMap((query) =>
          this.claimService.getClaimsByAdjusterId(this.auth.adjusterId(), query).pipe(
            map((result) => ({ result, page: query.page })),
            catchError(() => {
              this.error.set('Unable to load claims.');
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((response) => {
        this.loading.set(false);
        if (!response) return;
        const { result, page } = response;
        this.claims.set(page === 1 ? result.items : [...this.claims(), ...result.items]);
        this.page.set(page);
        this.totalCount.set(result.totalCount);
        this.loaded.set(true);
      });

    // Watch the element under the table; when it comes near the viewport, load the next page.
    // Re-observing after each load re-checks it, in case one page doesn't fill the screen.
    effect((onCleanup) => {
      this.claims();
      const element = this.sentinel()?.nativeElement;
      if (!element || !isPlatformBrowser(this.platformId)) return;

      const observer = new IntersectionObserver(
        (entries) => {
          if (entries[0].isIntersecting) this.requestNextPage();
        },
        { rootMargin: PRELOAD_MARGIN },
      );
      observer.observe(element);
      onCleanup(() => observer.disconnect());
    });
  }

  protected requestNextPage(): void {
    if (!this.loading() && this.hasMore()) {
      this.loadMore$.next();
    }
  }

  protected toggleDateSort(): void {
    this.dateSort.set(this.dateSort() === 'asc' ? 'desc' : 'asc');
  }

  protected clearFilters(): void {
    this.statusFilter.set('');
    this.priorityFilter.set('');
    this.typeFilter.set('');
  }

  protected open(claim: Claim): void {
    const url = this.router.serializeUrl(this.router.createUrlTree(['/claims', claim.id]));
    window.open(url, '_blank', 'noopener');
  }
}
