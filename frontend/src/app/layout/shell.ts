import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { SahlStore } from '../core/sahl-store';
import { AuthSession } from '../core/auth-session';
import { BrandMark } from '../shared/brand-mark';
import { TxDrawer } from '../shared/tx-drawer';

@Component({
  selector: 'app-shell',
  imports: [RouterLink, RouterLinkActive, MatIconModule, TxDrawer, BrandMark],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:click)': 'onDocumentClick()',
  },
  template: `
    <div class="min-h-screen flex flex-col md:flex-row bg-light-background text-light-on-background">
      <!-- Desktop / Tablet Sidebar -->
      <aside
        class="hidden md:flex md:w-[260px] md:shrink-0 min-h-screen flex-col justify-between bg-light-surface-container-lowest text-light-on-surface border-e border-light-outline-variant/70 p-gutter-md"
      >
        <div class="flex flex-col gap-gutter-lg">
          <a
            routerLink="/overview"
            class="flex items-center gap-2.5 px-2 py-1 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-light-primary"
          >
            <app-brand-mark [size]="34" />
            <div class="flex items-baseline gap-1.5">
              <span class="font-headline text-headline-md text-light-primary">{{ store.t().brand }}</span>
              <span class="font-body text-label-md text-light-on-surface-variant">{{ store.t().brandSub }}</span>
            </div>
          </a>

          <nav aria-label="Main navigation" class="flex flex-col gap-1">
            <a
              routerLink="/overview"
              routerLinkActive="bg-light-primary-tint text-light-primary"
              #rlaOverview="routerLinkActive"
              class="flex items-center gap-3 min-h-[44px] px-3 py-2 rounded-xl text-light-on-surface-variant hover:bg-light-surface-container-low font-label text-label-lg whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[20px]" [class.icon-filled]="rlaOverview.isActive">home</mat-icon>
              <span>{{ store.t().navOverview }}</span>
            </a>

            <a
              routerLink="/my-wallet"
              routerLinkActive="bg-light-primary-tint text-light-primary"
              #rlaWallet="routerLinkActive"
              class="flex items-center gap-3 min-h-[44px] px-3 py-2 rounded-xl text-light-on-surface-variant hover:bg-light-surface-container-low font-label text-label-lg whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[20px]" [class.icon-filled]="rlaWallet.isActive">account_balance_wallet</mat-icon>
              <span>{{ store.t().navWallet }}</span>
            </a>

            <a
              routerLink="/pay-bills"
              routerLinkActive="bg-light-primary-tint text-light-primary"
              #rlaBills="routerLinkActive"
              class="flex items-center gap-3 min-h-[44px] px-3 py-2 rounded-xl text-light-on-surface-variant hover:bg-light-surface-container-low font-label text-label-lg whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[20px]" [class.icon-filled]="rlaBills.isActive">receipt_long</mat-icon>
              <span>{{ store.t().navBills }}</span>
            </a>

            <a
              routerLink="/transfers"
              routerLinkActive="bg-light-primary-tint text-light-primary"
              #rlaTransfers="routerLinkActive"
              class="flex items-center gap-3 min-h-[44px] px-3 py-2 rounded-xl text-light-on-surface-variant hover:bg-light-surface-container-low font-label text-label-lg whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[20px]" [class.icon-filled]="rlaTransfers.isActive">send_money</mat-icon>
              <span>{{ store.t().navTransfers }}</span>
            </a>

            <a
              routerLink="/transactions"
              routerLinkActive="bg-light-primary-tint text-light-primary"
              #rlaTx="routerLinkActive"
              class="flex items-center gap-3 min-h-[44px] px-3 py-2 rounded-xl text-light-on-surface-variant hover:bg-light-surface-container-low font-label text-label-lg whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[20px]" [class.icon-filled]="rlaTx.isActive">swap_horiz</mat-icon>
              <span>{{ store.t().navTransactions }}</span>
            </a>

            <a
              routerLink="/notifications"
              routerLinkActive="bg-light-primary-tint text-light-primary"
              #rlaNotifs="routerLinkActive"
              class="flex items-center justify-between min-h-[44px] px-3 py-2 rounded-xl text-light-on-surface-variant hover:bg-light-surface-container-low font-label text-label-lg whitespace-nowrap transition-colors"
            >
              <span class="flex items-center gap-3">
                <mat-icon class="text-[20px]" [class.icon-filled]="rlaNotifs.isActive">notifications</mat-icon>
                <span>{{ store.t().navNotifications }}</span>
              </span>
              @if (store.unreadCount() > 0) {
                <span
                  class="inline-flex items-center justify-center min-w-[20px] h-5 px-1.5 rounded-full bg-light-primary text-white font-label text-label-sm tabular-nums"
                >
                  {{ store.unreadCount() }}
                </span>
              }
            </a>

            <a
              routerLink="/help-support"
              routerLinkActive="bg-light-primary-tint text-light-primary"
              #rlaHelp="routerLinkActive"
              class="flex items-center gap-3 min-h-[44px] px-3 py-2 rounded-xl text-light-on-surface-variant hover:bg-light-surface-container-low font-label text-label-lg whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[20px]" [class.icon-filled]="rlaHelp.isActive">help</mat-icon>
              <span>{{ store.t().navHelp }}</span>
            </a>

            <a
              routerLink="/profile-settings"
              routerLinkActive="bg-light-primary-tint text-light-primary"
              #rlaSettings="routerLinkActive"
              class="flex items-center gap-3 min-h-[44px] px-3 py-2 rounded-xl text-light-on-surface-variant hover:bg-light-surface-container-low font-label text-label-lg whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[20px]" [class.icon-filled]="rlaSettings.isActive">settings</mat-icon>
              <span>{{ store.t().navSettings }}</span>
            </a>
          </nav>
        </div>

        <div class="rounded-xl bg-light-primary-tint/70 p-3 flex flex-col gap-1">
          <span class="font-label text-label-sm text-light-on-surface-variant">{{ store.t().demoLabel }}</span>
          <span dir="ltr" class="wallet-identifier font-mono text-mono-md text-light-primary">{{ store.walletIdentifierDisplay() || '—' }}</span>
        </div>
      </aside>

      <!-- Main Column -->
      <div class="flex-1 flex flex-col min-w-0 pb-20 md:pb-0">
        <!-- Top Bar -->
        <header
          class="sticky top-0 z-20 bg-light-surface-container-lowest/90 backdrop-blur-xl border-b border-light-outline-variant/70 px-gutter-md md:px-gutter-lg h-16 flex items-center justify-between gap-gutter-md"
        >
          <div class="flex items-center gap-3 min-w-0">
            <button
              type="button"
              (click)="mobileNavOpen.set(true)"
              aria-label="Open menu"
              class="md:hidden inline-flex items-center justify-center w-10 h-10 rounded-md border border-light-outline-variant text-light-on-surface shrink-0"
            >
              <mat-icon class="text-[22px]">menu</mat-icon>
            </button>
            <h1 class="font-headline text-headline-md text-light-on-surface truncate">{{ pageTitle() }}</h1>
          </div>

          <div class="flex items-center gap-2 sm:gap-3 shrink-0" #dropdownRoot>
            <a
              routerLink="/pay-bills"
              class="hidden sm:inline-flex items-center gap-1.5 min-h-[40px] px-3.5 rounded-md bg-light-primary-tint text-light-on-primary-tint font-label text-label-md hover:bg-light-surface-variant whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[18px]">bolt</mat-icon>
              <span>{{ store.t().quickPay }}</span>
            </a>

            <button
              type="button"
              (click)="store.toggleLang()"
              title="Switch Language"
              class="inline-flex items-center gap-1 min-h-[40px] px-2.5 rounded-md border border-light-outline-variant text-light-on-surface font-label text-label-md hover:bg-light-surface-container-low whitespace-nowrap transition-colors"
            >
              <mat-icon class="text-[18px]">translate</mat-icon>
              <span class="hidden sm:inline">{{ store.t().langSwitch }}</span>
            </button>
            <button
              type="button"
              (click)="store.toggleTheme()"
              [attr.aria-label]="store.theme() === 'dark' ? (store.lang() === 'ar' ? 'التبديل إلى الوضع الفاتح' : 'Switch to light mode') : (store.lang() === 'ar' ? 'التبديل إلى الوضع الداكن' : 'Switch to dark mode')"
              [title]="store.theme() === 'dark' ? 'Light mode' : 'Dark mode'"
              class="inline-flex items-center justify-center w-10 h-10 rounded-xl border border-light-outline-variant text-light-on-surface hover:bg-light-surface-container-low transition-colors"
            >
              <mat-icon class="text-[19px]">{{ store.theme() === 'dark' ? 'light_mode' : 'dark_mode' }}</mat-icon>
            </button>

            <!-- Notification Bell -->
            <div class="relative">
              <button
                type="button"
                (click)="toggleMenu('notif', $event)"
                aria-label="Notifications"
                class="relative inline-flex items-center justify-center w-10 h-10 rounded-md border border-light-outline-variant text-light-on-surface hover:bg-light-surface-container-low transition-colors"
              >
                <mat-icon class="text-[20px]">notifications</mat-icon>
                @if (store.unreadCount() > 0) {
                  <span
                    class="absolute top-2 end-2 w-2 h-2 rounded-full bg-light-secondary-container ring-2 ring-light-surface-container-lowest"
                  ></span>
                }
              </button>

              @if (openMenu() === 'notif') {
                <div
                  class="absolute end-0 mt-2 w-80 rounded-lg bg-light-surface-container-lowest border border-light-outline-variant p-3 z-30 shadow-md"
                >
                  <div class="flex items-center justify-between pb-2 mb-2 border-b border-light-outline-variant">
                    <span class="font-title text-title-md text-light-on-surface">{{ store.t().notifTitle }}</span>
                    <a
                      routerLink="/notifications"
                      (click)="openMenu.set(null)"
                      class="font-label text-label-sm text-light-primary underline"
                    >
                      {{ store.t().viewAll }}
                    </a>
                  </div>
                  <div class="flex flex-col gap-2">
                    @for (n of store.notifications().slice(0, 3); track n.id) {
                      <a
                        [routerLink]="n.route"
                        (click)="openMenu.set(null)"
                        class="p-2 rounded-md flex flex-col gap-0.5 transition-colors"
                        [class.bg-light-primary-tint]="n.unread"
                        [class.hover:bg-light-surface-container-low]="!n.unread"
                      >
                        <span class="font-label text-label-md text-light-on-surface">{{ n.title }}</span>
                        <span class="font-body text-body-md text-light-on-surface-variant">{{ n.time }}</span>
                      </a>
                    }
                  </div>
                </div>
              }
            </div>

            <!-- Profile Dropdown -->
            <div class="relative">
              <button
                type="button"
                (click)="toggleMenu('profile', $event)"
                class="inline-flex items-center gap-2 min-h-[40px] ps-1.5 pe-2.5 rounded-full border border-light-outline-variant bg-light-surface-container-lowest hover:bg-light-surface-container-low whitespace-nowrap transition-colors"
              >
                <span
                  class="w-8 h-8 rounded-full bg-light-primary text-light-on-primary font-label text-label-md flex items-center justify-center shrink-0"
                >
                  {{ store.userInitials() }}
                </span>
                <span class="hidden sm:inline font-label text-label-md text-light-on-surface">{{ store.user().name }}</span>
                <mat-icon class="text-[18px] text-light-on-surface-variant">expand_more</mat-icon>
              </button>

              @if (openMenu() === 'profile') {
                <div
                  class="absolute end-0 mt-2 w-60 rounded-lg bg-light-surface-container-lowest border border-light-outline-variant p-2 z-30 shadow-md"
                >
                  <div class="px-3 py-2 border-b border-light-outline-variant mb-1">
                    <p class="font-title text-title-md text-light-on-surface">{{ store.user().name }}</p>
                    <p dir="ltr" class="wallet-identifier font-mono text-mono-md text-light-on-surface-variant">{{ store.walletIdentifierDisplay() }}</p>
                  </div>
                  <a
                    routerLink="/profile-settings"
                    (click)="openMenu.set(null)"
                    class="flex items-center gap-2.5 px-3 py-2 rounded-md text-light-on-surface hover:bg-light-surface-container-low font-body text-body-md"
                  >
                    <mat-icon class="text-[18px]">person</mat-icon>
                    <span>{{ store.t().profileSettings }}</span>
                  </a>
                  <button
                    type="button"
                    (click)="openLogoutModal()"
                    class="w-full flex items-center gap-2.5 px-3 py-2 rounded-md text-light-error hover:bg-light-error-container/40 font-body text-body-md"
                  >
                    <mat-icon class="text-[18px]">logout</mat-icon>
                    <span>{{ store.t().signOut }}</span>
                  </button>
                </div>
              }
            </div>
          </div>
        </header>

        @if (store.apiError()) {
          <div class="mx-gutter-md mt-3 rounded-lg bg-light-error-container text-light-on-error-container px-4 py-3 font-body text-body-md" role="alert">
            {{ store.apiError() }}
          </div>
        }

        <!-- Page Body -->
        <div class="sahl-route-enter">
          <ng-content />
        </div>
      </div>

      <!-- Mobile Bottom Navigation -->
      <nav
        aria-label="Mobile navigation"
        class="md:hidden fixed bottom-0 inset-x-0 z-20 bg-light-surface-container-lowest/95 backdrop-blur-xl border-t border-light-outline-variant grid grid-cols-5 h-16 shadow-[0_-12px_32px_-28px_rgba(23,45,70,0.65)]"
      >
        <a
          routerLink="/overview"
          routerLinkActive="text-light-primary"
          #mOverview="routerLinkActive"
          class="flex flex-col items-center justify-center gap-0.5 text-light-on-surface-variant font-label text-label-sm"
        >
          <mat-icon class="text-[22px]" [class.icon-filled]="mOverview.isActive">home</mat-icon>
          <span>{{ store.t().navOverview }}</span>
        </a>
        <a
          routerLink="/my-wallet"
          routerLinkActive="text-light-primary"
          #mWallet="routerLinkActive"
          class="flex flex-col items-center justify-center gap-0.5 text-light-on-surface-variant font-label text-label-sm"
        >
          <mat-icon class="text-[22px]" [class.icon-filled]="mWallet.isActive">account_balance_wallet</mat-icon>
          <span>{{ store.t().navWallet }}</span>
        </a>
        <a
          routerLink="/pay-bills"
          routerLinkActive="text-light-primary"
          #mBills="routerLinkActive"
          class="flex flex-col items-center justify-center gap-0.5 text-light-on-surface-variant font-label text-label-sm"
        >
          <mat-icon class="text-[22px]" [class.icon-filled]="mBills.isActive">receipt_long</mat-icon>
          <span>{{ store.t().navBills }}</span>
        </a>
        <a
          routerLink="/transfers"
          routerLinkActive="text-light-primary"
          #mTransfers="routerLinkActive"
          class="flex flex-col items-center justify-center gap-0.5 text-light-on-surface-variant font-label text-label-sm"
        >
          <mat-icon class="text-[22px]" [class.icon-filled]="mTransfers.isActive">send_money</mat-icon>
          <span>{{ store.t().navTransfers }}</span>
        </a>
        <button
          type="button"
          (click)="mobileNavOpen.set(true)"
          class="flex flex-col items-center justify-center gap-0.5 text-light-on-surface-variant font-label text-label-sm"
        >
          <mat-icon class="text-[22px]">menu</mat-icon>
          <span>{{ store.lang() === 'ar' ? 'المزيد' : 'More' }}</span>
        </button>
      </nav>
    </div>

    <!-- Mobile Navigation Drawer -->
    @if (mobileNavOpen()) {
      <div class="fixed inset-0 z-40 bg-light-on-surface/40 flex md:hidden">
        <div
          class="w-72 max-w-[85vw] min-h-screen bg-light-surface-container-lowest p-gutter-md flex flex-col justify-between"
        >
          <div class="flex flex-col gap-gutter-md">
            <div class="flex items-center justify-between pb-2 border-b border-light-outline-variant">
              <span class="font-headline text-headline-md text-light-primary">{{ store.t().brand }}</span>
              <button
                type="button"
                (click)="mobileNavOpen.set(false)"
                aria-label="Close menu"
                class="w-10 h-10 inline-flex items-center justify-center rounded-md hover:bg-light-surface-container-low"
              >
                <mat-icon>close</mat-icon>
              </button>
            </div>
            <nav class="flex flex-col gap-1">
              <a
                routerLink="/overview"
                (click)="mobileNavOpen.set(false)"
                routerLinkActive="bg-light-primary-tint text-light-on-primary-tint"
                class="min-h-[44px] px-3 py-2 rounded-md text-light-on-surface font-label text-label-lg flex items-center gap-3"
              >
                <mat-icon>home</mat-icon><span>{{ store.t().navOverview }}</span>
              </a>
              <a
                routerLink="/my-wallet"
                (click)="mobileNavOpen.set(false)"
                routerLinkActive="bg-light-primary-tint text-light-on-primary-tint"
                class="min-h-[44px] px-3 py-2 rounded-md text-light-on-surface font-label text-label-lg flex items-center gap-3"
              >
                <mat-icon>account_balance_wallet</mat-icon><span>{{ store.t().navWallet }}</span>
              </a>
              <a
                routerLink="/pay-bills"
                (click)="mobileNavOpen.set(false)"
                routerLinkActive="bg-light-primary-tint text-light-on-primary-tint"
                class="min-h-[44px] px-3 py-2 rounded-md text-light-on-surface font-label text-label-lg flex items-center gap-3"
              >
                <mat-icon>receipt_long</mat-icon><span>{{ store.t().navBills }}</span>
              </a>
              <a
                routerLink="/transfers"
                (click)="mobileNavOpen.set(false)"
                routerLinkActive="bg-light-primary-tint text-light-on-primary-tint"
                class="min-h-[44px] px-3 py-2 rounded-md text-light-on-surface font-label text-label-lg flex items-center gap-3"
              >
                <mat-icon>send_money</mat-icon><span>{{ store.t().navTransfers }}</span>
              </a>
              <a
                routerLink="/transactions"
                (click)="mobileNavOpen.set(false)"
                routerLinkActive="bg-light-primary-tint text-light-on-primary-tint"
                class="min-h-[44px] px-3 py-2 rounded-md text-light-on-surface font-label text-label-lg flex items-center gap-3"
              >
                <mat-icon>swap_horiz</mat-icon><span>{{ store.t().navTransactions }}</span>
              </a>
              <a
                routerLink="/notifications"
                (click)="mobileNavOpen.set(false)"
                routerLinkActive="bg-light-primary-tint text-light-on-primary-tint"
                class="min-h-[44px] px-3 py-2 rounded-md text-light-on-surface font-label text-label-lg flex items-center gap-3"
              >
                <mat-icon>notifications</mat-icon><span>{{ store.t().navNotifications }}</span>
              </a>
              <a
                routerLink="/help-support"
                (click)="mobileNavOpen.set(false)"
                routerLinkActive="bg-light-primary-tint text-light-on-primary-tint"
                class="min-h-[44px] px-3 py-2 rounded-md text-light-on-surface font-label text-label-lg flex items-center gap-3"
              >
                <mat-icon>help</mat-icon><span>{{ store.t().navHelp }}</span>
              </a>
              <a
                routerLink="/profile-settings"
                (click)="mobileNavOpen.set(false)"
                routerLinkActive="bg-light-primary-tint text-light-on-primary-tint"
                class="min-h-[44px] px-3 py-2 rounded-md text-light-on-surface font-label text-label-lg flex items-center gap-3"
              >
                <mat-icon>settings</mat-icon><span>{{ store.t().navSettings }}</span>
              </a>
            </nav>
          </div>
          <div class="rounded-lg bg-light-surface-container-low p-3 flex flex-col gap-1">
            <span class="font-label text-label-sm text-light-on-surface-variant">{{ store.t().demoLabel }}</span>
            <span dir="ltr" class="wallet-identifier font-mono text-mono-md text-light-on-surface">{{ store.walletIdentifierDisplay() }}</span>
          </div>
        </div>
        <button
          type="button"
          class="flex-1"
          aria-label="Close navigation drawer"
          (click)="mobileNavOpen.set(false)"
        ></button>
      </div>
    }

    <!-- Logout Confirmation Dialog -->
    @if (logoutModalOpen()) {
      <div
        class="fixed inset-0 z-50 bg-light-on-surface/40 flex items-center justify-center p-4"
        role="dialog"
        aria-modal="true"
        aria-labelledby="logoutTitle"
      >
        <div
          class="w-full max-w-sm rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md"
        >
          <div class="flex items-center justify-between">
            <h3 id="logoutTitle" class="font-headline text-headline-md text-light-on-surface">
              {{ store.t().logoutTitle }}
            </h3>
            <button
              type="button"
              (click)="logoutModalOpen.set(false)"
              aria-label="Close"
              class="w-9 h-9 inline-flex items-center justify-center rounded-md hover:bg-light-surface-container-low"
            >
              <mat-icon>close</mat-icon>
            </button>
          </div>
          <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().logoutDesc }}</p>
          <div class="flex items-center justify-end gap-2 pt-2">
            <button
              type="button"
              (click)="logoutModalOpen.set(false)"
              class="min-h-[44px] px-4 rounded-md border border-light-outline-variant font-label text-label-lg text-light-on-surface"
            >
              {{ store.t().cancel }}
            </button>
            <button
              type="button"
              (click)="confirmSignOut()"
              class="inline-flex items-center justify-center min-h-[44px] px-5 rounded-md bg-light-error text-light-on-error font-label text-label-lg"
            >
              {{ store.t().signOut }}
            </button>
          </div>
        </div>
      </div>
    }

    <app-tx-drawer />
  `,
})
export class SahlShell {
  readonly store = inject(SahlStore);
  private readonly router = inject(Router);
  private readonly authSession = inject(AuthSession);

  readonly pageTitle = input.required<string>();
  readonly openMenu = signal<'notif' | 'profile' | null>(null);
  readonly mobileNavOpen = signal(false);
  readonly logoutModalOpen = signal(false);

  toggleMenu(menu: 'notif' | 'profile', event: MouseEvent): void {
    event.stopPropagation();
    this.openMenu.update((current) => (current === menu ? null : menu));
  }

  onDocumentClick(): void {
    if (this.openMenu() !== null) {
      this.openMenu.set(null);
    }
  }

  openLogoutModal(): void {
    this.openMenu.set(null);
    this.logoutModalOpen.set(true);
  }

  confirmSignOut(): void {
    this.logoutModalOpen.set(false);
    this.store.clearCustomerContext();
    this.authSession.clear();
    this.router.navigateByUrl('/');
  }
}
