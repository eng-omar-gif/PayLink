import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { Router } from '@angular/router';
import { AuthSession } from '../core/auth-session';
import { AdminPaymentSummary, Biller, CustomerAccount, PayLinkApi, ReconciliationDifference } from '../core/paylink-api';

@Component({
  selector: 'app-admin',
  imports: [DatePipe, DecimalPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="min-h-dvh bg-light-background text-light-on-background">
      <header class="border-b border-light-outline-variant bg-light-surface-container-lowest">
        <div class="mx-auto flex max-w-7xl items-center justify-between px-4 py-4 sm:px-6 lg:px-8">
          <div class="flex items-center gap-3"><span class="grid h-10 w-10 place-items-center rounded-xl bg-light-primary text-white font-bold">S</span><div><p class="font-headline text-title-md">SAHL <span class="text-light-primary">Operations</span></p><p class="text-label-sm text-light-on-surface-variant">Administrator workspace</p></div></div>
          <div class="flex items-center gap-3"><span class="hidden text-label-md text-light-on-surface-variant sm:block">admin@gmail.com</span><button class="min-h-10 rounded-xl border border-light-outline-variant px-4 text-label-md font-semibold hover:bg-light-background" (click)="signOut()">Sign out</button></div>
        </div>
      </header>

      <main class="mx-auto max-w-7xl px-4 py-7 sm:px-6 lg:px-8">
        <div class="flex flex-col gap-5 sm:flex-row sm:items-end sm:justify-between">
          <div><p class="text-label-sm font-semibold uppercase tracking-[.16em] text-light-primary">Operations overview</p><h1 class="mt-1 font-headline text-headline-lg">Good day, Admin</h1><p class="mt-2 text-body-md text-light-on-surface-variant">Review account verification, monitor bill payments and investigate settlement differences.</p></div>
          <button class="inline-flex min-h-11 items-center justify-center gap-2 rounded-xl bg-light-primary px-4 font-semibold text-white disabled:opacity-60" [disabled]="running()" (click)="runReconciliation()">{{ running() ? 'Running…' : 'Run daily reconciliation' }}</button>
        </div>

        @if (notice()) { <p class="mt-5 rounded-xl border border-light-outline-variant bg-light-surface-container-lowest px-4 py-3 text-body-sm" role="status">{{ notice() }}</p> }
        <section class="mt-7 grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <article class="rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest p-5"><p class="text-label-md text-light-on-surface-variant">Payments monitored</p><p class="mt-3 font-headline text-headline-lg">{{ payments().length }}</p><p class="mt-1 text-label-sm text-light-on-surface-variant">Latest records</p></article>
          <article class="rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest p-5"><p class="text-label-md text-light-on-surface-variant">In progress</p><p class="mt-3 font-headline text-headline-lg text-amber-700">{{ inProgressCount() }}</p><p class="mt-1 text-label-sm text-light-on-surface-variant">Awaiting admin decision</p></article>
          <article class="rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest p-5"><p class="text-label-md text-light-on-surface-variant">Basic accounts</p><p class="mt-3 font-headline text-headline-lg">{{ verifications().length }}</p><p class="mt-1 text-label-sm text-light-on-surface-variant">Eligible for verification review</p></article>
          <article class="rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest p-5"><p class="text-label-md text-light-on-surface-variant">Open settlement differences</p><p class="mt-3 font-headline text-headline-lg" [class.text-light-error]="differences().length > 0">{{ differences().length }}</p><p class="mt-1 text-label-sm text-light-on-surface-variant">Require investigation</p></article>
        </section>

        <section class="mt-8 grid gap-6 xl:grid-cols-[1.35fr_.85fr]">
          <article class="overflow-hidden rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest">
            <div class="flex items-center justify-between gap-4 border-b border-light-outline-variant px-5 py-4"><div><h2 class="font-headline text-title-lg">Bill payment requests</h2><p class="mt-1 text-label-sm text-light-on-surface-variant">Approve to capture held funds, or reject to release the hold back to the customer.</p></div><button class="min-h-10 rounded-lg border border-light-outline-variant px-3 text-label-sm font-semibold" (click)="loadPayments()">Refresh</button></div>
            @if (paymentError()) { <p class="p-5 text-body-sm text-light-error" role="alert">{{ paymentError() }}</p> }
            @else if (!payments().length) { <p class="p-5 text-body-sm text-light-on-surface-variant">No payment records are available.</p> }
            @else {
              <div class="overflow-x-auto"><table class="w-full min-w-[900px] text-left text-label-md"><thead class="bg-light-background text-light-on-surface-variant"><tr><th class="px-5 py-3 font-semibold">Reference</th><th class="px-4 py-3 font-semibold">Biller</th><th class="px-4 py-3 font-semibold">Status</th><th class="px-4 py-3 text-right font-semibold">Total (EGP)</th><th class="px-5 py-3 text-right font-semibold">Created</th><th class="px-5 py-3 text-right font-semibold">Decision</th></tr></thead><tbody>@for (payment of payments(); track payment.paymentId) { <tr class="border-t border-light-outline-variant"><td class="px-5 py-3 font-mono text-label-sm">{{ payment.paymentReference }}</td><td class="px-4 py-3">{{ payment.billerCode }}<span class="block text-label-sm text-light-on-surface-variant">{{ payment.serviceCode }}</span></td><td class="px-4 py-3"><span class="rounded-full bg-light-background px-2.5 py-1 text-label-sm" [class.text-amber-700]="isOpen(payment.status)" [class.text-emerald-700]="payment.status === 'Completed'">{{ displayPaymentStatus(payment) }}</span></td><td class="px-4 py-3 text-right font-semibold">{{ payment.totalAmount | number:'1.2-2' }}</td><td class="px-5 py-3 text-right text-label-sm text-light-on-surface-variant">{{ payment.createdAt | date:'short' }}</td><td class="px-5 py-3"><div class="flex justify-end gap-2">@if (canApprove(payment)) { <button class="min-h-9 rounded-lg bg-light-primary px-3 text-label-sm font-semibold text-white disabled:opacity-60" [disabled]="workingId() === payment.paymentId" (click)="approvePayment(payment)">{{ payment.status === 'SentToBiller' ? 'Retry capture' : 'Approve' }}</button> } @if (canReject(payment)) { <button class="min-h-9 rounded-lg border border-light-error px-3 text-label-sm font-semibold text-light-error disabled:opacity-60" [disabled]="workingId() === payment.paymentId" (click)="rejectPayment(payment)">{{ payment.status === 'Failed' ? 'Retry release' : 'Reject' }}</button> }</div></td></tr> }</tbody></table></div>
            }
          </article>

          <article class="overflow-hidden rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest">
            <div class="border-b border-light-outline-variant px-5 py-4"><h2 class="font-headline text-title-lg">Verification review</h2><p class="mt-1 text-label-sm text-light-on-surface-variant">Approve eligible account verification to apply the higher daily limit.</p></div>
            @if (verificationError()) { <p class="p-5 text-body-sm text-light-error" role="alert">{{ verificationError() }}</p> }
            @else if (!verifications().length) { <p class="p-5 text-body-sm text-light-on-surface-variant">No basic accounts are awaiting review.</p> }
            @else { <div class="divide-y divide-light-outline-variant">@for (account of verifications(); track account.customerId) { <div class="flex items-center justify-between gap-3 px-5 py-4"><div class="min-w-0"><p class="truncate font-semibold">{{ account.displayName }}</p><p class="mt-1 truncate text-label-sm text-light-on-surface-variant">{{ account.contactIdentifier }} · {{ account.createdAt | date:'mediumDate' }}</p></div><button class="shrink-0 rounded-lg bg-light-primary px-3 py-2 text-label-sm font-semibold text-white disabled:opacity-60" [disabled]="workingId() === account.customerId" (click)="approve(account)">{{ workingId() === account.customerId ? 'Saving…' : 'Approve' }}</button></div> }</div> }
          </article>
        </section>

        <section class="mt-6 overflow-hidden rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest">
          <div class="flex items-center justify-between gap-4 border-b border-light-outline-variant px-5 py-4"><div><h2 class="font-headline text-title-lg">Settlement differences</h2><p class="mt-1 text-label-sm text-light-on-surface-variant">Review flags; marking reviewed does not change a payment or wallet balance.</p></div><button class="min-h-10 rounded-lg border border-light-outline-variant px-3 text-label-sm font-semibold" (click)="loadDifferences()">Refresh</button></div>
          @if (differenceError()) { <p class="p-5 text-body-sm text-light-error" role="alert">{{ differenceError() }}</p> }
          @else if (!differences().length) { <p class="p-5 text-body-sm text-light-on-surface-variant">No open differences.</p> }
          @else { <div class="divide-y divide-light-outline-variant">@for (difference of differences(); track difference.id) { <div class="flex flex-col gap-3 px-5 py-4 sm:flex-row sm:items-center sm:justify-between"><div><p class="font-semibold">{{ difference.billerCode }} · {{ difference.kind }}</p><p class="mt-1 font-mono text-label-sm text-light-on-surface-variant">{{ difference.paymentReference }} · {{ difference.businessDate }}</p><p class="mt-1 text-body-sm">{{ difference.detail }}</p></div><button class="min-h-10 shrink-0 rounded-lg border border-light-outline-variant px-3 text-label-sm font-semibold hover:bg-light-background" [disabled]="workingId() === difference.id" (click)="review(difference)">Mark reviewed</button></div> }</div> }
        </section>

        <section class="mt-6 grid gap-4 md:grid-cols-2">
          <article class="overflow-hidden rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest">
            <div class="border-b border-light-outline-variant px-5 py-4"><h2 class="font-headline text-title-lg">Biller and service catalog</h2><p class="mt-1 text-label-sm text-light-on-surface-variant">Add, edit, or disable catalog entries. Every change requires a reason and is audited.</p></div>
            <details class="border-b border-light-outline-variant px-5 py-4">
              <summary class="cursor-pointer font-semibold text-light-primary">Add biller</summary>
              <form class="mt-4 grid gap-3 sm:grid-cols-2" (submit)="addBiller($event)">
                <input name="code" required maxlength="30" placeholder="Code (e.g. NEWBILLER)" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm">
                <input name="name" required maxlength="100" placeholder="Display name" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm">
                <input name="protocolType" required maxlength="15" placeholder="Protocol (REST/JSON)" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm">
                <input name="responseMode" required maxlength="15" placeholder="Response mode (Immediate)" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm">
                <input name="adapterKey" required maxlength="60" placeholder="Registered adapter key" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm">
                <input name="requestTimeoutSeconds" type="number" min="1" max="255" value="10" required placeholder="Timeout seconds" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm">
                <input name="reason" required maxlength="300" placeholder="Reason for this change" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm sm:col-span-2">
                <button class="min-h-10 rounded-lg bg-light-primary px-4 text-sm font-semibold text-white disabled:opacity-60 sm:col-span-2" [disabled]="workingId() === 'catalog'">{{ workingId() === 'catalog' ? 'Saving…' : 'Create biller' }}</button>
              </form>
            </details>
            @if (catalogError()) { <p class="p-5 text-body-sm text-light-error" role="alert">{{ catalogError() }}</p> }
            @else if (!billers().length) { <p class="p-5 text-body-sm text-light-on-surface-variant">No active billers.</p> }
            @else { <div class="divide-y divide-light-outline-variant">@for (biller of billers(); track biller.id) {
              <div class="px-5 py-4">
                <div class="flex items-start justify-between gap-3"><div><p class="font-semibold">{{ biller.name }} <span class="text-label-sm text-light-on-surface-variant">{{ biller.code }}</span></p><p class="mt-1 text-label-sm text-light-on-surface-variant">{{ biller.protocolType }} · {{ biller.responseMode }} · {{ biller.adapterKey }} · {{ biller.requestTimeoutSeconds }}s</p></div><button class="min-h-9 rounded-lg border border-light-outline-variant px-3 text-label-sm font-semibold text-light-error hover:bg-light-background" [disabled]="workingId() === biller.id" (click)="disableBiller(biller)">Disable biller</button></div>
                <details class="mt-3"><summary class="cursor-pointer text-label-sm font-semibold text-light-primary">Edit biller details</summary><form class="mt-3 grid gap-3 sm:grid-cols-2" (submit)="updateBiller($event, biller)"><input name="name" required maxlength="100" [value]="biller.name" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><input name="protocolType" required maxlength="15" [value]="biller.protocolType" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><input name="responseMode" required maxlength="15" [value]="biller.responseMode" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><input name="adapterKey" required maxlength="60" [value]="biller.adapterKey" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><input name="requestTimeoutSeconds" type="number" min="1" max="255" required [value]="biller.requestTimeoutSeconds" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><input name="reason" required maxlength="300" placeholder="Reason for this change" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><button class="rounded-lg bg-light-primary px-3 py-2 text-sm font-semibold text-white">Save biller</button></form></details>
                <details class="mt-4 rounded-xl bg-light-background p-3"><summary class="cursor-pointer text-label-sm font-semibold">Add service to {{ biller.code }}</summary><form class="mt-3 grid gap-3 sm:grid-cols-2" (submit)="addService($event, biller)"><input name="code" required maxlength="40" placeholder="Service code" class="rounded-lg border border-light-outline-variant bg-white px-3 py-2 text-sm"><input name="name" required maxlength="100" placeholder="Service name" class="rounded-lg border border-light-outline-variant bg-white px-3 py-2 text-sm"><input name="category" required maxlength="15" placeholder="Category" class="rounded-lg border border-light-outline-variant bg-white px-3 py-2 text-sm"><select name="amountMode" class="rounded-lg border border-light-outline-variant bg-white px-3 py-2 text-sm"><option>BillAmount</option><option>CustomerAmount</option></select><input name="minimumAmount" type="number" min="0" step="0.01" required placeholder="Minimum amount" class="rounded-lg border border-light-outline-variant bg-white px-3 py-2 text-sm"><input name="maximumAmount" type="number" min="0.01" step="0.01" required placeholder="Maximum amount" class="rounded-lg border border-light-outline-variant bg-white px-3 py-2 text-sm"><textarea name="requiredFields" rows="3" placeholder='Required fields JSON, e.g. [{"key":"phoneNumber","displayName":"Mobile number","dataType":"Phone","isRequired":true,"validationPattern":"^(\\+?20|0)?1[0125][0-9]{8}$","sortOrder":1}]' class="rounded-lg border border-light-outline-variant bg-white px-3 py-2 text-xs sm:col-span-2"></textarea><input name="reason" required maxlength="300" placeholder="Reason for this change" class="rounded-lg border border-light-outline-variant bg-white px-3 py-2 text-sm sm:col-span-2"><button class="rounded-lg bg-light-primary px-3 py-2 text-sm font-semibold text-white sm:col-span-2">Create service</button></form></details>
                <div class="mt-3 divide-y divide-light-outline-variant rounded-xl border border-light-outline-variant">@for (service of biller.services; track service.id) { <details class="px-3 py-3"><summary class="cursor-pointer text-sm font-semibold">{{ service.name }} <span class="font-normal text-light-on-surface-variant">{{ service.code }} · {{ service.amountMode }} · {{ service.minimumAmount }}–{{ service.maximumAmount }} EGP</span></summary><div class="mt-3 flex flex-wrap gap-2"><details class="min-w-0 flex-1"><summary class="cursor-pointer text-label-sm font-semibold text-light-primary">Edit service</summary><form class="mt-3 grid gap-2 sm:grid-cols-2" (submit)="updateService($event, biller, service)"><input name="name" required maxlength="100" [value]="service.name" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><input name="category" required maxlength="15" [value]="service.category" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><select name="amountMode" [value]="service.amountMode" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><option>BillAmount</option><option>CustomerAmount</option></select><input name="minimumAmount" type="number" min="0" step="0.01" required [value]="service.minimumAmount" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><input name="maximumAmount" type="number" min="0.01" step="0.01" required [value]="service.maximumAmount" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm"><textarea name="requiredFields" rows="3" [value]="fieldsJson(service)" class="rounded-lg border border-light-outline-variant px-3 py-2 text-xs sm:col-span-2"></textarea><input name="reason" required maxlength="300" placeholder="Reason for this change" class="rounded-lg border border-light-outline-variant px-3 py-2 text-sm sm:col-span-2"><button class="rounded-lg bg-light-primary px-3 py-2 text-sm font-semibold text-white">Save service</button></form></details><button class="rounded-lg border border-light-error px-3 py-2 text-label-sm font-semibold text-light-error" [disabled]="workingId() === service.id" (click)="disableService(biller, service)">Disable service</button></div></details> }</div>
              </div>
            }</div> }
          </article>
          <article class="rounded-2xl border border-light-outline-variant bg-light-surface-container-lowest p-5"><p class="font-headline text-title-lg">Admin responsibilities</p><ul class="mt-3 list-inside list-disc space-y-2 text-body-sm text-light-on-surface-variant"><li>Approve or reject user bill requests. Approval captures the reserved amount; rejection releases it to the available balance.</li><li>Approve eligible customer verification.</li><li>Run settlement reconciliation and review flagged differences.</li><li>Manage the active biller catalog through audited actions.</li></ul></article>
        </section>
      </main>
    </div>
  `,
})
export class AdminPage implements OnInit {
  private readonly api = inject(PayLinkApi);
  private readonly session = inject(AuthSession);
  private readonly router = inject(Router);

  readonly payments = signal<AdminPaymentSummary[]>([]);
  readonly billers = signal<Biller[]>([]);
  readonly verifications = signal<CustomerAccount[]>([]);
  readonly differences = signal<ReconciliationDifference[]>([]);
  readonly paymentError = signal('');
  readonly verificationError = signal('');
  readonly differenceError = signal('');
  readonly catalogError = signal('');
  readonly notice = signal('');
  readonly running = signal(false);
  readonly workingId = signal('');
  readonly inProgressCount = computed(() => this.payments().filter((payment) => this.isOpen(payment.status)).length);

  ngOnInit(): void { this.refresh(); }

  refresh(): void { this.loadPayments(); this.loadVerifications(); this.loadDifferences(); this.loadCatalog(); }
  loadPayments(): void {
    this.paymentError.set('');
    this.api.adminPayments().subscribe({ next: (rows) => this.payments.set(rows), error: (error: Error) => this.paymentError.set(error.message) });
  }
  loadVerifications(): void {
    this.verificationError.set('');
    this.api.verificationReview().subscribe({ next: (rows) => this.verifications.set(rows), error: (error: Error) => this.verificationError.set(error.message) });
  }
  loadDifferences(): void {
    this.differenceError.set('');
    this.api.adminDifferences().subscribe({ next: (rows) => this.differences.set(rows), error: (error: Error) => this.differenceError.set(error.message) });
  }
  loadCatalog(): void {
    this.catalogError.set('');
    this.api.billers().subscribe({ next: (rows) => this.billers.set(rows), error: (error: Error) => this.catalogError.set(error.message) });
  }
  addBiller(event: Event): void {
    event.preventDefault();
    const form = event.currentTarget as HTMLFormElement;
    const values = new FormData(form);
    const reason = this.formText(values, 'reason');
    this.workingId.set('catalog');
    this.api.addBiller({
      code: this.formText(values, 'code'), name: this.formText(values, 'name'),
      protocolType: this.formText(values, 'protocolType'), responseMode: this.formText(values, 'responseMode'),
      adapterKey: this.formText(values, 'adapterKey'), requestTimeoutSeconds: Number(values.get('requestTimeoutSeconds')),
    }, reason).subscribe({
      next: (biller) => { this.workingId.set(''); this.notice.set(`${biller.code} was added to the catalog.`); form.reset(); this.loadCatalog(); },
      error: (error: Error) => { this.workingId.set(''); this.notice.set(error.message); },
    });
  }
  updateBiller(event: Event, biller: Biller): void {
    event.preventDefault();
    const values = new FormData(event.currentTarget as HTMLFormElement);
    this.workingId.set(biller.id);
    this.api.updateBiller(biller.code, {
      name: this.formText(values, 'name'), protocolType: this.formText(values, 'protocolType'),
      responseMode: this.formText(values, 'responseMode'), adapterKey: this.formText(values, 'adapterKey'),
      requestTimeoutSeconds: Number(values.get('requestTimeoutSeconds')),
    }, this.formText(values, 'reason')).subscribe({
      next: () => { this.workingId.set(''); this.notice.set(`${biller.code} was updated.`); this.loadCatalog(); },
      error: (error: Error) => { this.workingId.set(''); this.notice.set(error.message); },
    });
  }
  addService(event: Event, biller: Biller): void {
    event.preventDefault();
    const form = event.currentTarget as HTMLFormElement;
    const values = new FormData(form);
    let requiredFields;
    try { requiredFields = this.parseFields(this.formText(values, 'requiredFields')); }
    catch (error) { this.notice.set(error instanceof Error ? error.message : 'Required fields JSON is invalid.'); return; }
    this.workingId.set(biller.id);
    this.api.addBillerService(biller.code, {
      code: this.formText(values, 'code'), name: this.formText(values, 'name'),
      category: this.formText(values, 'category'), amountMode: this.formText(values, 'amountMode'),
      minimumAmount: Number(values.get('minimumAmount')), maximumAmount: Number(values.get('maximumAmount')), requiredFields,
    }, this.formText(values, 'reason')).subscribe({
      next: () => { this.workingId.set(''); this.notice.set(`Service added to ${biller.code}.`); form.reset(); this.loadCatalog(); },
      error: (error: Error) => { this.workingId.set(''); this.notice.set(error.message); },
    });
  }
  updateService(event: Event, biller: Biller, service: Biller['services'][number]): void {
    event.preventDefault();
    const values = new FormData(event.currentTarget as HTMLFormElement);
    let requiredFields;
    try { requiredFields = this.parseFields(this.formText(values, 'requiredFields')); }
    catch (error) { this.notice.set(error instanceof Error ? error.message : 'Required fields JSON is invalid.'); return; }
    this.workingId.set(service.id);
    this.api.updateBillerService(biller.code, service.code, {
      name: this.formText(values, 'name'), category: this.formText(values, 'category'),
      amountMode: this.formText(values, 'amountMode'), minimumAmount: Number(values.get('minimumAmount')),
      maximumAmount: Number(values.get('maximumAmount')), requiredFields,
    }, this.formText(values, 'reason')).subscribe({
      next: () => { this.workingId.set(''); this.notice.set(`${service.code} was updated.`); this.loadCatalog(); },
      error: (error: Error) => { this.workingId.set(''); this.notice.set(error.message); },
    });
  }
  disableBiller(biller: Biller): void {
    const reason = window.prompt(`Reason for disabling ${biller.code}:`);
    if (!reason?.trim()) return;
    this.workingId.set(biller.id);
    this.api.disableBiller(biller.code, reason.trim()).subscribe({
      next: () => { this.workingId.set(''); this.billers.update((rows) => rows.filter((row) => row.id !== biller.id)); this.notice.set(`${biller.code} was disabled for new operations.`); },
      error: (error: Error) => { this.workingId.set(''); this.notice.set(error.message); },
    });
  }
  disableService(biller: Biller, service: Biller['services'][number]): void {
    const reason = window.prompt(`Reason for disabling ${biller.code}/${service.code}:`);
    if (!reason?.trim()) return;
    this.workingId.set(service.id);
    this.api.disableBillerService(biller.code, service.code, reason.trim()).subscribe({
      next: () => {
        this.workingId.set('');
        this.billers.update((rows) => rows.map((row) => row.id === biller.id
          ? { ...row, services: row.services.filter((item) => item.id !== service.id) } : row));
        this.notice.set(`${service.code} was disabled for new operations.`);
      },
      error: (error: Error) => { this.workingId.set(''); this.notice.set(error.message); },
    });
  }
  fieldsJson(service: Biller['services'][number]): string { return JSON.stringify(service.requiredFields, null, 2); }
  private formText(values: FormData, key: string): string { return String(values.get(key) ?? '').trim(); }
  private parseFields(text: string): Biller['services'][number]['requiredFields'] {
    if (!text.trim()) return [];
    const fields: unknown = JSON.parse(text);
    if (!Array.isArray(fields) || fields.some((field) => typeof field !== 'object' || field === null
      || typeof field.key !== 'string' || typeof field.displayName !== 'string' || typeof field.dataType !== 'string'
      || typeof field.isRequired !== 'boolean' || (field.validationPattern !== null && typeof field.validationPattern !== 'string')
      || typeof field.sortOrder !== 'number')) {
      throw new Error('Required fields must be a JSON array with key, displayName, dataType, isRequired, validationPattern, and sortOrder.');
    }
    return fields;
  }
  approve(account: CustomerAccount): void {
    this.workingId.set(account.customerId);
    this.api.approveVerification(account.customerId).subscribe({
      next: () => { this.workingId.set(''); this.verifications.update((rows) => rows.filter((row) => row.customerId !== account.customerId)); this.notice.set(`${account.displayName} was approved for verification.`); },
      error: (error: Error) => { this.workingId.set(''); this.notice.set(error.message); },
    });
  }
  canApprove(payment: AdminPaymentSummary): boolean {
    return (payment.status === 'FundsHeld' || (payment.status === 'Initiated' && payment.fundsHoldStatus === 'Active'))
      || (payment.status === 'SentToBiller' && payment.lastStateReason?.startsWith('admin_approval_accepted_by:') === true);
  }
  canReject(payment: AdminPaymentSummary): boolean {
    return (payment.status === 'FundsHeld' || (payment.status === 'Initiated' && payment.fundsHoldStatus === 'Active'))
      || (payment.status === 'Failed' && payment.failureReason?.startsWith('admin_rejected_by:') === true);
  }
  displayPaymentStatus(payment: AdminPaymentSummary): string {
    return payment.status === 'Initiated' && payment.fundsHoldStatus === 'Active' ? 'Funds held · awaiting admin' : payment.status;
  }
  approvePayment(payment: AdminPaymentSummary): void {
    this.workingId.set(payment.paymentId); this.notice.set('');
    this.api.approvePayment(payment.paymentReference).subscribe({
      next: (result) => { this.workingId.set(''); this.paymentError.set(''); this.notice.set(result.status === 'Completed'
        ? `${payment.paymentReference} approved. Held funds were captured.`
        : `Approval recorded. Current status: ${result.status}.`); this.loadPayments(); },
      error: (error: Error) => { this.workingId.set(''); this.paymentError.set(error.message); },
    });
  }
  rejectPayment(payment: AdminPaymentSummary): void {
    const reason = window.prompt(`Reason for rejecting ${payment.paymentReference}:`, payment.failureReason ?? '');
    if (!reason?.trim()) return;
    this.workingId.set(payment.paymentId); this.notice.set('');
    this.api.rejectPayment(payment.paymentReference, reason.trim()).subscribe({
      next: (result) => { this.workingId.set(''); this.paymentError.set(''); this.notice.set(result.status === 'Refunded'
        ? `${payment.paymentReference} rejected. Held funds were released to the customer.`
        : `Rejection recorded. Current status: ${result.status}.`); this.loadPayments(); },
      error: (error: Error) => { this.workingId.set(''); this.paymentError.set(error.message); },
    });
  }
  review(difference: ReconciliationDifference): void {
    this.workingId.set(difference.id);
    this.api.reviewDifference(difference.id).subscribe({
      next: () => { this.workingId.set(''); this.differences.update((rows) => rows.filter((row) => row.id !== difference.id)); this.notice.set(`${difference.paymentReference} was marked reviewed. No payment state or balance was changed.`); },
      error: (error: Error) => { this.workingId.set(''); this.notice.set(error.message); },
    });
  }
  runReconciliation(): void {
    this.running.set(true); this.notice.set('');
    this.api.runReconciliation().subscribe({
      next: () => { this.running.set(false); this.notice.set('Daily reconciliation finished. Refresh the differences list to review any new flags.'); this.loadDifferences(); this.loadPayments(); },
      error: (error: Error) => { this.running.set(false); this.notice.set(error.message); },
    });
  }
  isOpen(status: string): boolean { return ['Initiated', 'FundsHeld', 'SentToBiller', 'Unknown'].includes(status); }
  signOut(): void { this.session.clear(); void this.router.navigateByUrl('/admin/login'); }
}
