import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { effect } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { SahlStore } from '../core/sahl-store';
import { SahlShell } from '../layout/shell';

@Component({
  selector: 'app-profile-settings',
  imports: [SahlShell, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-shell [pageTitle]="store.t().settingsTitle">
      <main class="w-full max-w-[900px] mx-auto p-gutter-md md:p-gutter-lg flex flex-col gap-gutter-lg">
        <!-- Profile Section -->
        <section class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
          <div class="flex items-center justify-between">
            <h2 class="font-headline text-headline-md">{{ store.t().myProfile }}</h2>
            @if (!editingProfile()) {
              <button
                type="button"
                (click)="startEdit()"
                class="min-h-[40px] px-4 rounded-md border border-light-outline-variant font-label text-label-md hover:bg-light-surface-container-low"
              >
                {{ store.t().editProfile }}
              </button>
            }
          </div>

          <form [formGroup]="profileForm" (ngSubmit)="saveProfile()" class="grid grid-cols-1 sm:grid-cols-2 gap-gutter-md">
            <label class="flex flex-col gap-1.5">
              <span class="font-label text-label-md">{{ store.t().fullName }}</span>
              <input
                type="text"
                formControlName="name"
                class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-lg disabled:opacity-80"
                [class.bg-light-surface-container-low]="!editingProfile()"
                [class.bg-light-surface-container-lowest]="editingProfile()"
              />
            </label>

            <label class="flex flex-col gap-1.5">
              <span class="font-label text-label-md">{{ store.t().mobileNumber }}</span>
              <input
                type="tel"
                formControlName="phone"
                class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-lg disabled:opacity-80"
                [class.bg-light-surface-container-low]="!editingProfile()"
                [class.bg-light-surface-container-lowest]="editingProfile()"
              />
            </label>

            <label class="flex flex-col gap-1.5 sm:col-span-2">
              <span class="font-label text-label-md">{{ store.t().emailAddress }}</span>
              <input
                type="email"
                formControlName="email"
                class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-lg disabled:opacity-80"
                [class.bg-light-surface-container-low]="!editingProfile()"
                [class.bg-light-surface-container-lowest]="editingProfile()"
              />
            </label>

            @if (editingProfile()) {
              <div class="sm:col-span-2 flex items-center gap-2">
                <button
                  type="submit"
                  class="min-h-[44px] px-5 rounded-md bg-light-primary text-light-on-primary font-label text-label-lg hover:bg-light-primary-container"
                >
                  {{ store.t().saveChanges }}
                </button>
                <button
                  type="button"
                  (click)="cancelEdit()"
                  class="min-h-[44px] px-4 rounded-md border border-light-outline-variant font-label text-label-lg"
                >
                  {{ store.t().cancel }}
                </button>
              </div>
            }
          </form>

          @if (profileSaved()) {
            <div class="rounded-md bg-success-container text-on-success-container p-3 font-body text-body-md" role="status">
              {{ store.t().profSaved }}
            </div>
          }
          @if (profileError()) {
            <div class="rounded-md bg-light-error-container text-light-on-error-container p-3 font-body text-body-md" role="alert">{{ profileError() }}</div>
          }
        </section>

        <!-- Preferences: Language & RTL -->
        <section class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
          <h2 class="font-headline text-headline-md">{{ store.t().preferences }}</h2>
          <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3 p-3 rounded-lg bg-light-surface-container-low">
            <div>
              <p class="font-title text-title-md">{{ store.t().langDirTitle }}</p>
              <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().langDirDesc }}</p>
            </div>
            <div class="flex gap-2" role="group" aria-label="Language selector">
              <button
                type="button"
                (click)="store.setLang('en')"
                class="min-h-[44px] px-4 rounded-md font-label text-label-lg whitespace-nowrap transition-colors"
                [class.bg-light-primary]="store.lang() === 'en'"
                [class.text-light-on-primary]="store.lang() === 'en'"
                [class.border]="store.lang() !== 'en'"
                [class.border-light-outline-variant]="store.lang() !== 'en'"
                [class.bg-light-surface-container-lowest]="store.lang() !== 'en'"
                [class.text-light-on-surface]="store.lang() !== 'en'"
              >
                English
              </button>
              <button
                type="button"
                (click)="store.setLang('ar')"
                class="min-h-[44px] px-4 rounded-md font-label text-label-lg whitespace-nowrap transition-colors"
                [class.bg-light-primary]="store.lang() === 'ar'"
                [class.text-light-on-primary]="store.lang() === 'ar'"
                [class.border]="store.lang() !== 'ar'"
                [class.border-light-outline-variant]="store.lang() !== 'ar'"
                [class.bg-light-surface-container-lowest]="store.lang() !== 'ar'"
                [class.text-light-on-surface]="store.lang() !== 'ar'"
              >
                العربية
              </button>
            </div>
          </div>
        </section>

        <!-- Security -->
        <section class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
          <h2 class="font-headline text-headline-md">{{ store.t().securityTitle }}</h2>
          <form [formGroup]="securityForm" (ngSubmit)="changePassword()" class="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <input
              type="password"
              formControlName="currentPass"
              placeholder="Current password"
              class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-md"
            />
            <input
              type="password"
              formControlName="newPass"
              placeholder="New password (min 8)"
              class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-md"
            />
            <input
              type="password"
              formControlName="confirmPass"
              placeholder="Confirm new password"
              class="min-h-[44px] rounded-md border border-light-outline-variant px-3.5 py-2 font-body text-body-md"
            />
            <div class="sm:col-span-3 flex flex-wrap items-center justify-between gap-3 pt-1">
              <button
                type="submit"
                class="min-h-[44px] px-5 rounded-md bg-light-primary text-light-on-primary font-label text-label-lg hover:bg-light-primary-container"
              >
                {{ store.t().updatePassBtn }}
              </button>
              <button
                type="button"
                (click)="logoutDialogOpen.set(true)"
                class="min-h-[44px] px-4 rounded-md border border-light-error text-light-error font-label text-label-lg hover:bg-light-error-container/30"
              >
                {{ store.t().signOut }}
              </button>
            </div>
          </form>

          @if (passFeedback(); as fbState) {
            <div
              class="rounded-md p-3 font-body text-body-md"
              role="status"
              [class.bg-success-container]="fbState.ok"
              [class.text-on-success-container]="fbState.ok"
              [class.bg-light-error-container]="!fbState.ok"
              [class.text-light-on-error-container]="!fbState.ok"
            >
              {{ fbState.text }}
            </div>
          }
        </section>

      </main>
    </app-shell>

    <!-- Logout Dialog -->
    @if (logoutDialogOpen()) {
      <div class="fixed inset-0 z-50 bg-light-on-surface/40 flex items-center justify-center p-4" role="dialog" aria-modal="true">
        <div class="w-full max-w-sm rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-lg flex flex-col gap-gutter-md">
          <h3 class="font-headline text-headline-md">{{ store.t().logoutTitle }}</h3>
          <p class="font-body text-body-md text-light-on-surface-variant">You will return to the Sign In screen.</p>
          <div class="flex justify-end gap-2">
            <button
              type="button"
              (click)="logoutDialogOpen.set(false)"
              class="min-h-[44px] px-4 rounded-md border border-light-outline-variant font-label text-label-lg"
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

  `,
})
export class ProfileSettingsPage {
  readonly store = inject(SahlStore);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  readonly editingProfile = signal(false);
  readonly profileSaved = signal(false);
  readonly profileError = signal('');
  readonly passFeedback = signal<{ ok: boolean; text: string } | null>(null);
  readonly logoutDialogOpen = signal(false);

  readonly profileForm = this.fb.nonNullable.group({
    name: [{ value: this.store.user().name, disabled: true }, [Validators.required]],
    phone: [{ value: this.store.user().phone, disabled: true }],
    email: [{ value: this.store.user().email, disabled: true }, [Validators.email]],
  });

  readonly securityForm = this.fb.nonNullable.group({
    currentPass: [''],
    newPass: [''],
    confirmPass: [''],
  });

  constructor() {
    effect(() => {
      const user = this.store.user();
      if (!this.editingProfile())
        this.profileForm.reset({ name: user.name, phone: user.phone, email: user.email }, { emitEvent: false });
    });
  }

  startEdit(): void {
    this.editingProfile.set(true);
    this.profileForm.enable();
  }

  cancelEdit(): void {
    this.editingProfile.set(false);
    this.profileForm.reset({
      name: this.store.user().name,
      phone: this.store.user().phone,
      email: this.store.user().email,
    });
    this.profileForm.disable();
  }

  saveProfile(): void {
    if (this.profileForm.invalid || !this.store.customerId()) return;
    const value = this.profileForm.getRawValue();
    this.profileError.set('');
    this.profileSaved.set(false);
    this.store.updateProfile(value.name.trim(), value.email, value.phone).subscribe({
      next: () => { this.profileSaved.set(true); this.editingProfile.set(false); this.profileForm.disable(); },
      error: (error: Error) => this.profileError.set(error.message),
    });
  }

  changePassword(): void {
    const { currentPass, newPass, confirmPass } = this.securityForm.getRawValue();
    if (!currentPass || !newPass || !confirmPass || newPass !== confirmPass || newPass.length < 8 || !/[A-Za-z]/.test(newPass) || !/[0-9]/.test(newPass)) {
      this.passFeedback.set({
        ok: false,
        text: 'Enter your current password and a matching new password with at least 8 characters, including a letter and a number.',
      });
      return;
    }
    this.passFeedback.set(null);
    this.store.changePassword(currentPass, newPass).subscribe({
      next: () => {
        this.securityForm.reset();
        this.passFeedback.set({ ok: true, text: 'Password updated successfully.' });
      },
      error: (error: Error) => this.passFeedback.set({ ok: false, text: error.message }),
    });
  }

  confirmSignOut(): void {
    this.logoutDialogOpen.set(false);
    this.store.clearCustomerContext();
    this.router.navigateByUrl('/');
  }

}
