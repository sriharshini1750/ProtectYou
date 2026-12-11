import { Routes } from '@angular/router';

import { ClaimDetail } from './claim-detail/claim-detail';
import { ClaimFiles } from './claim-files/claim-files';
import { ClaimHistory } from './claim-history/claim-history';
import { ClaimMessages } from './claim-messages/claim-messages';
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
      { path: 'files', component: ClaimFiles, title: 'Claim files' },
      { path: 'messages', component: ClaimMessages, title: 'Claim messages' },
      { path: 'history', component: ClaimHistory, title: 'Claim history' },
    ],
  },
];
