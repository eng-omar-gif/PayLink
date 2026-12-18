import { Injectable, PLATFORM_ID, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

@Injectable({ providedIn: 'root' })
export class AuthSession {
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  readonly accessToken = signal<string | null>(this.readToken());
  readonly role = signal<'Customer' | 'Admin' | null>(this.readRole());

  setToken(token: string, role: 'Customer' | 'Admin' = 'Customer'): void {
    this.accessToken.set(token);
    this.role.set(role);
    if (this.browser) {
      try {
        sessionStorage.setItem('paylink_access_token', token);
        sessionStorage.setItem('paylink_access_role', role);
      } catch { /* browser storage may be disabled */ }
    }
  }

  clear(): void {
    this.accessToken.set(null);
    this.role.set(null);
    if (this.browser) {
      try {
        sessionStorage.removeItem('paylink_access_token');
        sessionStorage.removeItem('paylink_access_role');
      } catch { /* browser storage may be disabled */ }
    }
  }

  private readToken(): string | null {
    if (!this.browser) return null;
    try { return sessionStorage.getItem('paylink_access_token'); } catch { return null; }
  }

  private readRole(): 'Customer' | 'Admin' | null {
    if (!this.browser) return null;
    try {
      const role = sessionStorage.getItem('paylink_access_role');
      return role === 'Customer' || role === 'Admin' ? role : null;
    } catch { return null; }
  }
}
