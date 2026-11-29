import { TestBed } from '@angular/core/testing';
import { Router, UrlTree } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { authGuard, roleGuard } from './auth.guards';
import { AuthStore } from '../services/auth.store';

function setup(authenticated: boolean, roles: ('Claimant' | 'Officer' | 'Manager')[]) {
  TestBed.configureTestingModule({ providers: [provideHttpClient()] });
  const store = TestBed.inject(AuthStore);
  store.clear();
  if (authenticated) {
    store.setSession('fake-token', {
      id: 'u1',
      email: 'user@test.local',
      firstName: 'Test',
      lastName: 'User',
      fullName: 'Test User',
      roles
    });
  }
  return store;
}

function runGuard(guard: typeof authGuard) {
  const router = TestBed.inject(Router);
  const result = TestBed.runInInjectionContext(() => guard({} as never, {} as never));
  return { router, result };
}

describe('auth guards', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('redirects unauthenticated users to /login', () => {
    setup(false, []);
    const { result } = runGuard(authGuard);
    expect(result instanceof UrlTree).toBeTrue();
  });

  it('allows authenticated users', () => {
    setup(true, ['Claimant']);
    const { result } = runGuard(authGuard);
    expect(result).toBeTrue();
  });

  it('blocks users without the required role', () => {
    setup(true, ['Claimant']);
    const { result } = runGuard(roleGuard('Manager'));
    expect(result instanceof UrlTree).toBeTrue();
  });

  it('allows users with the required role', () => {
    setup(true, ['Officer']);
    const { result } = runGuard(roleGuard('Officer'));
    expect(result).toBeTrue();
  });
});
