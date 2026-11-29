import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent)
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/register.component').then((m) => m.RegisterComponent)
  },
  {
    path: 'claimant',
    canActivate: [authGuard, roleGuard('Claimant')],
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./features/claimant/claimant-dashboard.component').then((m) => m.ClaimantDashboardComponent)
      },
      {
        path: 'new',
        loadComponent: () =>
          import('./features/claimant/submit-claim.component').then((m) => m.SubmitClaimComponent)
      }
    ]
  },
  {
    path: 'officer',
    canActivate: [authGuard, roleGuard('Officer')],
    children: [
      {
        path: '',
        loadComponent: () => import('./features/officer/officer-queue.component').then((m) => m.OfficerQueueComponent)
      },
      {
        path: 'workload',
        loadComponent: () =>
          import('./features/officer/officer-workload.component').then((m) => m.OfficerWorkloadComponent)
      }
    ]
  },
  {
    path: 'manager',
    canActivate: [authGuard, roleGuard('Manager')],
    children: [
      {
        path: '',
        loadComponent: () => import('./features/manager/manager-dashboard.component').then((m) => m.ManagerDashboardComponent)
      },
      {
        path: 'claims',
        loadComponent: () => import('./features/manager/all-claims.component').then((m) => m.AllClaimsComponent)
      }
    ]
  },
  {
    path: 'claims/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./features/claims/claim-detail.component').then((m) => m.ClaimDetailComponent)
  },
  { path: '**', redirectTo: 'login' }
];
