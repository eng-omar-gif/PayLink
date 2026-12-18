import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Router, RouterLink } from '@angular/router';
import { SahlBiller, SahlStore, SahlTransaction } from '../core/sahl-store';
import { SahlShell } from '../layout/shell';

@Component({
  selector: 'app-overview',
  imports: [SahlShell, RouterLink, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-shell [pageTitle]="store.t().overviewTitle">
      <main class="sahl-dashboard w-full max-w-[1280px] mx-auto p-gutter-md md:p-gutter-lg lg:p-8 flex flex-col gap-gutter-lg">
        <!-- Greeting + Empty State Toggle -->
        <div class="flex flex-wrap items-center justify-between gap-gutter-md">
          <div>
            <h2 class="font-headline text-headline-lg text-light-on-surface">
              {{ store.t().greetingMorning }}@if (store.firstName()) {<span>{{ store.lang() === 'ar' ? ' ' : ', ' }}{{ store.firstName() }}</span>}
            </h2>
            <p class="font-body text-body-md text-light-on-surface-variant">
              {{ store.t().greetingSub }}
            </p>
          </div>
        </div>

        <!-- Wallet Balance Hero + Spending Summary -->
        <section class="grid grid-cols-1 lg:grid-cols-12 gap-gutter-lg items-stretch">
          <article
            class="sahl-ocean-panel relative overflow-hidden lg:col-span-7 rounded-2xl bg-gradient-to-br from-[#155EEF] via-[#2789D8] to-[#48C6C8] text-white p-gutter-lg sm:p-gutter-xl flex flex-col justify-between gap-gutter-lg shadow-[0_24px_56px_-36px_rgba(21,94,239,0.65)]"
          >
            <div aria-hidden="true" class="sahl-ocean-orbit absolute -end-16 -top-20 h-72 w-72 rounded-full border border-white/20"></div>
            <div class="flex items-start justify-between gap-4">
              <div class="relative z-10 flex flex-col gap-1">
                <span class="font-label text-label-md opacity-90">{{ store.t().availBalance }}</span>
                <div class="flex items-baseline gap-2">
                  <span class="font-headline text-display-lg-mobile sm:text-display-lg tabular-nums">
                    {{ store.balanceVisible() ? store.formatEgp(store.balance()) : 'EGP ••••••' }}
                  </span>
                </div>
                <span dir="ltr" class="wallet-identifier font-mono text-mono-md opacity-85">{{ store.walletIdentifierDisplay() }}</span>
              </div>
              <button
                type="button"
                (click)="store.toggleBalanceVisible()"
                aria-label="Show or hide balance"
                class="relative z-10 inline-flex items-center gap-1.5 min-h-[40px] px-3 rounded-xl bg-light-surface-container-lowest/15 text-white font-label text-label-md hover:bg-light-surface-container-lowest/25 whitespace-nowrap transition-colors"
              >
                <mat-icon class="text-[18px]">
                  {{ store.balanceVisible() ? 'visibility_off' : 'visibility' }}
                </mat-icon>
                <span>{{ store.balanceVisible() ? store.t().hideBal : store.t().showBal }}</span>
              </button>
            </div>

            <div class="relative z-10 grid grid-cols-2 gap-3 sm:max-w-sm">
              <div class="rounded-xl border border-white/20 bg-light-surface-container-lowest/10 px-4 py-3 backdrop-blur-sm">
                <span class="block font-label text-label-sm text-white/75">{{ store.t().heldBalance }}</span>
                <strong class="mt-1 block font-title text-title-lg tabular-nums">{{ store.balanceVisible() ? store.formatEgp(store.pendingAmount()) : 'EGP ••••••' }}</strong>
              </div>
              <div class="rounded-xl border border-white/20 bg-light-surface-container-lowest/10 px-4 py-3 backdrop-blur-sm">
                <span class="block font-label text-label-sm text-white/75">{{ store.t().totalBalance }}</span>
                <strong class="mt-1 block font-title text-title-lg tabular-nums">{{ store.balanceVisible() ? store.formatEgp(store.balance() + store.pendingAmount()) : 'EGP ••••••' }}</strong>
              </div>
            </div>

            <div class="relative z-10 grid grid-cols-1 sm:grid-cols-3 gap-gutter-sm">
              <a
                routerLink="/my-wallet"
                class="inline-flex items-center justify-center gap-2 min-h-[48px] px-4 rounded-md bg-light-secondary-container text-light-on-secondary-container font-label text-label-lg hover:opacity-95 whitespace-nowrap transition-opacity"
              >
                <mat-icon class="text-[20px]">add_circle</mat-icon>
                <span>{{ store.t().actAddMoney }}</span>
              </a>
              <a
                routerLink="/transfers"
                class="inline-flex items-center justify-center gap-2 min-h-[48px] px-4 rounded-md bg-light-on-primary text-light-primary font-label text-label-lg hover:opacity-95 whitespace-nowrap transition-opacity"
              >
                <mat-icon class="text-[20px]">send_money</mat-icon>
                <span>{{ store.t().actTransfer }}</span>
              </a>
              <a
                routerLink="/pay-bills"
                class="inline-flex items-center justify-center gap-2 min-h-[48px] px-4 rounded-md bg-light-on-primary/15 text-light-on-primary border border-light-on-primary/30 font-label text-label-lg hover:bg-light-on-primary/25 whitespace-nowrap transition-colors"
              >
                <mat-icon class="text-[20px]">receipt_long</mat-icon>
                <span>{{ store.t().actPayBills }}</span>
              </a>
            </div>
          </article>

          <!-- Spending Summary Card -->
          <article
                class="lg:col-span-5 rounded-2xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col justify-between gap-gutter-md shadow-[0_16px_36px_-32px_rgba(23,45,70,0.55)]"
          >
            <div class="flex items-center justify-between gap-2">
              <h3 class="font-title text-title-lg text-light-on-surface">{{ store.t().spendingTitle }}</h3>
              <span class="font-label text-label-sm text-light-on-surface-variant">{{ store.t().spendSub }}</span>
            </div>

            <div class="flex flex-col gap-3">
              <div>
                <p class="font-headline text-headline-lg text-light-on-surface tabular-nums">
                  {{ store.formatEgp(spending().total) }}
                </p>
                <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().spendSub }}</p>
              </div>
              <div class="flex flex-col gap-2 pt-2 border-t border-light-outline-variant">
                <div class="flex items-center justify-between font-body text-body-md">
                  <span class="text-light-on-surface-variant">{{ store.t().catBills }}</span>
                  <span class="font-label text-label-lg tabular-nums">{{ store.formatEgp(spending().bills) }}</span>
                </div>
                <div class="w-full h-2 rounded-full bg-light-surface-container">
                  <div class="h-2 rounded-full bg-light-primary" [style.width.%]="spending().billsPct"></div>
                </div>
                <div class="flex items-center justify-between font-body text-body-md pt-1">
                  <span class="text-light-on-surface-variant">{{ store.t().catTransfers }}</span>
                  <span class="font-label text-label-lg tabular-nums">{{ store.formatEgp(spending().transfers) }}</span>
                </div>
                <div class="w-full h-2 rounded-full bg-light-surface-container">
                  <div
                    class="h-2 rounded-full bg-light-secondary-container"
                    [style.width.%]="spending().transfersPct"
                  ></div>
                </div>
              </div>
            </div>
          </article>
        </section>

        @if (recentTxs().length > 0 || frequentBillers().length > 0) {
          <!-- Populated State: Recent Transactions + Frequent Billers -->
          <div class="grid grid-cols-1 lg:grid-cols-12 gap-gutter-lg">
            <section
              class="lg:col-span-7 rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md"
            >
              <div class="flex items-center justify-between">
                <h3 class="font-title text-title-lg text-light-on-surface">{{ store.t().recentTx }}</h3>
                <a
                  routerLink="/transactions"
                  class="font-label text-label-md text-light-primary underline underline-offset-2"
                >
                  {{ store.t().seeAll }}
                </a>
              </div>
              <div class="sahl-transaction-timeline relative flex flex-col">
                <div aria-hidden="true" class="absolute start-[19px] top-6 bottom-6 w-px bg-gradient-to-b from-light-primary/45 via-light-secondary/25 to-transparent"></div>
                @for (tx of recentTxs(); track tx.ref) {
                  <button
                    type="button"
                    (click)="openTx(tx)"
                    class="group relative w-full text-start py-3.5 flex items-center justify-between gap-3 rounded-xl px-2 transition-all duration-200 hover:translate-x-1 hover:bg-light-surface-container-low/70"
                  >
                    <div class="flex items-center gap-3 min-w-0">
                      <span
                        class="relative z-[1] w-10 h-10 rounded-2xl border-4 border-white flex items-center justify-center shrink-0 shadow-sm transition-transform duration-200 group-hover:scale-105"
                        [class]="iconBoxClass(tx)"
                      >
                        <mat-icon class="text-[20px]">swap_horiz</mat-icon>
                      </span>
                      <div class="min-w-0">
                        <p class="font-title text-title-md text-light-on-surface truncate">{{ tx.desc }}</p>
                        <p class="font-body text-body-md text-light-on-surface-variant">
                          {{ tx.type }} · {{ tx.date }}
                        </p>
                      </div>
                    </div>
                    <div class="text-end shrink-0 flex flex-col items-end gap-1">
                      <span
                        class="font-label text-label-lg tabular-nums"
                        [class.text-success]="tx.amount > 0"
                        [class.text-light-on-surface]="tx.amount <= 0"
                      >
                        {{ store.formatEgp(tx.amount, true) }}
                      </span>
                      <span class="font-label text-label-sm" [class]="statusTextClass(tx)">
                        {{ tx.status }}
                      </span>
                    </div>
                  </button>
                }
              </div>
            </section>

            <section
              class="lg:col-span-5 rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md"
            >
              <div class="flex items-center justify-between">
                <h3 class="font-title text-title-lg text-light-on-surface">{{ store.t().freqBillers }}</h3>
                <a
                  routerLink="/pay-bills"
                  class="font-label text-label-md text-light-primary underline underline-offset-2"
                >
                  {{ store.t().allBillers }}
                </a>
              </div>
              <div class="grid grid-cols-2 gap-gutter-sm">
                @for (b of frequentBillers(); track b.id) {
                  <button
                    type="button"
                    (click)="goToBiller(b.id)"
                    class="text-start p-3.5 rounded-lg border border-light-outline-variant hover:border-light-primary hover:bg-light-primary-tint/30 flex flex-col gap-2 transition-colors"
                  >
                    <span class="sahl-biller-mark sahl-biller-logo-{{ billerLogoType(b) }} w-10 h-10 rounded-md bg-light-primary-tint text-light-primary flex items-center justify-center" aria-hidden="true">
                      <mat-icon class="text-[20px]">{{ billerLogoIcon(b) }}</mat-icon>
                    </span>
                    <span class="font-title text-title-md text-light-on-surface">{{ b.name }}</span>
                    <span class="font-label text-label-sm text-light-on-surface-variant">{{ b.cat }}</span>
                  </button>
                }
              </div>
            </section>
          </div>
        } @else {
          <!-- Empty State (New User) -->
          <section
            class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-xl text-center flex flex-col items-center gap-gutter-md"
          >
            <div class="w-14 h-14 rounded-full bg-light-primary-tint text-light-primary flex items-center justify-center">
              <mat-icon class="text-[28px]">wallet</mat-icon>
            </div>
            <div class="max-w-md flex flex-col gap-1">
              <h3 class="font-headline text-headline-md text-light-on-surface">{{ store.t().emptyTxTitle }}</h3>
              <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().emptyTxSub }}</p>
            </div>
            <a
              routerLink="/my-wallet"
              class="inline-flex items-center justify-center gap-2 min-h-[44px] px-5 rounded-md bg-light-primary text-light-on-primary font-label text-label-lg hover:bg-light-primary-container transition-colors"
            >
              <mat-icon class="text-[20px]">add_circle</mat-icon>
              <span>{{ store.t().emptyTxBtn }}</span>
            </a>
          </section>
        }
      </main>
    </app-shell>
  `,
})
export class OverviewPage {
  readonly store = inject(SahlStore);
  private readonly router = inject(Router);

  readonly recentTxs = computed(() => this.store.transactions().slice(0, 3));

  readonly frequentBillers = computed(() => this.store.billers().slice(0, 4));

  readonly spending = computed(() => {
    const entries = this.store.transactions();
    const bills = entries.filter((tx) => tx.type === 'Bill Payment' && tx.amount < 0)
      .reduce((total, tx) => total + Math.abs(tx.amount), 0);
    const transfers = entries.filter((tx) => tx.type === 'Transfer' && tx.amount < 0)
      .reduce((total, tx) => total + Math.abs(tx.amount), 0);
    const total = bills + transfers;
    return { total, bills, transfers, billsPct: total ? Math.round((bills / total) * 100) : 0,
      transfersPct: total ? Math.round((transfers / total) * 100) : 0 };
  });

  openTx(tx: SahlTransaction): void {
    this.store.openTxDrawer(tx);
  }

  goToBiller(billerId: string): void {
    this.store.selectBiller(billerId);
    this.router.navigateByUrl('/pay-bills');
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

  iconBoxClass(tx: SahlTransaction): string {
    if (tx.amount > 0) return 'bg-success-container text-on-success-container';
    if (tx.status === 'Pending' || tx.status === 'Processing') return 'bg-warning-container text-on-warning-container';
    if (tx.status === 'Failed' || tx.status === 'Rejected') return 'bg-light-error-container text-light-on-error-container';
    return 'bg-light-primary-tint text-light-primary';
  }

  statusTextClass(tx: SahlTransaction): string {
    if (tx.status === 'Completed') return 'text-success';
    if (tx.status === 'Pending' || tx.status === 'Processing') return 'text-warning';
    if (tx.status === 'Failed' || tx.status === 'Rejected') return 'text-light-error';
    return 'text-info';
  }
}
