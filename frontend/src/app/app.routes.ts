import { Routes } from '@angular/router';

import { ClaimDetail } from './claim-detail/claim-detail';
import { ClaimsList } from './claims-list/claims-list';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'claims' },
  { path: 'claims', component: ClaimsList },
  { path: 'claims/:id', component: ClaimDetail },
];
