import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthSession } from '../core/auth-session';
import { PayLinkApi } from '../core/paylink-api';

@Component({
  selector: 'app-admin-login',
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="min-h-dvh bg-light-background px-4 py-10 text-light-on-background sm:grid sm:place-items-center">
      <section class="mx-auto w-full max-w-md rounded-3xl border border-light-outline-variant bg-light-surface-container-lowest p-6 shadow-xl sm:p-9">
        <a routerLink="/" class="font-headline text-title-lg tracking-[.18em] text-light-primary">SAHL</a>
        <p class="mt-8 text-label-sm font-semibold uppercase tracking-[.18em] text-light-primary">Operations access</p>
        <h1 class="mt-2 font-headline text-headline-lg">Admin sign in</h1>
        <p class="mt-2 text-body-md text-light-on-surface-variant">Manage verification reviews, payment monitoring and reconciliation.</p>
        @if (error()) { <p class="mt-5 rounded-xl bg-light-error-container px-4 py-3 text-body-sm text-light-on-error-container" role="alert">{{ error() }}</p> }
        <form class="mt-6 flex flex-col gap-4" [formGroup]="form" (ngSubmit)="submit()">
          <label class="flex flex-col gap-1.5">
            <span class="text-label-md font-semibold">Admin email</span>
            <input class="min-h-12 rounded-xl border border-light-outline-variant bg-light-background px-4 text-body-md outline-none focus:border-light-primary focus:ring-2 focus:ring-light-primary/20" type="email" formControlName="email" autocomplete="username" />
          </label>
          <label class="flex flex-col gap-1.5">
            <span class="text-label-md font-semibold">Password</span>
            <input class="min-h-12 rounded-xl border border-light-outline-variant bg-light-background px-4 text-body-md outline-none focus:border-light-primary focus:ring-2 focus:ring-light-primary/20" type="password" formControlName="password" autocomplete="current-password" />
          </label>
          <button class="mt-2 min-h-12 rounded-xl bg-light-primary px-5 font-semibold text-white transition hover:bg-light-primary/90 disabled:opacity-60" type="submit" [disabled]="busy()">
            {{ busy() ? 'Signing in…' : 'Sign in to Admin' }}
          </button>
        </form>
        <a routerLink="/sign-in" class="mt-6 inline-block text-label-md font-semibold text-light-primary hover:underline">Customer sign in</a>
      </section>
    </main>
  `,
})
export class AdminLoginPage {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(PayLinkApi);
  private readonly session = inject(AuthSession);
  private readonly router = inject(Router);

  readonly busy = signal(false);
  readonly error = signal('');
  readonly form = this.fb.nonNullable.group({
    email: ['admin@gmail.com', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  submit(): void {
    if (this.form.invalid || this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    const { email, password } = this.form.getRawValue();
    this.api.adminLogin(email.trim(), password).subscribe({
      next: (token) => {
        this.busy.set(false);
        if (!token.accessToken) { this.error.set('The API did not return an access token.'); return; }
        this.session.clear();
        this.session.setToken(token.accessToken, 'Admin');
        void this.router.navigateByUrl('/admin');
      },
      error: (error: Error) => { this.busy.set(false); this.error.set(error.message); },
    });
  }
}
