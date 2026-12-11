import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { humanize } from '../models/claim';
import { ClaimStore } from './claim-store';

interface NavItem {
  path: string;
  label: string;
  icon: string;
}

@Component({
  selector: 'app-claim-shell',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  providers: [ClaimStore],
  templateUrl: './claim-shell.html',
  styleUrl: './claim-shell.css',
})
export class ClaimShell implements OnInit {
  private readonly route = inject(ActivatedRoute);
  protected readonly store = inject(ClaimStore);

  protected readonly error = signal<string | null>(null);
  protected readonly humanize = humanize;

  // Material Symbols-style outline paths, inlined so no icon font is needed.
  protected readonly navItems: NavItem[] = [
    { path: 'summary', label: 'Summary', icon: 'M3 13h8V3H3v10zm0 8h8v-6H3v6zm10 0h8V11h-8v10zm0-18v6h8V3h-8z' },
    { path: 'files', label: 'Files', icon: 'M21 19V5a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2zM8.5 13.5l2.5 3 3.5-4.5 4.5 6H5l3.5-4.5z' },
    { path: 'messages', label: 'Messages', icon: 'M20 2H4a2 2 0 0 0-2 2v18l4-4h14a2 2 0 0 0 2-2V4a2 2 0 0 0-2-2z' },
    { path: 'history', label: 'History', icon: 'M13 3a9 9 0 0 0-9 9H1l3.9 3.9L8.8 12H6a7 7 0 1 1 2.05 4.95l-1.42 1.42A9 9 0 1 0 13 3zm-1 5v5l4.25 2.52.77-1.28-3.52-2.09V8H12z' },
  ];

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.store.load(id).subscribe({
      error: (err) => this.error.set(err.status === 404 ? 'Claim not found.' : 'Unable to load claim.'),
    });
  }
}
