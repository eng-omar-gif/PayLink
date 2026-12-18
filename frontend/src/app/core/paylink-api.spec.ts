import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { environment } from '../../environments/environment';
import { PayLinkApi } from './paylink-api';

describe('PayLinkApi backend contracts', () => {
  let api: PayLinkApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    api = TestBed.inject(PayLinkApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends email and phone as separate profile fields', () => {
    const profile = { displayName: 'Omar Rady', emailAddress: 'omar@example.com', phoneNumber: '+201001234567' };

    api.updateProfile(profile.displayName, profile.emailAddress, profile.phoneNumber).subscribe();

    const request = http.expectOne(`${environment.apiBaseUrl}/accounts/me/profile`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(profile);
    request.flush({});
  });

  it('sends a transfer to the authenticated wallet route with the recipient contact', () => {
    api.transfer('customer-1', '+201001234567', 100, 'WEB-ref-1', 'Dinner').subscribe();

    const request = http.expectOne(`${environment.apiBaseUrl}/wallets/customer-1/transfers`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      recipientContactIdentifier: '+201001234567',
      amount: 100,
      reference: 'WEB-ref-1',
      note: 'Dinner',
    });
    request.flush({ reference: 'WEB-ref-1', recipientCustomerId: 'customer-2', recipientDisplayName: 'Asmaa', amount: 100, createdAt: '2026-12-17T10:00:00Z' });
  });

  it('uses the backend change-password endpoint', () => {
    api.changePassword('OldPass123', 'NewPass123').subscribe();

    const request = http.expectOne(`${environment.apiBaseUrl}/auth/password`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ currentPassword: 'OldPass123', newPassword: 'NewPass123' });
    request.flush(null, { status: 204, statusText: 'No Content' });
  });
});
