import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { SahlStore, SahlTransaction, TxStatus, TxType } from '../core/sahl-store';
import { SahlShell } from '../layout/shell';

@Component({
  selector: 'app-transactions',
  imports: [SahlShell, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-shell [pageTitle]="store.t().transactionsTitle">
      <main class="w-full max-w-[1120px] mx-auto p-gutter-md md:p-gutter-lg flex flex-col gap-gutter-md">
        <!-- Filters -->
        <section
          class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-md flex flex-col md:flex-row gap-3 items-stretch md:items-center justify-between"
        >
          <div class="relative flex-1">
            <mat-icon class="text-[20px] text-light-outline absolute start-3 top-3 pointer-events-none">search</mat-icon>
            <input
              type="search"
              [value]="searchQuery()"
              (input)="onSearch($event)"
              [placeholder]="store.t().searchTxPlaceholder"
              class="min-h-[44px] w-full rounded-md border border-light-outline-variant ps-10 pe-3.5 py-2 font-body text-body-md focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/25"
            />
          </div>
          <div class="flex flex-wrap gap-2">
            <select
              aria-label="Filter by type"
              [value]="typeFilter()"
              (change)="onTypeChange($event)"
              class="min-h-[44px] rounded-md border border-light-outline-variant px-3 font-label text-label-md"
            >
              <option value="All">{{ store.t().allTypes }}</option>
              <option value="Bill Payment">Bill Payment</option>
              <option value="Transfer">Transfer</option>
              <option value="Add Money">Add Money</option>
            </select>
            <select
              aria-label="Filter by status"
              [value]="statusFilter()"
              (change)="onStatusChange($event)"
              class="min-h-[44px] rounded-md border border-light-outline-variant px-3 font-label text-label-md"
            >
              <option value="All">{{ store.t().allStatuses }}</option>
              <option value="Completed">Completed</option>
              <option value="Pending">Pending</option>
              <option value="Processing">Processing</option>
              <option value="Failed">Failed</option>
              <option value="Rejected">Rejected</option>
              <option value="Refunded">Refunded</option>
              <option value="Released">Funds released</option>
            </select>
          </div>
        </section>

        @if (filteredTxs().length > 0) {
          <!-- Desktop Table -->
          <section class="hidden md:block rounded-xl bg-light-surface-container-lowest border border-light-outline-variant overflow-hidden">
            <table class="w-full text-start border-collapse">
              <thead class="bg-light-surface-container-low border-b border-light-outline-variant">
                <tr class="font-label text-label-md text-light-on-surface-variant">
                  <th class="py-3 px-4 text-start">{{ store.t().dateCol }}</th>
                  <th class="py-3 px-4 text-start">{{ store.t().descCol }}</th>
                  <th class="py-3 px-4 text-start">{{ store.t().typeCol }}</th>
                  <th class="py-3 px-4 text-end">{{ store.t().amountCol }}</th>
                  <th class="py-3 px-4 text-start">{{ store.t().statusCol }}</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-light-outline-variant">
                @for (tx of filteredTxs(); track tx.ref) {
                  <tr
                    tabindex="0"
                    (click)="store.openTxDrawer(tx)"
                    (keydown.enter)="store.openTxDrawer(tx)"
                    class="cursor-pointer hover:bg-light-surface-container-low/60 transition-colors focus-visible:outline-none focus-visible:bg-light-primary-tint/30"
                  >
                    <td class="py-3.5 px-4 font-body text-body-md text-light-on-surface-variant">{{ tx.date }}</td>
                    <td class="py-3.5 px-4">
                      <p class="font-title text-title-md text-light-on-surface">{{ tx.desc }}</p>
                      <p class="font-mono text-label-sm text-light-on-surface-variant">{{ tx.ref }}</p>
                    </td>
                    <td class="py-3.5 px-4 font-body text-body-md">{{ tx.type }}</td>
                    <td
                      class="py-3.5 px-4 text-end font-label text-label-lg tabular-nums"
                      [class.text-success]="tx.amount > 0"
                    >
                      {{ store.formatEgp(tx.amount, true) }}
                    </td>
                    <td class="py-3.5 px-4">
                      <span class="inline-flex items-center gap-1 font-label text-label-sm" [class]="statusTextClass(tx.status)">
                        <mat-icon class="text-[16px]">{{ statusIcon(tx.status) }}</mat-icon>
                        <span>{{ tx.status }}</span>
                      </span>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>

          <!-- Mobile Cards -->
          <section class="md:hidden flex flex-col gap-3">
            @for (tx of filteredTxs(); track tx.ref) {
              <button
                type="button"
                (click)="store.openTxDrawer(tx)"
                class="text-start rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-4 flex items-center justify-between gap-3"
              >
                <div>
                  <p class="font-title text-title-md text-light-on-surface">{{ tx.desc }}</p>
                  <p class="font-body text-body-md text-light-on-surface-variant">{{ tx.date }} · {{ tx.type }}</p>
                </div>
                <div class="text-end flex flex-col items-end gap-1">
                  <span
                    class="font-label text-label-lg tabular-nums"
                    [class.text-success]="tx.amount > 0"
                  >
                    {{ store.formatEgp(tx.amount, true) }}
                  </span>
                  <span class="inline-flex items-center gap-1 font-label text-label-sm" [class]="statusTextClass(tx.status)">
                    <mat-icon class="text-[15px]">{{ statusIcon(tx.status) }}</mat-icon>
                    <span>{{ tx.status }}</span>
                  </span>
                </div>
              </button>
            }
          </section>
        } @else {
          <div class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-xl text-center flex flex-col items-center gap-2">
            <p class="font-title text-title-md">No matching transactions found</p>
            <p class="font-body text-body-md text-light-on-surface-variant">Try clearing your search or status filter.</p>
          </div>
        }
      </main>
    </app-shell>
  `,
})
export class TransactionsPage {
  readonly store = inject(SahlStore);

  readonly searchQuery = signal('');
  readonly typeFilter = signal<'All' | TxType>('All');
  readonly statusFilter = signal<'All' | TxStatus>('All');

  readonly filteredTxs = computed<SahlTransaction[]>(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const t = this.typeFilter();
    const st = this.statusFilter();
    return this.store
      .transactions()
      .filter(
        (x) =>
          (t === 'All' || x.type === t) &&
          (st === 'All' || x.status === st) &&
          (x.desc.toLowerCase().includes(q) || x.ref.toLowerCase().includes(q)),
      );
  });

  onSearch(event: Event): void {
    this.searchQuery.set((event.target as HTMLInputElement).value);
  }

  onTypeChange(event: Event): void {
    this.typeFilter.set((event.target as HTMLSelectElement).value as 'All' | TxType);
  }

  onStatusChange(event: Event): void {
    this.statusFilter.set((event.target as HTMLSelectElement).value as 'All' | TxStatus);
  }

  statusTextClass(s: TxStatus): string {
    if (s === 'Completed') return 'text-success';
    if (s === 'Pending' || s === 'Processing') return 'text-warning';
    if (s === 'Failed' || s === 'Rejected') return 'text-light-error';
    return 'text-info';
  }

  statusIcon(s: TxStatus): string {
    if (s === 'Completed') return 'check_circle';
    if (s === 'Pending' || s === 'Processing') return 'schedule';
    if (s === 'Failed' || s === 'Rejected') return 'error';
    if (s === 'Released') return 'lock_open';
    return 'check_circle';
  }
}
