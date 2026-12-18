import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatIconModule } from '@angular/material/icon';
import { SahlStore } from '../core/sahl-store';
import { SahlShell } from '../layout/shell';

@Component({
  selector: 'app-my-wallet',
  imports: [SahlShell, ReactiveFormsModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-shell [pageTitle]="store.t().walletTitle">
      <main class="w-full max-w-[1120px] mx-auto p-gutter-md md:p-gutter-lg flex flex-col gap-gutter-lg">
        <!-- Balance & Add Money Row -->
        <section class="grid grid-cols-1 lg:grid-cols-12 gap-gutter-lg">
          <!-- Balance & Wallet ID Card -->
          <article
            class="sahl-ocean-panel relative overflow-hidden lg:col-span-5 rounded-2xl bg-gradient-to-br from-[#155EEF] via-[#2789D8] to-[#48C6C8] border border-white/15 p-gutter-lg flex flex-col justify-between gap-gutter-md text-white shadow-[0_24px_56px_-36px_rgba(21,94,239,0.65)]"
          >
            <div class="flex flex-col gap-3">
              <span class="relative z-10 font-label text-label-sm text-white/80">{{ store.t().demoWalletBadge }}</span>
              <div>
                <p class="relative z-10 font-label text-label-md text-white/80">{{ store.t().availBalance }}</p>
                <p class="relative z-10 font-headline text-display-lg-mobile sm:text-display-lg text-white tabular-nums">
                  {{ store.formatEgp(store.balance()) }}
                </p>
              </div>
              <div class="relative z-10 rounded-xl border border-white/20 bg-light-surface-container-lowest/10 p-3 flex items-center justify-between">
                <span class="font-body text-body-md text-white/80">{{ store.t().pendingAmt }}</span>
                <span class="font-label text-label-lg text-white tabular-nums">
                  {{ store.formatEgp(store.pendingAmount()) }}
                </span>
              </div>
              <div class="relative z-10 rounded-xl border border-white/20 bg-light-surface-container-lowest/10 p-3 flex items-center justify-between gap-2">
                <div>
                  <p class="font-label text-label-sm text-white/75">{{ store.t().walletIdentifier }}</p>
                  <p dir="ltr" class="wallet-identifier font-mono text-mono-md text-white">{{ store.walletIdentifierDisplay() }}</p>
                </div>
                <button
                  type="button"
                  (click)="copyWalletIdentifier()"
                  class="inline-flex items-center gap-1.5 min-h-[36px] px-3 rounded-lg bg-light-surface-container-lowest text-light-primary font-label text-label-md hover:bg-light-primary-tint transition-colors"
                >
                  <mat-icon class="text-[16px]">content_copy</mat-icon>
                  <span>{{ copied() ? store.t().copied : store.t().copy }}</span>
                </button>
              </div>
            </div>
          </article>

          <!-- Add Money Interactive Flow -->
          <article
            class="lg:col-span-7 rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md"
          >
            <div class="flex items-center justify-between">
              <h2 class="font-headline text-headline-md text-light-on-surface">{{ store.t().addMoneyTitle }}</h2>
              <span class="font-label text-label-sm text-light-on-surface-variant">{{ store.t().demoOnly }}</span>
            </div>

            @if (!resultState()) {
              <form [formGroup]="addForm" (ngSubmit)="reviewAddMoney()" novalidate class="flex flex-col gap-gutter-md">
                <div class="flex flex-col gap-2">
                  <span class="font-label text-label-md text-light-on-surface">{{ store.t().chooseMethod }}</span>
                  <div class="grid grid-cols-1 gap-2.5">
                    @for (m of methods; track m.value) {
                      <label
                        class="cursor-pointer rounded-md border p-3 flex items-center gap-2.5 transition-colors"
                        [class.border-light-primary]="addForm.controls.method.value === m.value"
                        [class.bg-light-primary-tint/40]="addForm.controls.method.value === m.value"
                        [class.border-light-outline-variant]="addForm.controls.method.value !== m.value"
                      >
                        <input
                          type="radio"
                          formControlName="method"
                          [value]="m.value"
                          class="text-light-primary focus:ring-light-primary"
                        />
                        <span class="font-label text-label-md">{{ m.label }}</span>
                      </label>
                    }
                  </div>
                </div>

                <label class="flex flex-col gap-1.5">
                  <span class="font-label text-label-md text-light-on-surface">{{ store.t().enterAmtEgp }}</span>
                  <div class="flex flex-wrap gap-2 mb-1">
                    @for (preset of [200, 500, 1000]; track preset) {
                      <button
                        type="button"
                        (click)="setAmount(preset)"
                        class="px-3 py-1 rounded-lg border border-light-outline-variant font-label text-label-md hover:bg-light-surface-container-low whitespace-nowrap transition-colors"
                      >
                        EGP {{ preset.toLocaleString('en-US') }}
                      </button>
                    }
                  </div>
                  <input
                    type="number"
                    min="10"
                    max="20000"
                    step="0.01"
                    formControlName="amount"
                    placeholder="e.g. 500.00"
                    class="min-h-[48px] w-full rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-lg tabular-nums focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/25"
                  />
                  @if (submitted() && amountError()) {
                    <span class="font-label text-label-sm text-light-error" role="alert">
                      Please enter an amount between EGP 10.00 and EGP 20,000.00.
                    </span>
                  }
                </label>

                <div class="rounded-md bg-light-surface-container-low p-3.5 flex flex-col gap-1.5 font-body text-body-md">
                  <div class="flex justify-between">
                    <span>{{ store.t().amtToAdd }}</span>
                    <span class="tabular-nums font-label">{{ store.formatEgp(previewAmount()) }}</span>
                  </div>
                  <div class="flex justify-between">
                    <span>{{ store.t().serviceFee }}</span>
                    <span class="tabular-nums font-label text-success">{{ store.t().freeLabel }}</span>
                  </div>
                  <div class="flex justify-between pt-1.5 border-t border-light-outline-variant font-title text-title-md">
                    <span>{{ store.t().totalAdded }}</span>
                    <span class="tabular-nums">{{ store.formatEgp(previewAmount()) }}</span>
                  </div>
                </div>

                <div class="flex flex-wrap items-center gap-3">
                  <button
                    type="submit"
                    class="inline-flex items-center justify-center gap-2 min-h-[48px] px-6 rounded-md bg-light-primary text-light-on-primary font-label text-label-lg hover:bg-light-primary-container whitespace-nowrap transition-colors"
                  >
                    <mat-icon class="text-[20px]">add_circle</mat-icon>
                    <span>{{ store.t().reviewAddBtn }}</span>
                  </button>
                </div>
              </form>
            } @else {
              <!-- Result View -->
              <div
                class="rounded-lg p-gutter-md flex flex-col gap-3"
                [class.bg-success-container]="resultState()?.ok"
                [class.text-on-success-container]="resultState()?.ok"
                [class.bg-light-error-container]="!resultState()?.ok"
                [class.text-light-on-error-container]="!resultState()?.ok"
              >
                <div class="flex items-center gap-2.5">
                  <mat-icon class="text-[28px]">{{ resultState()?.ok ? 'check_circle' : 'error' }}</mat-icon>
                  <div>
                    <h3 class="font-headline text-headline-md">
                      {{ resultState()?.ok ? (store.lang() === 'ar' ? 'تمت إضافة الرصيد' : 'Money added') : (store.lang() === 'ar' ? 'تعذر إضافة الرصيد' : 'Top-up failed') }}
                    </h3>
                    <p class="font-body text-body-md">{{ resultState()?.message }}</p>
                  </div>
                </div>
                <button
                  type="button"
                  (click)="resetFlow()"
                  class="self-start min-h-[40px] px-4 rounded-md bg-light-surface-container-lowest border border-light-outline-variant text-light-on-surface font-label text-label-md"
                >
                  {{ store.t().addMoreBtn }}
                </button>
              </div>
            }
          </article>
        </section>

        <!-- Recent Wallet Activity -->
        <section class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
          <h2 class="font-title text-title-lg text-light-on-surface">{{ store.t().recentWalletAct }}</h2>

          @if (store.walletActivities().length > 0) {
            <div class="divide-y divide-light-outline-variant">
              @for (item of store.walletActivities(); track item.ref) {
                <button
                  type="button"
                  (click)="store.openTxDrawer(item)"
                  class="w-full text-start py-3 flex items-center justify-between hover:bg-light-surface-container-low/60 px-2 rounded-md transition-colors"
                >
                  <div>
                    <p class="font-title text-title-md text-light-on-surface">{{ item.desc }}</p>
                    <p class="font-body text-body-md text-light-on-surface-variant">
                      {{ item.date }} · Ref: {{ item.ref }}
                    </p>
                  </div>
                  <span class="font-label text-label-lg text-success tabular-nums">
                    {{ store.formatEgp(item.amount, true) }}
                  </span>
                </button>
              }
            </div>
          } @else {
            <div class="py-8 text-center flex flex-col items-center gap-2">
              <mat-icon class="text-[32px] text-light-outline">account_balance_wallet</mat-icon>
              <p class="font-title text-title-md text-light-on-surface">{{ store.t().noWalletAct }}</p>
              <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().noWalletActSub }}</p>
            </div>
          }
        </section>
      </main>
    </app-shell>

    <!-- Add Money Confirmation Dialog -->
    @if (confirmModalOpen()) {
      <div
        class="fixed inset-0 z-50 bg-light-on-surface/40 flex items-center justify-center p-4"
        role="dialog"
        aria-modal="true"
        aria-labelledby="confirmAddTitle"
      >
        <div
          class="w-full max-w-md rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md"
        >
          <div class="flex items-center justify-between">
            <h3 id="confirmAddTitle" class="font-headline text-headline-md text-light-on-surface">
              {{ store.t().confirmAddTitle }}
            </h3>
            <button
              type="button"
              (click)="confirmModalOpen.set(false)"
              aria-label="Close"
              class="w-9 h-9 inline-flex items-center justify-center rounded-md hover:bg-light-surface-container-low"
            >
              <mat-icon>close</mat-icon>
            </button>
          </div>
          <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().confirmAddDesc }}</p>
          <div class="rounded-md bg-light-surface-container-low p-3.5 flex flex-col gap-2 font-body text-body-md">
            <div class="flex justify-between">
              <span>Method</span>
              <span class="font-label">{{ addForm.controls.method.value }}</span>
            </div>
            <div class="flex justify-between">
              <span>Amount</span>
              <span class="font-label tabular-nums">{{ store.formatEgp(previewAmount()) }}</span>
            </div>
            <div class="flex justify-between">
              <span>Fee</span>
              <span class="font-label text-success">EGP 0.00</span>
            </div>
          </div>
          <div class="flex items-center justify-end gap-2">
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
              (click)="executeAddMoney()"
              class="min-h-[44px] px-5 rounded-md bg-light-primary text-light-on-primary font-label text-label-lg disabled:opacity-60"
            >
              {{ processing() ? 'Processing...' : store.t().confirmAddBtn }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class MyWalletPage {
  readonly store = inject(SahlStore);
  private readonly fb = inject(FormBuilder);

  readonly copied = signal(false);
  readonly submitted = signal(false);
  readonly confirmModalOpen = signal(false);
  readonly processing = signal(false);
  readonly resultState = signal<{ ok: boolean; message: string } | null>(null);

  readonly methods = [
    { value: 'Simulated Card', label: 'Simulated Card (no real charge)' },
  ];

  readonly addForm = this.fb.nonNullable.group({
    method: ['Simulated Card'],
    amount: [500, [Validators.required, Validators.min(10), Validators.max(20000)]],
  });

  readonly amountTick = signal(500);

  readonly previewAmount = computed(() => {
    const val = Number(this.amountTick());
    return Number.isFinite(val) && val > 0 ? val : 0;
  });

  constructor() {
    this.addForm.controls.amount.valueChanges.subscribe((v) => {
      this.amountTick.set(Number(v) || 0);
    });
  }

  amountError(): boolean {
    const val = Number(this.addForm.controls.amount.value);
    return !Number.isFinite(val) || val < 10 || val > 20000;
  }

  setAmount(preset: number): void {
    this.addForm.controls.amount.setValue(preset);
    this.amountTick.set(preset);
  }

  copyWalletIdentifier(): void {
    if (typeof navigator !== 'undefined' && navigator.clipboard) {
      navigator.clipboard.writeText(this.store.walletIdentifierDisplay()).catch(() => undefined);
    }
    this.copied.set(true);
    setTimeout(() => this.copied.set(false), 1500);
  }

  reviewAddMoney(): void {
    this.submitted.set(true);
    if (this.amountError()) return;
    this.confirmModalOpen.set(true);
  }

  executeAddMoney(): void {
    const amt = Number(this.addForm.controls.amount.value);
    if (!this.store.customerId()) {
      this.resultState.set({ ok: false, message: 'Create a customer account before funding a wallet.' });
      return;
    }
    this.processing.set(true);
    this.store.fundWallet(amt).subscribe({
      next: () => {
        this.processing.set(false); this.confirmModalOpen.set(false); this.store.refreshWallet();
        this.resultState.set({ ok: true, message: `${this.store.formatEgp(amt)} ${this.store.lang() === 'ar' ? 'أُضيف إلى المحفظة.' : 'was added to your wallet.'}` });
      },
      error: (error: Error) => {
        this.processing.set(false);
        this.resultState.set({ ok: false, message: error.message });
      },
    });
  }

  resetFlow(): void {
    this.resultState.set(null);
    this.submitted.set(false);
  }
}
