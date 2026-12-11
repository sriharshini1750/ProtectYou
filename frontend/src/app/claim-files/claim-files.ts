import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { concatMap, from, finalize } from 'rxjs';

import { ClaimStore } from '../claim-shell/claim-store';
import { ClaimFile } from '../models/claim';
import { ClaimService } from '../services/claim.service';

// Mirrors the server's limits so the adjuster hears about a bad file before it uploads.
// The server still checks; this only saves a round trip.
const MAX_FILE_BYTES = 10 * 1024 * 1024;
const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/gif', 'application/pdf'];

@Component({
  selector: 'app-claim-files',
  imports: [DatePipe, MatButtonModule, MatSnackBarModule],
  templateUrl: './claim-files.html',
  styleUrl: './claim-files.css',
})
export class ClaimFiles implements OnInit {
  private readonly store = inject(ClaimStore);
  private readonly claimService = inject(ClaimService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly accept = ALLOWED_TYPES.join(',');
  protected readonly files = signal<ClaimFile[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly uploading = signal<{ done: number; total: number } | null>(null);

  ngOnInit(): void {
    const claim = this.store.claim();
    if (!claim) return;
    this.claimService.getFiles(claim.id).subscribe({
      next: (files) => {
        this.files.set(files);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load files.');
        this.loading.set(false);
      },
    });
  }

  protected onFilesChosen(input: HTMLInputElement): void {
    const claim = this.store.claim();
    const chosen = Array.from(input.files ?? []);
    input.value = '';
    if (!claim || chosen.length === 0) return;

    const valid = chosen.filter((file) => {
      const problem = !ALLOWED_TYPES.includes(file.type)
        ? 'is not a supported type (JPEG, PNG, WebP, GIF or PDF)'
        : file.size > MAX_FILE_BYTES
          ? 'is larger than 10 MB'
          : null;
      if (problem) this.snackBar.open(`${file.name} ${problem}`, 'Close', { duration: 5000 });
      return !problem;
    });
    if (valid.length === 0) return;

    // One at a time, so a failure names the file and the rest still upload.
    this.uploading.set({ done: 0, total: valid.length });
    from(valid)
      .pipe(
        concatMap((file) => this.claimService.uploadFile(claim.id, file)),
        finalize(() => this.uploading.set(null)),
      )
      .subscribe({
        next: (saved) => {
          this.files.set([saved, ...this.files()]);
          const progress = this.uploading();
          if (progress) this.uploading.set({ ...progress, done: progress.done + 1 });
        },
        error: (err) => {
          const message = err.status === 400 && err.error?.detail ? err.error.detail : 'Upload failed';
          this.snackBar.open(message, 'Close', { duration: 5000 });
        },
        complete: () =>
          this.snackBar.open(
            valid.length === 1 ? 'File uploaded' : `${valid.length} files uploaded`,
            'Close',
            { duration: 3000 },
          ),
      });
  }

  protected isImage(file: ClaimFile): boolean {
    return file.mimeType.startsWith('image/');
  }

  protected size(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }
}
