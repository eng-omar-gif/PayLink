import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { SahlStore } from '../core/sahl-store';

@Component({
  selector: 'app-tx-drawer',
  imports: [MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (store.selectedTx(); as tx) {
      <div
        class="fixed inset-0 z-50 bg-light-on-surface/40 flex justify-end"
        role="dialog"
        aria-modal="true"
        aria-labelledby="drawerTitle"
        tabindex="-1"
        (click)="onBackdropClick($event)"
        (keydown.escape)="close()"
      >
        <div
          class="w-full max-w-md min-h-screen bg-light-surface-container-lowest p-gutter-lg flex flex-col justify-between overflow-y-auto border-s border-light-outline-variant"
        >
          <div class="flex flex-col gap-gutter-md">
            <div class="flex items-center justify-between pb-3 border-b border-light-outline-variant">
              <h2 id="drawerTitle" class="font-headline text-headline-md text-light-on-surface">
                {{ store.t().txDetailsTitle }}
              </h2>
              <button
                type="button"
                (click)="close()"
                aria-label="Close"
                class="w-10 h-10 inline-flex items-center justify-center rounded-md hover:bg-light-surface-container-low text-light-on-surface"
              >
                <mat-icon class="text-[20px]">close</mat-icon>
              </button>
            </div>

            <div class="rounded-lg bg-light-surface-container-low p-gutter-md flex flex-col gap-1">
              <span class="font-title text-title-lg text-light-on-surface">{{ tx.desc }}</span>
              <span class="font-headline text-headline-lg tabular-nums text-light-on-surface">
                {{ store.formatEgp(tx.amount, true) }}
              </span>
              <span class="font-body text-body-md text-light-on-surface-variant">{{ tx.status }}</span>
            </div>

            <div class="flex flex-col gap-2.5 font-body text-body-md">
              <div class="flex items-center justify-between py-2 border-b border-light-outline-variant">
                <span class="text-light-on-surface-variant">{{ store.t().refNumber }}</span>
                <div class="flex items-center gap-1.5">
                  <span class="font-mono text-mono-md">{{ tx.ref }}</span>
                  <button
                    type="button"
                    (click)="copyRef(tx.ref)"
                    class="px-2 py-1 rounded bg-light-surface-container-low hover:bg-light-surface-container font-label text-label-sm text-light-on-surface"
                  >
                    {{ copied() ? store.t().copied : store.t().copy }}
                  </button>
                </div>
              </div>
              <div class="flex justify-between py-2 border-b border-light-outline-variant">
                <span class="text-light-on-surface-variant">{{ store.t().typeCol }}</span>
                <span class="font-label">{{ tx.type }}</span>
              </div>
              @if (tx.type === 'Transfer' && tx.counterparty) {
                <div class="flex justify-between py-2 border-b border-light-outline-variant">
                  <span class="text-light-on-surface-variant">{{ tx.amount > 0 ? 'From' : 'To' }}</span>
                  <span class="font-label">{{ tx.counterparty }}</span>
                </div>
              }
              <div class="flex justify-between py-2 border-b border-light-outline-variant">
                <span class="text-light-on-surface-variant">{{ store.t().dateTime }}</span>
                <span class="font-label">{{ tx.date }}</span>
              </div>
              <div class="flex justify-between py-2 border-b border-light-outline-variant">
                <span class="text-light-on-surface-variant">{{ store.t().feeLbl }}</span>
                <span class="font-label tabular-nums">{{ store.formatEgp(tx.fee) }}</span>
              </div>
              <div class="flex justify-between py-2 border-b border-light-outline-variant">
                <span class="text-light-on-surface-variant">{{ store.t().accountIdLbl }}</span>
                <span dir="ltr" class="wallet-identifier font-mono text-mono-md">{{ store.walletIdentifierDisplay() }}</span>
              </div>
              @if (tx.note) {
                <div class="flex justify-between py-2 border-b border-light-outline-variant">
                  <span class="text-light-on-surface-variant">Note</span>
                  <span class="font-label">{{ tx.note }}</span>
                </div>
              }
            </div>

            <div class="flex flex-col gap-2">
              <span class="font-label text-label-md text-light-on-surface">{{ store.t().statusTimeline }}</span>
              <ul class="flex flex-col gap-2 font-body text-body-md text-light-on-surface-variant">
                <li class="flex items-center gap-2">
                  <mat-icon class="text-[18px] text-success">check_circle</mat-icon>
                  <span>Recorded in Sahl</span>
                </li>
                <li class="flex items-center gap-2">
                  <mat-icon
                    class="text-[18px]"
                    [class.text-success]="tx.status === 'Completed' || tx.status === 'Refunded'"
                    [class.text-warning]="tx.status === 'Pending' || tx.status === 'Processing'"
                    [class.text-light-error]="tx.status === 'Failed' || tx.status === 'Rejected'"
                    [class.text-info]="tx.status === 'Released'"
                  >
                    {{ tx.status === 'Failed' || tx.status === 'Rejected' ? 'error' : tx.status === 'Pending' || tx.status === 'Processing' ? 'schedule' : tx.status === 'Released' ? 'lock_open' : 'check_circle' }}
                  </mat-icon>
                  <span>{{ tx.status === 'Released' ? 'Funds released' : tx.status === 'Processing' ? 'Processing' : tx.status }}</span>
                </li>
              </ul>
            </div>

          </div>

          <div class="flex flex-col gap-2 pt-4 border-t border-light-outline-variant mt-4">
            <button
              type="button"
              (click)="printReceipt(tx)"
              class="min-h-[44px] w-full rounded-md bg-light-primary text-light-on-primary font-label text-label-lg hover:bg-light-primary-container transition-colors"
            >
              {{ store.t().printableReceiptBtn }}
            </button>
            <button
              type="button"
              (click)="close()"
              class="min-h-[44px] w-full rounded-md border border-light-outline-variant font-label text-label-lg hover:bg-light-surface-container-low transition-colors"
            >
              {{ store.t().backToTxBtn }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class TxDrawer {
  readonly store = inject(SahlStore);
  readonly copied = signal(false);

  onBackdropClick(event: MouseEvent): void {
    if (event.target === event.currentTarget) {
      this.close();
    }
  }

  close(): void {
    this.store.closeTxDrawer();
  }

  copyRef(ref: string): void {
    if (typeof navigator !== 'undefined' && navigator.clipboard) {
      navigator.clipboard.writeText(ref).catch(() => undefined);
    }
    this.copied.set(true);
    setTimeout(() => this.copied.set(false), 1500);
  }

  printReceipt(tx: import('../core/sahl-store').SahlTransaction): void {
    const popup = window.open('', '_blank', 'width=720,height=800');
    if (!popup) return;
    const escape = (value: string) => {
      const entities: Record<string, string> = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };
      return value.replace(/[&<>"']/g, (character) => entities[character] ?? character);
    };
    popup.document.write(`<!doctype html><html><head><meta charset="utf-8"><title>Sahl receipt ${escape(tx.ref)}</title><style>
      body{font:16px Arial,sans-serif;color:#172D46;background:#F5F8FC;max-width:640px;margin:48px auto;padding:24px}
      h1{color:#155EEF}dl{display:grid;grid-template-columns:150px 1fr;gap:12px;border-top:1px solid #BED1DF;padding-top:18px}
      dt{color:#46627E}dd{margin:0;overflow-wrap:anywhere}.amount{font-size:28px;font-weight:700;margin:20px 0}
      @media print{body{margin:0 auto}}
    </style></head><body><h1>Sahl transaction receipt</h1><p>${escape(tx.status)} · ${escape(tx.date)}</p>
      <div class="amount">${escape(this.store.formatEgp(tx.amount, true))}</div><dl>
      <dt>Transaction</dt><dd>${escape(tx.desc)}</dd><dt>Reference</dt><dd>${escape(tx.ref)}</dd>
      <dt>Type</dt><dd>${escape(tx.type)}</dd><dt>Fee</dt><dd>${escape(this.store.formatEgp(tx.fee))}</dd>
      <dt>Wallet</dt><dd>${escape(this.store.walletIdentifierDisplay())}</dd>${tx.counterparty ? `<dt>Counterparty</dt><dd>${escape(tx.counterparty)}</dd>` : ''}
      ${tx.note ? `<dt>Note</dt><dd>${escape(tx.note)}</dd>` : ''}</dl></body></html>`);
    popup.document.close();
    popup.focus();
    popup.print();
  }
}
