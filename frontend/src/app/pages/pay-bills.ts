import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { BillerCategory, SahlBiller, SahlStore, SahlTransaction } from '../core/sahl-store';
import { SahlShell } from '../layout/shell';
import { EMPTY, Subscription, catchError, interval, startWith, switchMap, takeWhile } from 'rxjs';

type FilterCategory = 'All' | BillerCategory;

@Component({
  selector: 'app-pay-bills',
  imports: [SahlShell, ReactiveFormsModule, RouterLink, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-shell [pageTitle]="store.t().billsTitle">
      <main class="w-full max-w-[1120px] mx-auto p-gutter-md md:p-gutter-lg flex flex-col gap-gutter-lg">
        <!-- Search & Category Filter -->
        <section class="flex flex-col gap-gutter-md">
          <div class="flex flex-col sm:flex-row gap-3 items-stretch sm:items-center justify-between">
            <div class="relative flex-1 max-w-md">
              <mat-icon class="text-[20px] text-light-outline absolute start-3.5 top-3 pointer-events-none">search</mat-icon>
              <input
                type="search"
                [value]="searchQuery()"
                (input)="onSearch($event)"
                [placeholder]="store.t().searchBillersPlaceholder"
                class="min-h-[44px] w-full rounded-md border border-light-outline-variant bg-light-surface-container-lowest ps-10 pe-3.5 py-2 font-body text-body-lg focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/25"
              />
            </div>
            <span class="font-label text-label-sm text-light-on-surface-variant">{{ store.t().billersNote }}</span>
          </div>

          <div class="flex flex-wrap gap-2" role="group" aria-label="Biller categories">
            @for (cat of categories; track cat) {
              <button
                type="button"
                (click)="activeCat.set(cat)"
                class="min-h-[40px] px-4 rounded-lg font-label text-label-md whitespace-nowrap transition-colors"
                [class.bg-light-primary]="activeCat() === cat"
                [class.text-light-on-primary]="activeCat() === cat"
                [class.bg-light-surface-container-lowest]="activeCat() !== cat"
                [class.border]="activeCat() !== cat"
                [class.border-light-outline-variant]="activeCat() !== cat"
                [class.text-light-on-surface]="activeCat() !== cat"
              >
                {{ cat }}
              </button>
            }
          </div>
        </section>

        <!-- Biller Grid + Payment Panel -->
        <div class="grid grid-cols-1 lg:grid-cols-12 gap-gutter-lg items-start">
          <section class="lg:col-span-7 flex flex-col gap-gutter-md">
            @if (filteredBillers().length > 0) {
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-gutter-md">
                @for (b of filteredBillers(); track b.id) {
                  <button
                    type="button"
                    (click)="chooseBiller(b)"
                    class="sahl-biller-option text-start p-gutter-md rounded-xl border transition-colors flex flex-col gap-3"
                    [class.border-light-primary]="selectedBiller().id === b.id"
                    [class.bg-light-primary-tint/40]="selectedBiller().id === b.id"
                    [class.border-light-outline-variant]="selectedBiller().id !== b.id"
                    [class.bg-light-surface-container-lowest]="selectedBiller().id !== b.id"
                    [class.hover:border-light-primary]="selectedBiller().id !== b.id"
                  >
                    <div class="flex items-center justify-between w-full">
                      <span class="sahl-biller-mark sahl-biller-logo-{{ billerLogoType(b) }} w-10 h-10 rounded-md bg-light-primary-tint text-light-primary flex items-center justify-center" aria-hidden="true">
                        <mat-icon class="text-[22px]">{{ billerLogoIcon(b) }}</mat-icon>
                      </span>
                      <span class="font-label text-label-sm text-light-on-surface-variant">{{ b.cat }}</span>
                    </div>
                    <div>
                      <p class="font-title text-title-md text-light-on-surface">{{ b.name }}</p>
                      <p class="font-body text-body-md text-light-on-surface-variant">Tap to pay bill</p>
                    </div>
                  </button>
                }
              </div>
            } @else {
              <div class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-xl text-center flex flex-col items-center gap-2">
                <mat-icon class="text-[32px] text-light-outline">search_off</mat-icon>
                <p class="font-title text-title-md">No billers match your search</p>
                <button
                  type="button"
                  (click)="clearFilters()"
                  class="font-label text-label-md text-light-primary underline"
                >
                  Clear search &amp; filters
                </button>
              </div>
            }
          </section>

          <!-- Bill Payment Flow Panel -->
          <section class="lg:col-span-5 rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
            <div class="flex items-center justify-between border-b border-light-outline-variant pb-3">
              <div>
                <p class="font-label text-label-sm text-light-on-surface-variant">{{ store.t().selectedBillerLbl }}</p>
                <h2 class="font-headline text-headline-md text-light-on-surface">{{ selectedBiller().name }}</h2>
              </div>
              <span class="font-label text-label-sm text-light-primary">{{ selectedBiller().cat }}</span>
            </div>

            <form [formGroup]="billForm" (ngSubmit)="inquireBill()" novalidate class="flex flex-col gap-gutter-md">
              @if (selectedBiller().services.length > 1) {
                <label class="flex flex-col gap-1.5">
                  <span class="font-label text-label-md text-light-on-surface">Service</span>
                  <select [value]="selectedServiceCode()" (change)="selectService($event)" class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2">
                    @for (service of selectedBiller().services; track service.code) { <option [value]="service.code">{{ service.name }}</option> }
                  </select>
                </label>
              }
              @if (selectedService(); as service) {
                <div class="rounded-md bg-light-surface-container-low px-3.5 py-2 font-body text-body-sm">
                  {{ service.name }} · {{ service.category }}
                </div>
              }
              @if (selectedService(); as activeService) {
              @for (field of activeService.requiredFields; track field.key) {
                <label class="flex flex-col gap-1.5">
                  <span class="font-label text-label-md text-light-on-surface">{{ field.displayName }}</span>
                  <input [type]="field.dataType.toLowerCase().includes('number') ? 'number' : 'text'"
                    [value]="fieldValues()[field.key]" (input)="setFieldValue(field.key, $event)"
                    [required]="field.isRequired" [attr.pattern]="field.validationPattern"
                    class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-mono text-mono-md focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/25" />
                  @if (inquireSubmitted() && field.isRequired && !fieldValues()[field.key].trim()) {
                    <span class="font-label text-label-sm text-light-error" role="alert">{{ field.displayName }} is required.</span>
                  }
                </label>
              }
              }
              @if (requiresCustomerAmount()) {
                <label class="flex flex-col gap-1.5">
                  <span class="font-label text-label-md text-light-on-surface">Top-up amount (EGP)</span>
                  <input type="number" [min]="serviceMinimum()" [max]="serviceMaximum()" formControlName="customerAmount"
                    class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-mono text-mono-md" />
                </label>
              }

              <button
                type="submit"
                class="min-h-[44px] w-full rounded-md bg-light-secondary-container text-light-on-secondary-container font-label text-label-lg hover:opacity-95 transition-opacity"
              >
                {{ store.t().checkBillBtn }}
              </button>
            </form>

            @if (store.quote(); as quote) {
              <div class="rounded-lg bg-light-surface-container-low p-gutter-md flex flex-col gap-3">
                <div class="flex items-center justify-between">
                  <span class="font-title text-title-md text-light-on-surface">{{ store.t().billFound }}</span>
                  <span class="font-label text-label-sm text-light-on-surface-variant">Backend quote</span>
                </div>
                <div class="flex flex-col gap-1.5 font-body text-body-md">
                  <div class="flex justify-between">
                    <span>{{ store.t().amountDueLbl }}</span>
                    <span class="font-label tabular-nums">{{ store.formatEgp(quote.principalAmount) }}</span>
                  </div>
                  <div class="flex justify-between">
                    <span>{{ store.t().feeLbl }}</span>
                    <span class="font-label text-success tabular-nums">{{ store.formatEgp(quote.serviceFee) }}</span>
                  </div>
                  <div class="flex justify-between pt-2 border-t border-light-outline-variant font-title text-title-md">
                    <span>{{ store.t().totalToPayLbl }}</span>
                    <span class="tabular-nums">{{ store.formatEgp(quote.totalAmount) }}</span>
                  </div>
                </div>
                <div class="flex flex-col sm:flex-row gap-2 pt-1">
                  <button
                    type="button"
                    (click)="openBillConfirm()"
                    class="flex-1 min-h-[44px] rounded-md bg-light-primary text-light-on-primary font-label text-label-lg hover:bg-light-primary-container transition-colors"
                  >
                    Pay {{ store.formatEgp(totalDue()) }}
                  </button>
                </div>
              </div>
            } @else if (!billResult()) {
              <p class="rounded-lg bg-light-surface-container-low p-gutter-md font-body text-body-md text-light-on-surface-variant">
                Enter the required bill details and request an inquiry to see the amount, backend fee and total.
              </p>
            } @else {
              <!-- Result View -->
              <div
                class="rounded-lg p-gutter-md flex flex-col gap-3"
                [class.bg-success-container]="billResult()?.ok"
                [class.text-on-success-container]="billResult()?.ok"
                [class.bg-light-error-container]="!billResult()?.ok && !isPendingOutcome()"
                [class.text-light-on-error-container]="!billResult()?.ok && !isPendingOutcome()"
                [class.bg-warning-container]="isPendingOutcome()"
                [class.text-on-warning-container]="isPendingOutcome()"
              >
                <div class="flex items-center gap-2.5">
                  <mat-icon class="text-[28px]" [class.sahl-success-pop]="billResult()?.ok" [class.sahl-status-pulse]="isPendingOutcome()">{{ billResult()?.ok ? 'check_circle' : (isPendingOutcome() ? 'schedule' : 'error') }}</mat-icon>
                  <div>
                    <h3 class="font-headline text-headline-md">
                      {{ store.lastPayment()?.status ?? (billResult()?.ok ? 'Completed' : 'Unable to complete payment') }}
                    </h3>
                    <p class="font-body text-body-md">{{ billResult()?.desc }}</p>
                  </div>
                </div>
                <div class="flex flex-wrap gap-2">
                  @if (isPendingOutcome() && store.lastPayment(); as pendingPayment) {
                    <button type="button" (click)="refreshPaymentStatus(pendingPayment.paymentReference)" [disabled]="processing()"
                      class="inline-flex items-center justify-center min-h-[40px] px-4 rounded-md border border-light-outline-variant font-label text-label-md disabled:opacity-60">
                      Refresh payment status
                    </button>
                  }
                  @if (billResult()?.tx; as createdTx) {
                    <button
                      type="button"
                      (click)="store.openTxDrawer(createdTx)"
                      class="inline-flex items-center justify-center min-h-[40px] px-4 rounded-md bg-light-primary text-light-on-primary font-label text-label-md"
                    >
                      {{ store.t().viewTxBtn }}
                    </button>
                  } @else {
                    <a
                      routerLink="/transactions"
                      class="inline-flex items-center justify-center min-h-[40px] px-4 rounded-md bg-light-primary text-light-on-primary font-label text-label-md"
                    >
                      {{ store.t().viewTxBtn }}
                    </a>
                  }
                  <a
                    routerLink="/overview"
                    class="inline-flex items-center justify-center min-h-[40px] px-4 rounded-md border border-light-outline-variant bg-light-surface-container-lowest text-light-on-surface font-label text-label-md"
                  >
                    {{ store.t().backDashBtn }}
                  </a>
                </div>
              </div>
            }
          </section>
        </div>
      </main>
    </app-shell>

    <!-- Bill Payment Confirmation Dialog -->
    @if (confirmModalOpen()) {
      <div
        class="fixed inset-0 z-50 bg-light-on-surface/40 flex items-center justify-center p-4"
        role="dialog"
        aria-modal="true"
        aria-labelledby="billConfirmTitle"
      >
        <div
          class="w-full max-w-md rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md"
        >
          <div class="flex items-center justify-between">
            <h3 id="billConfirmTitle" class="font-headline text-headline-md">{{ store.t().confirmBillTitle }}</h3>
            <button
              type="button"
              (click)="confirmModalOpen.set(false)"
              aria-label="Close"
              class="w-9 h-9 inline-flex items-center justify-center rounded-md hover:bg-light-surface-container-low"
            >
              <mat-icon>close</mat-icon>
            </button>
          </div>
          <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().confirmBillDesc }}</p>
          <div class="rounded-md bg-light-surface-container-low p-3.5 flex flex-col gap-1.5 font-body text-body-md">
            <div class="flex justify-between">
              <span>Biller</span>
              <span class="font-label">{{ selectedBiller().name }}</span>
            </div>
            <div class="flex justify-between">
              <span>Account ID</span>
              <span class="font-mono">{{ primaryInputValue() }}</span>
            </div>
            <div class="flex justify-between">
              <span>Total</span>
              <span class="font-label tabular-nums">{{ store.formatEgp(totalDue()) }}</span>
            </div>
          </div>
          <div class="flex justify-end gap-2">
            <button
              type="button"
              (click)="confirmModalOpen.set(false)"
              class="min-h-[44px] px-4 rounded-md border border-light-outline-variant font-label text-label-lg"
            >
              {{ store.t().cancel }}
            </button>
            <button
              type="button"
              [disabled]="processing()"
              (click)="executeBillPay()"
              class="min-h-[44px] px-5 rounded-md bg-light-primary text-light-on-primary font-label text-label-lg disabled:opacity-60"
            >
              {{ processing() ? 'Processing...' : store.t().confirmPayBtn }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class PayBillsPage {
  readonly store = inject(SahlStore);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private paymentPoll?: Subscription;

  readonly categories: FilterCategory[] = ['All', 'Electricity', 'Water', 'Mobile', 'Internet', 'Other Services'];
  readonly activeCat = signal<FilterCategory>('All');
  readonly searchQuery = signal('');
  readonly inquireSubmitted = signal(false);
  readonly confirmModalOpen = signal(false);
  readonly processing = signal(false);
  readonly balanceTooLow = signal(false);
  readonly billResult = signal<{ ok: boolean; desc: string; tx?: SahlTransaction } | null>(null);
  readonly fieldValues = signal<Record<string, string>>({});
  readonly selectedServiceCode = signal('');

  readonly selectedBiller = computed(() => {
    const id = this.store.selectedBillerId();
    return this.store.billers().find((b) => b.id === id) ?? this.store.billers()[0] ?? {
      id: '', code: '', name: 'No billers available', cat: 'Other Services', icon: 'receipt_long', due: 0, defaultAccount: '', services: [],
    };
  });

  readonly selectedService = computed(() => this.selectedBiller().services.find((service) => service.code === this.selectedServiceCode()) ?? this.selectedBiller().services[0]);
  readonly requiresCustomerAmount = computed(() => this.selectedService()?.amountMode.toLowerCase().includes('customeramount') ?? false);
  readonly serviceMinimum = computed(() => this.selectedService()?.minimumAmount ?? 0);
  readonly serviceMaximum = computed(() => this.selectedService()?.maximumAmount ?? 0);
  readonly firstRequiredFieldLabel = computed(() => this.selectedService()?.requiredFields[0]?.displayName || this.store.t().meterAccountLbl);
  readonly primaryInputValue = computed(() => Object.values(this.fieldValues())[0] || '—');
  readonly totalDue = computed(() => this.store.quote()?.totalAmount ?? 0);

  readonly filteredBillers = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const cat = this.activeCat();
    return this.store.billers().filter(
      (b) => (cat === 'All' || b.cat === cat) && b.name.toLowerCase().includes(q),
    );
  });

  readonly billForm = this.fb.nonNullable.group({
    customerAmount: [0],
  });

  constructor() {
    effect(() => {
      const b = this.selectedBiller();
      this.selectedServiceCode.set(b.services[0]?.code ?? '');
      this.fieldValues.set(Object.fromEntries((b.services[0]?.requiredFields ?? []).map((field) => [field.key, ''])));
    });
    if (this.isPendingOutcome() && this.store.lastPayment())
      this.watchPaymentStatus(this.store.lastPayment()!.paymentReference);
  }

  onSearch(event: Event): void {
    this.searchQuery.set((event.target as HTMLInputElement).value);
  }

  clearFilters(): void {
    this.searchQuery.set('');
    this.activeCat.set('All');
  }

  billerLogoType(biller: SahlBiller): 'aqua' | 'electro' | 'topup' | 'default' {
    const identity = `${biller.code} ${biller.name} ${biller.cat}`.toLowerCase();
    if (/aqua|water|مياه/.test(identity)) return 'aqua';
    if (/electro|electric|كهرب/.test(identity)) return 'electro';
    if (/top\s?up|mobile|موبايل/.test(identity)) return 'topup';
    return 'default';
  }

  billerLogoIcon(biller: SahlBiller): string {
    switch (this.billerLogoType(biller)) {
      case 'aqua': return 'water_drop';
      case 'electro': return 'bolt';
      case 'topup': return 'smartphone';
      default: return biller.icon;
    }
  }

  chooseBiller(b: SahlBiller): void {
    this.store.selectBiller(b.id);
    this.billResult.set(null);
    this.store.quote.set(null);
    this.balanceTooLow.set(false);
    this.fieldValues.set(Object.fromEntries((b.services[0]?.requiredFields ?? []).map((field) => [field.key, ''])));
  }

  setFieldValue(key: string, event: Event): void {
    this.fieldValues.update((values) => ({ ...values, [key]: (event.target as HTMLInputElement).value }));
  }

  selectService(event: Event): void {
    const code = (event.target as HTMLSelectElement).value;
    this.selectedServiceCode.set(code);
    const service = this.selectedBiller().services.find((item) => item.code === code);
    this.fieldValues.set(Object.fromEntries((service?.requiredFields ?? []).map((field) => [field.key, ''])));
    this.store.quote.set(null);
  }

  inquireBill(): void {
    this.inquireSubmitted.set(true);
    const service = this.selectedService();
    if (!service) { this.billResult.set({ ok: false, desc: 'This biller has no active service.' }); return; }
    let invalidInputs = service.requiredFields.some((field) => field.isRequired && !(this.fieldValues()[field.key] ?? '').trim());
    if (!invalidInputs) {
      try {
        invalidInputs = service.requiredFields.some((field) => field.validationPattern && this.fieldValues()[field.key]
          ? !new RegExp(field.validationPattern).test(this.fieldValues()[field.key]) : false);
      } catch { invalidInputs = true; }
    }
    if (this.billForm.invalid || invalidInputs) {
      this.billResult.set({ ok: false, desc: 'Enter the required bill details in the format requested by the service.' });
      return;
    }
    this.billResult.set(null);
    const biller = this.selectedBiller();
    const inputs = this.fieldValues();
    this.processing.set(true);
    const amount = service.amountMode.toLowerCase().includes('customeramount')
      ? Number(this.billForm.controls.customerAmount.value) : undefined;
    this.store.inquire(biller, service.code, inputs, amount).subscribe({
      next: (quote) => { this.store.quote.set(quote); this.processing.set(false); },
      error: (error: Error) => { this.processing.set(false); this.billResult.set({ ok: false, desc: error.message }); },
    });
  }

  isPendingOutcome(): boolean {
    return ['Unknown', 'SentToBiller', 'FundsHeld', 'Initiated'].includes(this.store.lastPayment()?.status ?? '');
  }

  refreshPaymentStatus(reference: string): void {
    this.processing.set(true);
    this.store.refreshPayment(reference).subscribe({
      next: (details) => {
        this.store.lastPayment.set(details.payment);
        this.store.refreshWallet();
        this.billResult.set({ ok: details.payment.status === 'Completed', desc: details.payment.status === 'Unknown' || details.payment.status === 'SentToBiller'
          ? `Payment is still processing. Reference: ${details.payment.paymentReference}`
          : `${details.payment.status} · ${details.payment.paymentReference}${details.payment.failureReason ? ` · ${details.payment.failureReason}` : ''}` });
        this.processing.set(false);
        if (this.isPendingOutcome()) this.watchPaymentStatus(reference);
      }, error: (error: Error) => { this.processing.set(false); this.billResult.set({ ok: false, desc: error.message }); },
    });
  }

  openBillConfirm(): void {
    this.inquireSubmitted.set(true);
    if (this.billForm.invalid) return;
    this.balanceTooLow.set(false);
    if (!this.store.customerId()) { this.billResult.set({ ok: false, desc: 'Create an account before paying a bill.' }); return; }
    if (!this.store.quote()) { this.billResult.set({ ok: false, desc: 'Check the bill and review its quote before paying.' }); return; }
    this.confirmModalOpen.set(true);
  }

  executeBillPay(): void {
    this.processing.set(true);
    const quote = this.store.quote();
    if (!quote) { this.processing.set(false); return; }
    const idempotencyKey = `web-${quote.quoteId}`;
    this.store.executeQuote(quote, idempotencyKey).subscribe({
      next: (payment) => {
        this.processing.set(false); this.confirmModalOpen.set(false); this.store.lastPayment.set(payment);
        this.store.refreshWallet();
        const pending = ['Unknown', 'SentToBiller', 'FundsHeld', 'Initiated'].includes(payment.status);
        this.billResult.set({ ok: payment.status === 'Completed', desc: pending
          ? `Payment is still processing. Reference: ${payment.paymentReference}`
          : `${payment.status} · ${payment.paymentReference}${payment.failureReason ? ` · ${payment.failureReason}` : ''}` });
        if (pending) this.watchPaymentStatus(payment.paymentReference);
      }, error: (error: Error) => {
        this.processing.set(false); this.confirmModalOpen.set(false); this.billResult.set({ ok: false, desc: error.message });
      },
    });
  }

  private watchPaymentStatus(reference: string): void {
    this.paymentPoll?.unsubscribe();
    this.paymentPoll = interval(5000).pipe(
      startWith(0),
      switchMap(() => this.store.refreshPayment(reference).pipe(catchError(() => EMPTY))),
      takeWhile((details) => ['Initiated', 'FundsHeld', 'SentToBiller', 'Unknown'].includes(details.payment.status), true),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe((details) => {
      this.store.lastPayment.set(details.payment);
      this.store.refreshWallet();
      if (!['Initiated', 'FundsHeld', 'SentToBiller', 'Unknown'].includes(details.payment.status)) {
        const payment = details.payment;
        this.billResult.set({ ok: payment.status === 'Completed', desc: `${payment.status} · ${payment.paymentReference}${payment.failureReason ? ` · ${payment.failureReason}` : ''}` });
        this.paymentPoll = undefined;
      }
    });
  }

  showResult(ok: boolean, tx?: SahlTransaction): void {
    this.billResult.set({
      ok,
      tx,
      desc: ok && tx
        ? `Ref: ${tx.ref} · Just now · ${this.store.formatEgp(this.totalDue())}`
        : 'Unable to complete the bill payment. Check the details and try again.',
    });
  }
}
