import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatIconModule } from '@angular/material/icon';
import { SahlStore, SahlTransaction } from '../core/sahl-store';
import { SahlShell } from '../layout/shell';

@Component({
  selector: 'app-transfers',
  imports: [SahlShell, ReactiveFormsModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-shell [pageTitle]="store.t().transfersTitle">
      <main class="w-full max-w-[1120px] mx-auto p-gutter-md md:p-gutter-lg grid grid-cols-1 lg:grid-cols-12 gap-gutter-lg items-start">
        <!-- Transfer Form -->
        <section class="lg:col-span-7 rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
          <div>
            <h2 class="font-headline text-headline-md text-light-on-surface">{{ store.t().sendMoneyTitle }}</h2>
            <p class="font-body text-body-md text-light-on-surface-variant">
              {{ store.t().availBalInline }}:
              <strong class="tabular-nums">{{ store.formatEgp(store.balance()) }}</strong>
            </p>
          </div>

          <p class="font-body text-body-md text-light-on-surface-variant">Send money to another active Sahl customer using the email address or phone number on their account.</p>

          @if (!sentTx()) {
            <form [formGroup]="transferForm" (ngSubmit)="reviewTransfer()" novalidate class="flex flex-col gap-gutter-md">
              <label class="flex flex-col gap-1.5">
                <span class="font-label text-label-md text-light-on-surface">{{ store.t().recipientLbl }}</span>
                <input
                  type="text"
                  formControlName="recipient"
                  placeholder="e.g. 01098763321 or person@example.com"
                  class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-lg focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/25"
                />
                @if (submitted() && transferForm.controls.recipient.invalid) {
                  <span class="font-label text-label-sm text-light-error" role="alert">
                    Enter the recipient's registered email or phone number.
                  </span>
                }
              </label>

              <label class="flex flex-col gap-1.5">
                <span class="font-label text-label-md text-light-on-surface">{{ store.t().amountEgpLbl }}</span>
                <input
                  type="number"
                  step="0.01"
                  formControlName="amount"
                  placeholder="e.g. 250.00"
                  class="min-h-[48px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-lg tabular-nums focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/25"
                />
                @if (submitted() && amountInvalid()) {
                  <span class="font-label text-label-sm text-light-error" role="alert">
                  Enter an amount between EGP 1.00 and {{ store.formatEgp(store.balance()) }} with at most 2 decimal places.
                  </span>
                }
              </label>

              <label class="flex flex-col gap-1.5">
                <span class="font-label text-label-md text-light-on-surface">{{ store.t().noteOptionalLbl }}</span>
                <input
                  type="text"
                  formControlName="note"
                  placeholder="e.g. Dinner split"
                  class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-lg focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/25"
                />
              </label>

              <button
                type="submit"
                class="inline-flex items-center justify-center gap-2 min-h-[48px] rounded-md bg-light-primary text-light-on-primary font-label text-label-lg hover:bg-light-primary-container transition-colors"
              >
                <mat-icon class="text-[20px]">send_money</mat-icon>
                <span>{{ store.t().reviewTransferBtn }}</span>
              </button>
            </form>
          } @else {
            <!-- Result View -->
            <div class="rounded-lg p-gutter-md flex flex-col gap-3 bg-success-container text-on-success-container">
              <div class="flex items-center gap-2.5">
                <mat-icon class="text-[28px]">check_circle</mat-icon>
                <div>
                  <h3 class="font-headline text-headline-md">Transfer Sent</h3>
                  <p class="font-body text-body-md">
                    {{ sentTx()?.amount ? store.formatEgp(-sentTx()!.amount) : '' }} sent to {{ sentTx()?.desc }} · Ref: {{ sentTx()?.ref }}
                  </p>
                </div>
              </div>
              <div class="flex flex-wrap gap-2">
                @if (sentTx(); as tx) {
                  <button
                    type="button"
                    (click)="store.openTxDrawer(tx)"
                    class="inline-flex items-center justify-center min-h-[40px] px-4 rounded-md bg-light-primary text-light-on-primary font-label text-label-md"
                  >
                    {{ store.t().viewTxBtn }}
                  </button>
                }
                <button
                  type="button"
                  (click)="resetTransfer()"
                  class="min-h-[40px] px-4 rounded-md border border-light-outline-variant bg-light-surface-container-lowest text-light-on-surface font-label text-label-md"
                >
                  {{ store.t().startAnotherTransfer }}
                </button>
              </div>
            </div>
          }
        </section>

        <!-- Review Summary Card -->
        <aside class="lg:col-span-5 rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
          <h3 class="font-title text-title-lg text-light-on-surface">{{ store.t().transferSummaryTitle }}</h3>
          <div class="rounded-md bg-light-surface-container-low p-gutter-md flex flex-col gap-2.5 font-body text-body-md">
            <div class="flex justify-between gap-2">
              <span>{{ store.t().recipientDemoLbl }}</span>
              <span class="font-label text-end">{{ previewRecipient() || '—' }}</span>
            </div>
            <div class="flex justify-between">
              <span>Amount</span>
              <span class="font-label tabular-nums">{{ store.formatEgp(previewAmount()) }}</span>
            </div>
            <div class="flex justify-between">
              <span>{{ store.t().transferFeeLbl }}</span>
              <span class="font-label text-success tabular-nums">{{ store.t().freeLabel }}</span>
            </div>
            <div class="flex justify-between pt-2 border-t border-light-outline-variant font-title text-title-md">
              <span>{{ store.t().totalDeductedLbl }}</span>
              <span class="tabular-nums">{{ store.formatEgp(previewAmount()) }}</span>
            </div>
          </div>
          <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().transferInstantNote }}</p>
        </aside>
      </main>
    </app-shell>

    <!-- Transfer Confirmation Dialog -->
    @if (confirmModalOpen()) {
      <div
        class="fixed inset-0 z-50 bg-light-on-surface/40 flex items-center justify-center p-4"
        role="dialog"
        aria-modal="true"
        aria-labelledby="txConfirmTitle"
      >
        <div
          class="w-full max-w-md rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md"
        >
          <div class="flex items-center justify-between">
            <h3 id="txConfirmTitle" class="font-headline text-headline-md">{{ store.t().confirmTransferTitle }}</h3>
            <button
              type="button"
              (click)="confirmModalOpen.set(false)"
              aria-label="Close"
              class="w-9 h-9 inline-flex items-center justify-center rounded-md hover:bg-light-surface-container-low"
            >
              <mat-icon>close</mat-icon>
            </button>
          </div>
          <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().confirmTransferDesc }}</p>
          <div class="rounded-md bg-light-surface-container-low p-3.5 flex flex-col gap-1.5 font-body text-body-md">
            <div class="flex justify-between gap-2">
              <span>To</span>
              <span class="font-label text-end">{{ previewRecipient() }}</span>
            </div>
            <div class="flex justify-between">
              <span>Total</span>
              <span class="font-label tabular-nums">{{ store.formatEgp(previewAmount()) }}</span>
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
              (click)="executeTransfer()"
              class="min-h-[44px] px-5 rounded-md bg-light-primary text-light-on-primary font-label text-label-lg disabled:opacity-60"
            >
              {{ processing() ? 'Sending...' : store.t().confirmSendBtn }}
            </button>
          </div>
          @if (transferError()) {
            <p class="font-body text-body-md text-light-error" role="alert">{{ transferError() }}</p>
          }
        </div>
      </div>
    }
  `,
})
export class TransfersPage {
  readonly store = inject(SahlStore);
  private readonly fb = inject(FormBuilder);

  readonly submitted = signal(false);
  readonly confirmModalOpen = signal(false);
  readonly processing = signal(false);
  readonly transferError = signal('');
  readonly sentTx = signal<SahlTransaction | null>(null);

  readonly transferForm = this.fb.nonNullable.group({
    recipient: ['', [Validators.required, Validators.minLength(3)]],
    amount: [null as number | null, [Validators.required, Validators.min(1)]],
    note: [''],
  });

  readonly recipientTick = signal('');
  readonly amountTick = signal(0);

  readonly previewRecipient = computed(() => this.recipientTick().trim());
  readonly previewAmount = computed(() => {
    const val = Number(this.amountTick());
    return Number.isFinite(val) && val > 0 ? val : 0;
  });

  constructor() {
    this.transferForm.controls.recipient.valueChanges.subscribe((v) => this.recipientTick.set(v));
    this.transferForm.controls.amount.valueChanges.subscribe((v) => this.amountTick.set(Number(v) || 0));
  }

  amountInvalid(): boolean {
    const val = Number(this.transferForm.controls.amount.value);
    return !Number.isFinite(val) || val < 1 || val > this.store.balance();
  }

  reviewTransfer(): void {
    this.submitted.set(true);
    this.transferError.set('');
    if (this.transferForm.invalid || this.amountInvalid()) return;
    this.confirmModalOpen.set(true);
  }

  executeTransfer(): void {
    const value = this.transferForm.getRawValue();
    this.processing.set(true);
    this.transferError.set('');
    this.store.sendTransfer(value.recipient.trim(), Number(value.amount), `WEB-${crypto.randomUUID()}`, value.note).subscribe({
      next: (tx) => {
        this.sentTx.set(tx);
        this.processing.set(false);
        this.confirmModalOpen.set(false);
      },
      error: (error: Error) => {
        this.processing.set(false);
        this.transferError.set(error.message);
      },
    });
  }

  resetTransfer(): void {
    this.sentTx.set(null);
    this.transferError.set('');
    this.submitted.set(false);
    this.transferForm.reset({ recipient: '', amount: null, note: '' });
    this.recipientTick.set('');
    this.amountTick.set(0);
  }
}
