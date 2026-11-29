import { Injectable, computed, signal } from '@angular/core';
import { UserProfile, UserRole } from '../models/models';

const TOKEN_KEY = 'claimflow.token';
const USER_KEY = 'claimflow.user';

@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly _token = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  private readonly _user = signal<UserProfile | null>(this.readUser());

  readonly token = this._token.asReadonly();
  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => !!this._token());
  readonly roles = computed<UserRole[]>(() => this._user()?.roles ?? []);

  hasRole(role: UserRole): boolean {
    return this.roles().includes(role);
  }

  homeRoute(): string {
    if (this.hasRole('Manager')) return '/manager';
    if (this.hasRole('Officer')) return '/officer';
    return '/claimant';
  }

  setSession(token: string, user: UserProfile): void {
    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(USER_KEY, JSON.stringify(user));
    this._token.set(token);
    this._user.set(user);
  }

  setUser(user: UserProfile): void {
    localStorage.setItem(USER_KEY, JSON.stringify(user));
    this._user.set(user);
  }

  clear(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this._token.set(null);
    this._user.set(null);
  }

  private readUser(): UserProfile | null {
    const raw = localStorage.getItem(USER_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as UserProfile;
    } catch {
      return null;
    }
  }
}
