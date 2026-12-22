import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';

export interface CustomerAccount {
  customerId: string; contactIdentifier: string; displayName: string;
  verificationLevel: string; dailyPaymentLimit: number; walletIdentifier: string; createdAt: string;
  emailAddress: string | null; phoneNumber: string | null;
}
export interface AdminPaymentSummary {
  paymentId: string; paymentReference: string; customerId: string; billerCode: string; serviceCode: string;
  status: string; principalAmount: number; feeAmount: number; totalAmount: number; currency: string;
  fundsHoldStatus: string | null; failureReason: string | null; lastStateReason: string | null; createdAt: string; updatedAt: string;
}
export interface ReconciliationDifference {
  id: string; billerCode: string; businessDate: string; kind: string; paymentReference: string;
  payLinkStatus: string | null; payLinkAmount: number | null; settlementStatus: string | null;
  settlementAmount: number | null; detail: string; reviewStatus: string; createdAt: string;
}
export interface AuthTokenResponse { tokenType: string; accessToken: string; expiresIn: number; refreshToken?: string; }
export interface WalletBalance {
  walletIdentifier: string; customerId: string; currency: string; totalBalance: number;
  availableBalance: number; heldBalance: number;
}
export interface LedgerEntry {
  entryId: string; type: string; reference: string; availableDelta: number;
  heldDelta: number; description: string; createdAt: string;
}
export interface TransactionHistory { entries: LedgerEntry[]; page: number; pageSize: number; hasMore: boolean; }
export interface BillerField { key: string; displayName: string; dataType: string; isRequired: boolean; validationPattern: string | null; sortOrder: number; }
export interface BillerService {
  id: string; billerCode: string; code: string; name: string; category: string; amountMode: string;
  minimumAmount: number; maximumAmount: number; isActive: boolean; requiredFields: BillerField[];
}
export interface Biller { id: string; code: string; name: string; services: BillerService[]; protocolType: string; responseMode: string; adapterKey: string; requestTimeoutSeconds: number; }
export interface Quote {
  quoteId: string; billerCode: string; serviceCode: string; principalAmount: number;
  serviceFee: number; totalAmount: number; currency: string; createdAt: string; expiresAt: string;
}
export interface Payment {
  paymentId: string; paymentReference: string; status: string; principalAmount: number;
  feeAmount: number; totalAmount: number; currency: string; billerTransactionReference: string | null;
  failureReason: string | null; updatedAt: string;
}
export interface TransferResult {
  reference: string; recipientCustomerId: string; recipientDisplayName: string; amount: number; createdAt: string;
}
export interface CustomerNotification { id: string; title: string; desc: string; time: string; unread: boolean; route: string; reference: string; }
export interface SupportTicket { ticketId: string; category: string; subject: string; message: string; status: string; createdAt: string; }

@Injectable({ providedIn: 'root' })
export class PayLinkApi {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;

  register(contactIdentifier: string, displayName: string, password: string, emailAddress: string | null, phoneNumber: string | null): Observable<AuthTokenResponse> {
    return this.request(this.http.post<AuthTokenResponse>(`${this.base}/auth/register`, { contactIdentifier, displayName, password, emailAddress, phoneNumber }));
  }
  login(identifier: string, password: string): Observable<AuthTokenResponse> {
    return this.request(this.http.post<AuthTokenResponse>(`${this.base}/auth/login`, { identifier, password }));
  }
  adminLogin(email: string, password: string): Observable<AuthTokenResponse> {
    return this.request(this.http.post<AuthTokenResponse>(`${this.base}/auth/admin-login`, { email, password }));
  }
  adminPayments(): Observable<AdminPaymentSummary[]> {
    return this.request(this.http.get<AdminPaymentSummary[]>(`${this.base}/admin/payments`));
  }
  approvePayment(paymentReference: string): Observable<Payment> {
    return this.request(this.http.post<Payment>(`${this.base}/admin/payments/${encodeURIComponent(paymentReference)}/approve`, {}));
  }
  rejectPayment(paymentReference: string, reason: string): Observable<Payment> {
    return this.request(this.http.post<Payment>(`${this.base}/admin/payments/${encodeURIComponent(paymentReference)}/reject`, { reason }));
  }
  verificationReview(): Observable<CustomerAccount[]> {
    return this.request(this.http.get<CustomerAccount[]>(`${this.base}/admin/verification-review`));
  }
  approveVerification(customerId: string): Observable<CustomerAccount> {
    return this.request(this.http.post<CustomerAccount>(`${this.base}/admin/customers/${encodeURIComponent(customerId)}/verify`, {}));
  }
  disableBiller(code: string, reason: string): Observable<Biller> {
    return this.request(this.http.post<Biller>(`${this.base}/admin/billers/${encodeURIComponent(code)}/disable`, { reason }));
  }
  addBiller(biller: Omit<Biller, 'id' | 'services'>, reason: string): Observable<Biller> {
    return this.request(this.http.post<Biller>(`${this.base}/admin/billers`, { biller, reason }));
  }
  updateBiller(code: string, biller: Omit<Biller, 'id' | 'code' | 'services'>, reason: string): Observable<Biller> {
    return this.request(this.http.put<Biller>(`${this.base}/admin/billers/${encodeURIComponent(code)}`, { biller, reason }));
  }
  addBillerService(billerCode: string, service: Omit<BillerService, 'id' | 'billerCode' | 'isActive'>, reason: string): Observable<BillerService> {
    return this.request(this.http.post<BillerService>(`${this.base}/admin/billers/${encodeURIComponent(billerCode)}/services`, { service, reason }));
  }
  updateBillerService(billerCode: string, serviceCode: string,
    service: Omit<BillerService, 'id' | 'billerCode' | 'code' | 'isActive'>, reason: string): Observable<BillerService> {
    return this.request(this.http.put<BillerService>(`${this.base}/admin/billers/${encodeURIComponent(billerCode)}/services/${encodeURIComponent(serviceCode)}`, { service, reason }));
  }
  disableBillerService(billerCode: string, serviceCode: string, reason: string): Observable<BillerService> {
    return this.request(this.http.post<BillerService>(`${this.base}/admin/billers/${encodeURIComponent(billerCode)}/services/${encodeURIComponent(serviceCode)}/disable`, { reason }));
  }
  adminDifferences(status = 'Open'): Observable<ReconciliationDifference[]> {
    return this.request(this.http.get<ReconciliationDifference[]>(`${this.base}/admin/reconciliation/differences`, { params: { status } }));
  }
  reviewDifference(id: string): Observable<ReconciliationDifference> {
    return this.request(this.http.post<ReconciliationDifference>(`${this.base}/admin/reconciliation/differences/${encodeURIComponent(id)}/review`, {}));
  }
  runReconciliation(): Observable<unknown> {
    return this.request(this.http.post(`${this.base}/admin/reconciliation/run`, {}));
  }
  me(): Observable<CustomerAccount> { return this.request(this.http.get<CustomerAccount>(`${this.base}/auth/me`)); }
  updateProfile(displayName: string, emailAddress: string | null, phoneNumber: string | null): Observable<CustomerAccount> {
    return this.request(this.http.put<CustomerAccount>(`${this.base}/accounts/me/profile`, { displayName, emailAddress, phoneNumber }));
  }
  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.request(this.http.put<void>(`${this.base}/auth/password`, { currentPassword, newPassword }));
  }
  notifications(): Observable<CustomerNotification[]> { return this.request(this.http.get<CustomerNotification[]>(`${this.base}/customer/notifications`)); }
  markNotificationRead(id: string): Observable<void> { return this.request(this.http.put<void>(`${this.base}/customer/notifications/${encodeURIComponent(id)}/read`, {})); }
  markAllNotificationsRead(): Observable<{ updated: number }> { return this.request(this.http.put<{ updated: number }>(`${this.base}/customer/notifications/read-all`, {})); }
  createSupportTicket(category: string, subject: string, message: string): Observable<SupportTicket> {
    return this.request(this.http.post<SupportTicket>(`${this.base}/support/tickets`, { category, subject, message }));
  }
  supportTickets(): Observable<SupportTicket[]> { return this.request(this.http.get<SupportTicket[]>(`${this.base}/support/tickets`)); }
  account(id: string): Observable<CustomerAccount> {
    return this.request(this.http.get<CustomerAccount>(`${this.base}/accounts/${id}`));
  }
  billers(): Observable<Biller[]> { return this.request(this.http.get<Biller[]>(`${this.base}/billers`)); }
  wallet(id: string): Observable<WalletBalance> { return this.request(this.http.get<WalletBalance>(`${this.base}/wallets/${id}`)); }
  history(id: string): Observable<TransactionHistory> { return this.request(this.http.get<TransactionHistory>(`${this.base}/wallets/${id}/transactions`)); }
  fund(id: string, amount: number, reference: string): Observable<LedgerEntry> {
    return this.request(this.http.post<LedgerEntry>(`${this.base}/wallets/${id}/funding/card`, { amount, reference, actorId: id, confirmed: true }));
  }
  transfer(id: string, recipientContactIdentifier: string, amount: number, reference: string, note?: string): Observable<TransferResult> {
    return this.request(this.http.post<TransferResult>(`${this.base}/wallets/${id}/transfers`,
      { recipientContactIdentifier, amount, reference, note }));
  }
  inquire(customerId: string, billerCode: string, serviceCode: string, customerInputs: Record<string, string>, customerAmount?: number): Observable<Quote> {
    return this.request(this.http.post<Quote>(`${this.base}/payments/inquiries`, { customerId, billerCode, serviceCode, customerInputs, customerAmount }));
  }
  pay(customerId: string, quoteId: string, idempotencyKey: string): Observable<Payment> {
    return this.request(this.http.post<Payment>(`${this.base}/payments`, { customerId, quoteId, idempotencyKey }));
  }
  payment(reference: string): Observable<{ payment: Payment; history: { from: string | null; to: string; changedAt: string; reason: string | null }[] }> {
    return this.request(this.http.get<{ payment: Payment; history: { from: string | null; to: string; changedAt: string; reason: string | null }[] }>(`${this.base}/payments/${encodeURIComponent(reference)}`));
  }
  private request<T>(source: Observable<T>): Observable<T> {
    return source.pipe(catchError((error: HttpErrorResponse) => {
      const message = error.error?.error ?? error.error?.title ?? error.error?.detail ??
        (error.status === 0 ? 'Cannot reach PayLink API. Check that the backend is running.' : `PayLink request failed (${error.status}).`);
      return throwError(() => new Error(message));
    }));
  }
}
