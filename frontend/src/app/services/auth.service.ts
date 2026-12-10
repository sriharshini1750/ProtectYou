import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class AuthService {
  // Login screen is skipped for now; every session is the default adjuster.
  readonly adjusterId = signal('1750');
}
