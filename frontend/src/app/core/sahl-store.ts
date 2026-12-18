import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { Injectable, PLATFORM_ID, computed, effect, inject, signal } from '@angular/core';
import { Lang, SAHL_COPY } from './i18n';
import { Biller as ApiBiller, CustomerAccount, PayLinkApi, Quote } from './paylink-api';
import { AuthSession } from './auth-session';
import { formatWalletIdentifier } from './wallet-identifier';
import { Observable, catchError, map, switchMap, tap, throwError } from 'rxjs';

export type TxType = 'Bill Payment' | 'Transfer' | 'Add Money';
export type TxStatus = 'Completed' | 'Pending' | 'Processing' | 'Failed' | 'Rejected' | 'Refunded' | 'Released';
export type BillerCategory = 'Electricity' | 'Water' | 'Mobile' | 'Internet' | 'Other Services';
export type SahlTheme = 'light' | 'dark';

export interface SahlTransaction {
  ref: string;
  date: string;
  desc: string;
  type: TxType;
  amount: number; // positive = inflow, negative = outflow
  fee: number;
  status: TxStatus;
  icon: string;
  note?: string;
  counterparty?: string;
}

export interface SahlNotification {
  id: string;
  title: string;
  desc: string;
  time: string;
  unread: boolean;
  route: string;
}

export interface SahlBiller {
  id: string;
  name: string;
  cat: BillerCategory;
  icon: string;
  due: number;
  defaultAccount: string;
  code: string;
  services: ApiBiller['services'];
}

export interface SahlUser {
  name: string;
  phone: string;
  email: string;
  walletIdentifier: string;
}

const INITIAL_BILLERS: SahlBiller[] = [];

const INITIAL_USER: SahlUser = {
  name: 'Customer',
  phone: '',
  email: '',
  walletIdentifier: '',
};

@Injectable({ providedIn: 'root' })
export class SahlStore {
  private readonly platformId = inject(PLATFORM_ID);
  private readonly doc = inject(DOCUMENT);
  private readonly isBrowser = isPlatformBrowser(this.platformId);
  private readonly api = inject(PayLinkApi);
  private readonly authSession = inject(AuthSession);
  readonly customerId = signal<string | null>(null);
  readonly apiError = signal<string | null>(null);
  readonly quote = signal<Quote | null>(null);
  readonly lastPayment = signal<import('./paylink-api').Payment | null>(null);

  readonly lang = signal<Lang>(this.loadLang());
  readonly theme = signal<SahlTheme>(this.loadTheme());
  readonly balance = signal<number>(0);
  readonly pendingAmount = signal<number>(0);
  readonly balanceVisible = signal<boolean>(true);
  readonly user = signal<SahlUser>({ ...INITIAL_USER });
  readonly transactions = signal<SahlTransaction[]>([]);
  readonly notifications = signal<SahlNotification[]>([]);
  readonly billers = signal<SahlBiller[]>(INITIAL_BILLERS);
  readonly selectedBillerId = signal<string>('');
  readonly selectedTx = signal<SahlTransaction | null>(null);

  readonly t = computed(() => SAHL_COPY[this.lang()]);
  readonly isRtl = computed(() => this.lang() === 'ar');
  readonly unreadCount = computed(() => this.notifications().filter((n) => n.unread).length);
  readonly userInitials = computed(() => {
    const parts = this.user().name.trim().split(/\s+/);
    if (parts.length >= 2) {
      return (parts[0][0] + parts[1][0]).toUpperCase();
    }
    return this.user().name.slice(0, 2).toUpperCase() || 'PL';
  });
  readonly firstName = computed(() => {
    const name = this.user().name.trim();
    if (!name || name === 'Customer') return '';
    return name.split(/\s+/)[0];
  });

  readonly walletActivities = computed(() =>
    this.transactions().filter((tx) => tx.type === 'Add Money' || (tx.type === 'Transfer' && tx.amount > 0)),
  );

  constructor() {
    if (this.isBrowser) this.api.billers().subscribe({ next: (items) => {
      const billers = items.map((item) => ({ id: item.code, code: item.code, name: item.name,
        services: item.services, cat: (item.services[0]?.category ?? 'Other Services') as BillerCategory,
        icon: this.iconFor(item.services[0]?.category ?? ''), due: 0, defaultAccount: '' }));
      this.billers.set(billers);
      if (!billers.some((b) => b.id === this.selectedBillerId())) this.selectedBillerId.set(billers[0]?.id ?? '');
    }, error: (error: Error) => this.apiError.set(error.message) });
    if (this.isBrowser && this.authSession.accessToken()) {
      this.api.me().subscribe({ next: (account) => this.setAccount(account), error: () => this.clearCustomerContext() });
    }
    effect(() => {
      const currentLang = this.lang();
      if (this.isBrowser) {
        this.doc.documentElement.lang = currentLang;
        this.doc.documentElement.dir = currentLang === 'ar' ? 'rtl' : 'ltr';
        try {
          localStorage.setItem('sahl_lang', currentLang);
        } catch {
          // ignore storage quota errors
        }
      }
    });
    effect(() => {
      const currentTheme = this.theme();
      if (this.isBrowser) {
        this.doc.documentElement.dataset['theme'] = currentTheme;
        this.doc.documentElement.style.colorScheme = currentTheme;
        try {
          localStorage.setItem('sahl_theme', currentTheme);
        } catch {
          // ignore storage quota errors
        }
      }
    });
  }

  private iconFor(category: string): string {
    const value = category.toLowerCase();
    if (value.includes('electric')) return 'bolt'; if (value.includes('water')) return 'water_drop';
    if (value.includes('mobile')) return 'smartphone'; if (value.includes('internet')) return 'wifi';
    return 'receipt_long';
  }
  setAccount(account: CustomerAccount): void {
    this.customerId.set(account.customerId);
    this.user.set({ name: account.displayName,
      phone: account.phoneNumber ?? '',
      email: account.emailAddress ?? '',
      walletIdentifier: account.walletIdentifier });
    this.refreshWallet();
    this.refreshNotifications();
  }
  clearCustomerContext(): void {
    this.customerId.set(null);
    this.authSession.clear();
    this.balance.set(0); this.pendingAmount.set(0);
    this.transactions.set([]); this.notifications.set([]); this.lastPayment.set(null); this.quote.set(null);
    this.user.set({ ...INITIAL_USER });
  }
  refreshWallet(): void {
    const id = this.customerId(); if (!id) return;
    this.api.wallet(id).subscribe({ next: (wallet) => { this.balance.set(wallet.availableBalance); this.pendingAmount.set(wallet.heldBalance); this.apiError.set(null); }, error: (error: Error) => this.apiError.set(error.message) });
    this.api.history(id).subscribe({ next: (history) => {
      const resolvedHolds = new Map<string, TxStatus>();
      for (const entry of history.entries) {
        if (entry.type === 'HoldCaptured') resolvedHolds.set(entry.reference, 'Completed');
        if (entry.type === 'HoldReleased') resolvedHolds.set(entry.reference, 'Released');
      }
      this.transactions.set(history.entries.filter((entry) => entry.type !== 'HoldCaptured').map((entry) => ({
      ref: entry.reference, date: new Date(entry.createdAt).toLocaleString(), desc: entry.description,
      counterparty: entry.description.match(/^Transfer received from (.+?)(?::|$)/)?.[1]
        ?? entry.description.match(/^Transfer sent to (.+?)(?::|$)/)?.[1],
      type: entry.type.startsWith('Transfer') ? 'Transfer' : entry.type.startsWith('Hold') ? 'Bill Payment' : 'Add Money', amount: entry.availableDelta,
      fee: 0, status: entry.type === 'HoldPlaced' ? (resolvedHolds.get(entry.reference) ?? 'Processing') : entry.type === 'HoldReleased' ? 'Released' : 'Completed',
      icon: entry.type.startsWith('Transfer') ? 'send_money' : 'receipt_long',
      })));
    }, error: (error: Error) => this.apiError.set(error.message) });
  }
  refreshNotifications(): void {
    if (!this.customerId()) return;
    this.api.notifications().subscribe({
      next: (items) => this.notifications.set(items.map((item) => ({ ...item, time: new Date(item.time).toLocaleString() }))),
      error: (error: Error) => this.apiError.set(error.message),
    });
  }
  register(contactIdentifier: string, displayName: string, password: string, emailAddress: string | null, phoneNumber: string | null): Observable<CustomerAccount> {
    return this.authenticate(this.api.register(contactIdentifier, displayName, password, emailAddress, phoneNumber));
  }
  login(identifier: string, password: string): Observable<CustomerAccount> {
    return this.authenticate(this.api.login(identifier, password));
  }
  updateProfile(name: string, email: string, phone: string): Observable<CustomerAccount> {
    return this.api.updateProfile(name, email.trim() || null, phone.trim() || null).pipe(tap((account) => this.setAccount(account)));
  }
  private authenticate(source: Observable<import('./paylink-api').AuthTokenResponse>): Observable<CustomerAccount> {
    return source.pipe(
      tap((token) => {
        if (!token.accessToken) throw new Error('The authentication service did not return a session token.');
        this.authSession.setToken(token.accessToken);
      }),
      switchMap(() => this.api.me()),
      tap((account) => this.setAccount(account)),
      catchError((error: Error) => { this.clearCustomerContext(); return throwError(() => error); }),
    );
  }
  inquire(biller: SahlBiller, serviceCode: string, inputs: Record<string, string>, amount?: number) {
    const id = this.customerId(); if (!id) throw new Error('Create an account before paying a bill.');
    return this.api.inquire(id, biller.code, serviceCode, inputs, amount);
  }
  executeQuote(quote: Quote, key: string) {
    const id = this.customerId(); if (!id) throw new Error('Create an account before paying a bill.');
    return this.api.pay(id, quote.quoteId, key);
  }
  refreshPayment(reference: string) {
    return this.api.payment(reference);
  }
  fundWallet(amount: number) {
    const id = this.customerId(); if (!id) throw new Error('Create an account before adding funds.');
    return this.api.fund(id, amount, `WEB-${crypto.randomUUID()}`);
  }

  private loadLang(): Lang {
    if (!this.isBrowser) return 'en';
    try {
      const saved = localStorage.getItem('sahl_lang');
      return saved === 'ar' ? 'ar' : 'en';
    } catch {
      return 'en';
    }
  }

  private loadTheme(): SahlTheme {
    if (!this.isBrowser) return 'light';
    try {
      return localStorage.getItem('sahl_theme') === 'dark' ? 'dark' : 'light';
    } catch {
      return 'light';
    }
  }

  setLang(lang: Lang): void {
    this.lang.set(lang);
  }

  toggleLang(): void {
    this.lang.update((l) => (l === 'en' ? 'ar' : 'en'));
  }

  toggleTheme(): void {
    this.theme.update((theme) => theme === 'dark' ? 'light' : 'dark');
  }

  toggleBalanceVisible(): void {
    this.balanceVisible.update((v) => !v);
  }

  formatEgp(amount: number, showSign = false): string {
    const abs = Math.abs(amount).toLocaleString('en-US', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
    if (showSign) {
      const prefix = amount < 0 ? '-' : '+';
      return `${prefix}EGP ${abs}`;
    }
    return `EGP ${abs}`;
  }

  walletIdentifierDisplay(): string {
    return formatWalletIdentifier(this.user().walletIdentifier);
  }

  selectBiller(billerId: string): void {
    this.selectedBillerId.set(billerId);
  }

  openTxDrawer(tx: SahlTransaction): void {
    this.selectedTx.set(tx);
  }

  closeTxDrawer(): void {
    this.selectedTx.set(null);
  }

  sendTransfer(recipientContactIdentifier: string, amount: number, reference: string, note?: string): Observable<SahlTransaction> {
    const customerId = this.customerId();
    if (!customerId) return throwError(() => new Error('Sign in before sending a transfer.'));
    return this.api.transfer(customerId, recipientContactIdentifier, amount, reference, note).pipe(map((result) => {
      const tx: SahlTransaction = {
        ref: result.reference,
        date: new Date(result.createdAt).toLocaleString(),
        desc: result.recipientDisplayName,
        type: 'Transfer',
        amount: -result.amount,
        fee: 0,
        status: 'Completed',
        icon: 'send_money',
        note: note?.trim() || undefined,
      };
      this.transactions.update((list) => [tx, ...list]);
      this.refreshWallet();
      return tx;
    }));
  }

  markNotificationRead(id: string): void {
    this.api.markNotificationRead(id).subscribe({ next: () => this.refreshNotifications(), error: (error: Error) => this.apiError.set(error.message) });
  }

  markAllNotificationsRead(): void {
    this.api.markAllNotificationsRead().subscribe({ next: () => this.refreshNotifications(), error: (error: Error) => this.apiError.set(error.message) });
  }

  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.api.changePassword(currentPassword, newPassword);
  }

  submitSupportTicket(category: string, subject: string, message: string) {
    return this.api.createSupportTicket(category, subject, message);
  }

}
