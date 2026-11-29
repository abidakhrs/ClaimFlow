import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/services/auth.service';
import { AuthStore } from './core/services/auth.store';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="shell">
      <header class="topbar">
        <a class="brand" routerLink="/">ClaimFlow</a>

        @if (store.isAuthenticated()) {
          <nav class="nav">
            @if (store.hasRole('Claimant')) {
              <a routerLink="/claimant" routerLinkActive="active">My Claims</a>
              <a routerLink="/claimant/new" routerLinkActive="active">New Claim</a>
            }
            @if (store.hasRole('Officer')) {
              <a routerLink="/officer" routerLinkActive="active">Queue</a>
              <a routerLink="/officer/workload" routerLinkActive="active">My Workload</a>
            }
            @if (store.hasRole('Manager')) {
              <a routerLink="/manager" routerLinkActive="active">Dashboard</a>
              <a routerLink="/manager/claims" routerLinkActive="active">All Claims</a>
            }
          </nav>

          <div class="user">
            <span class="name">{{ user()?.fullName }}</span>
            <span class="role">{{ roleLabel() }}</span>
            <button type="button" class="btn ghost" (click)="logout()">Log out</button>
          </div>
        }
      </header>

      <main class="content">
        <router-outlet />
      </main>
    </div>
  `,
  styles: [
    `
      .shell { min-height: 100vh; display: flex; flex-direction: column; }
      .topbar {
        display: flex; align-items: center; gap: 24px;
        padding: 12px 24px; background: #1f2937; color: #fff;
        box-shadow: 0 1px 3px rgba(0,0,0,.2);
        position: sticky; top: 0; z-index: 10;
      }
      .brand { font-weight: 700; font-size: 20px; color: #fff; text-decoration: none; letter-spacing: 0.5px; }
      .brand::first-letter { color: #a78bfa; }
      .nav { display: flex; gap: 4px; flex: 1; flex-wrap: wrap; }
      .nav a {
        color: #d1d5db; text-decoration: none; padding: 8px 14px; border-radius: 8px; font-size: 14px;
        transition: background .15s ease, color .15s ease;
      }
      .nav a.active, .nav a:hover { background: #374151; color: #fff; }
      .user { display: flex; align-items: center; gap: 12px; font-size: 14px; }
      .name { font-weight: 500; }
      .role { background: #4c1d95; padding: 2px 9px; border-radius: 999px; font-size: 12px; }
      .content { flex: 1; padding: 28px 24px; max-width: 1200px; width: 100%; margin: 0 auto; box-sizing: border-box; }
    `
  ]
})
export class AppComponent {
  readonly store = inject(AuthStore);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly user = computed(() => this.store.user());
  readonly roleLabel = computed(() => this.store.roles().join(', '));

  logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
