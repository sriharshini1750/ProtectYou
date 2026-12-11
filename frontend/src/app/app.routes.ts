import { Routes } from '@angular/router';

import { ClaimDetail } from './claim-detail/claim-detail';
import { ClaimHistory } from './claim-history/claim-history';
import { ClaimShell } from './claim-shell/claim-shell';
import { ClaimsList } from './claims-list/claims-list';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'claims' },
  { path: 'claims', component: ClaimsList },
  {
    path: 'claims/:id',
    component: ClaimShell,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'summary' },
      { path: 'summary', component: ClaimDetail, title: 'Claim summary' },
      { path: 'history', component: ClaimHistory, title: 'Claim history' },
    ],
  },
];
