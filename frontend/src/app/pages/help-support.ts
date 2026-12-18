import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SahlStore } from '../core/sahl-store';
import { SahlShell } from '../layout/shell';

interface FaqItem {
  q: string;
  a: string;
}

@Component({
  selector: 'app-help-support',
  imports: [SahlShell, MatIconModule, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-shell [pageTitle]="store.t().helpTitle">
      <main class="w-full max-w-[1120px] mx-auto p-gutter-md md:p-gutter-lg grid grid-cols-1 lg:grid-cols-12 gap-gutter-lg items-start">
        <!-- Searchable FAQ -->
        <section class="lg:col-span-7 flex flex-col gap-gutter-md">
          <div class="relative">
            <mat-icon class="text-[20px] text-light-outline absolute start-3.5 top-3 pointer-events-none">search</mat-icon>
            <input
              type="search"
              [value]="faqSearch()"
              (input)="onSearch($event)"
              [placeholder]="store.t().searchFaqPlaceholder"
              class="min-h-[44px] w-full rounded-md border border-light-outline-variant bg-light-surface-container-lowest ps-10 pe-3.5 py-2 font-body text-body-lg focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/25"
            />
          </div>

          @if (filteredFaqs().length > 0) {
            <div class="flex flex-col gap-3">
              @for (f of filteredFaqs(); track f.q; let first = $first) {
                <details
                  class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-md"
                  [open]="first && !faqSearch()"
                >
                  <summary class="cursor-pointer font-title text-title-md text-light-on-surface flex items-center justify-between gap-2">
                    <span>{{ f.q }}</span>
                  </summary>
                  <p class="mt-2 font-body text-body-md text-light-on-surface-variant">{{ f.a }}</p>
                </details>
              }
            </div>
          } @else {
            <div class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg text-center">
              <p class="font-title text-title-md">No help articles matched your search</p>
              <p class="font-body text-body-md text-light-on-surface-variant">
                {{ store.lang() === 'ar' ? 'جرّب كلمة أخرى.' : 'Try another keyword.' }}
              </p>
            </div>
          }
        </section>

        <!-- Contact Support Form -->
        <section class="lg:col-span-5 rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
          <h2 class="font-headline text-headline-md">{{ store.t().contactSupportTitle }}</h2>
          <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().contactSupportSub }}</p>

          <form [formGroup]="supportForm" (ngSubmit)="submitSupport()" class="flex flex-col gap-3">
            <label class="flex flex-col gap-1">
              <span class="font-label text-label-md">{{ store.lang() === 'ar' ? 'نوع الطلب' : 'Category' }}</span>
              <select formControlName="category" class="min-h-11 rounded-md border border-light-outline-variant px-3">
                <option value="Bills">{{ store.lang() === 'ar' ? 'الفواتير' : 'Bills' }}</option>
                <option value="Wallet">{{ store.lang() === 'ar' ? 'المحفظة' : 'Wallet' }}</option>
                <option value="Account">{{ store.lang() === 'ar' ? 'الحساب' : 'Account' }}</option>
                <option value="Other">{{ store.lang() === 'ar' ? 'أخرى' : 'Other' }}</option>
              </select>
            </label>
            <label class="flex flex-col gap-1">
              <span class="font-label text-label-md">{{ store.lang() === 'ar' ? 'عنوان الطلب' : 'Subject' }}</span>
              <input formControlName="subject" maxlength="120" class="min-h-11 rounded-md border border-light-outline-variant px-3" />
            </label>
            <label class="flex flex-col gap-1">
              <span class="font-label text-label-md">{{ store.lang() === 'ar' ? 'التفاصيل' : 'Message' }}</span>
              <textarea formControlName="message" maxlength="4000" rows="5" class="rounded-md border border-light-outline-variant p-3"></textarea>
            </label>
            @if (supportError()) { <p role="alert" class="text-light-error">{{ supportError() }}</p> }
            @if (createdTicketId()) {
              <p role="status" class="rounded-lg bg-success-container p-3 text-on-success-container">
                {{ store.lang() === 'ar' ? 'تم تسجيل طلب الدعم. رقم الطلب: ' : 'Support request recorded. Ticket: ' }}{{ createdTicketId() }}
              </p>
            }
            <button type="submit" [disabled]="submitting() || supportForm.invalid" class="min-h-11 rounded-md bg-light-primary px-4 font-label text-light-on-primary disabled:opacity-60">
              {{ submitting() ? (store.lang() === 'ar' ? 'جارٍ الإرسال…' : 'Submitting…') : (store.lang() === 'ar' ? 'إرسال الطلب' : 'Submit request') }}
            </button>
          </form>
        </section>
      </main>
    </app-shell>
  `,
})
export class HelpSupportPage {
  readonly store = inject(SahlStore);
  private readonly fb = inject(FormBuilder);

  readonly faqSearch = signal('');
  readonly submitting = signal(false);
  readonly supportError = signal('');
  readonly createdTicketId = signal('');
  readonly supportForm = this.fb.nonNullable.group({
    category: ['Other'],
    subject: ['', [Validators.required, Validators.maxLength(120)]],
    message: ['', [Validators.required, Validators.maxLength(4000)]],
  });

  private readonly faqs: FaqItem[] = [
    {
      q: 'How do I switch Sahl to Arabic?',
      a: 'Use the language control in the top bar, or open Settings and choose العربية. The layout switches to right-to-left.',
    },
    {
      q: 'Where does my balance come from?',
      a: 'Available and held balances are loaded from your Sahl wallet after you sign in.',
    },
    {
      q: 'How do I pay a bill?',
      a: 'Open Pay Bills, choose an active biller, enter the details it asks for, review the quote, and confirm. The payment status is saved with a reference.',
    },
    {
      q: 'How are transfer fees shown?',
      a: 'Review the transfer summary before you confirm. The screen shows the amount and any fee returned for that transfer.',
    },
  ];

  readonly filteredFaqs = computed(() => {
    const q = this.faqSearch().trim().toLowerCase();
    if (!q) return this.faqs;
    return this.faqs.filter((f) => f.q.toLowerCase().includes(q) || f.a.toLowerCase().includes(q));
  });

  onSearch(event: Event): void {
    this.faqSearch.set((event.target as HTMLInputElement).value);
  }

  submitSupport(): void {
    if (this.supportForm.invalid || this.submitting()) return;
    const value = this.supportForm.getRawValue();
    this.submitting.set(true);
    this.supportError.set('');
    this.createdTicketId.set('');
    this.store.submitSupportTicket(value.category, value.subject.trim(), value.message.trim()).subscribe({
      next: (ticket) => {
        this.submitting.set(false);
        this.createdTicketId.set(ticket.ticketId);
        this.supportForm.reset({ category: 'Other', subject: '', message: '' });
      },
      error: (error: Error) => { this.submitting.set(false); this.supportError.set(error.message); },
    });
  }
}
