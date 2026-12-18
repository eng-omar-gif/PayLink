import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatIconModule } from '@angular/material/icon';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthSession } from '../core/auth-session';
import { SahlStore } from '../core/sahl-store';

type AuthView = 'signin' | 'signup';

@Component({
  selector: 'app-sign-in',
  imports: [ReactiveFormsModule, RouterLink, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="sahl-auth sahl-auth-shell min-h-dvh bg-light-background text-light-on-background md:grid md:h-dvh md:grid-cols-[.86fr_1.14fr] xl:grid-cols-[.94fr_1.06fr]">
      <aside class="sahl-auth-visual relative hidden overflow-hidden flex-col justify-between p-7 text-white md:flex lg:p-9 xl:p-12">
        <a routerLink="/" class="sahl-auth-brand relative z-10 flex items-center gap-3 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-light-secondary-container">
          <span class="font-headline text-headline-md">{{ store.t().brand }}<small> / {{ store.t().brandSub }}</small></span>
        </a>
        <div class="sahl-auth-campaign relative z-10 mx-auto flex w-full max-w-2xl flex-1 flex-col justify-center py-5">
          <p class="sahl-auth-kicker font-label text-label-sm">{{ store.lang() === 'ar' ? 'محفظة رقمية. تفاصيل واضحة.' : 'A DIGITAL WALLET. DETAILS IN VIEW.' }}</p>
          <h1 class="sahl-auth-campaign-title mt-4 max-w-xl whitespace-pre-line font-headline text-4xl leading-[.98] tracking-[-.055em] lg:text-5xl xl:text-6xl">{{ store.lang() === 'ar' ? 'حرّك أموالك.\nوتقدّم بثقة.' : 'Move money.\nMove forward.' }}</h1>
          <p class="mt-4 max-w-md font-body text-body-md leading-7 text-white/70">{{ store.lang() === 'ar' ? 'محفظة للفواتير والتحويلات اليومية، مع مراجعة المبلغ والرسوم قبل التأكيد.' : 'A wallet for everyday bills and transfers, with the amount and fee in view before you confirm.' }}</p>

          <div class="sahl-auth-proofline mt-3 flex items-center gap-3 font-label text-label-sm text-white/60"><span class="sahl-auth-proof-dot"></span><span>{{ store.lang() === 'ar' ? 'تابع حالة كل عملية من سجل محفظتك' : 'Follow each payment in your wallet history' }}</span></div>
        </div>
        <p class="relative z-10 font-label text-label-sm text-white/45">{{ store.lang() === 'ar' ? 'محفظتك اليومية، بوضوح.' : 'Your everyday wallet, in focus.' }}</p>
      </aside>

      <div class="sahl-auth-form-side flex min-h-dvh flex-col px-4 py-4 sm:px-8 sm:py-5 md:h-dvh md:min-h-0 lg:px-10 lg:py-5 xl:px-14">
        <header class="sahl-auth-toolbar mx-auto flex w-full max-w-xl items-center justify-between gap-2">
          <a routerLink="/" class="sahl-auth-home inline-flex min-h-10 items-center gap-2 rounded-lg px-3 font-label text-label-md text-light-on-surface transition-all"><mat-icon class="sahl-auth-home-arrow text-[18px]">arrow_back</mat-icon><span>{{ backHome() }}</span></a>
          <div class="flex items-center gap-2">
            <button type="button" (click)="store.toggleLang()" [attr.aria-label]="store.t().langSwitch" class="sahl-auth-tool inline-flex h-10 items-center justify-center gap-1.5 rounded-lg border border-light-outline-variant px-2.5 font-label text-label-sm text-light-on-surface transition-all sm:px-3 sm:text-label-md">
              <mat-icon class="text-[17px]">translate</mat-icon><span>{{ store.t().langSwitch }}</span>
            </button>
            <button type="button" (click)="store.toggleTheme()" [attr.aria-label]="store.theme() === 'dark' ? (store.lang() === 'ar' ? 'التبديل إلى الوضع الفاتح' : 'Switch to light mode') : (store.lang() === 'ar' ? 'التبديل إلى الوضع الداكن' : 'Switch to dark mode')" [title]="store.theme() === 'dark' ? (store.lang() === 'ar' ? 'الوضع الفاتح' : 'Light mode') : (store.lang() === 'ar' ? 'الوضع الداكن' : 'Dark mode')" class="sahl-auth-tool inline-flex h-10 w-10 items-center justify-center rounded-lg border border-light-outline-variant text-light-primary transition-all">
              <mat-icon class="sahl-theme-icon text-[19px]">{{ store.theme() === 'dark' ? 'light_mode' : 'dark_mode' }}</mat-icon>
            </button>
          </div>
        </header>

        <div class="sahl-auth-mobile-visual mx-auto mt-4 flex w-full max-w-xl items-center gap-4 md:hidden">
          <div class="sahl-auth-mobile-word" aria-hidden="true"><span>SAHL</span></div>
          <div><p class="font-label text-label-sm tracking-[.16em] text-light-primary">{{ store.lang() === 'ar' ? 'محفظة سهل' : 'SAHL WALLET' }}</p><p class="mt-1 font-title text-title-md">{{ store.lang() === 'ar' ? 'حرّك أموالك بثقة' : 'Move money forward' }}</p></div>
        </div>

        <main class="sahl-auth-main mx-auto flex w-full max-w-xl flex-1 flex-col justify-center py-4 sm:py-5 md:min-h-0 md:py-3">
          <div class="sahl-auth-tabs mb-4 grid grid-cols-2" role="tablist" [attr.aria-label]="store.lang() === 'ar' ? 'نوع الحساب' : 'Account access'">
            <button type="button" id="signInTab" role="tab" aria-controls="authPanel" [attr.aria-selected]="activeView() === 'signin'" (click)="switchView('signin')" class="sahl-auth-tab min-h-11 font-label text-label-md transition-all" [class.sahl-auth-tab-active]="activeView() === 'signin'">
              {{ store.t().signInBtn }}
            </button>
            <button type="button" id="signUpTab" role="tab" aria-controls="authPanel" [attr.aria-selected]="activeView() === 'signup'" (click)="switchView('signup')" class="sahl-auth-tab min-h-11 font-label text-label-md transition-all" [class.sahl-auth-tab-active]="activeView() === 'signup'">
              {{ store.t().createAccountLink }}
            </button>
          </div>

          <section id="authPanel" role="tabpanel" [attr.aria-labelledby]="activeView() === 'signin' ? 'signInTab' : 'signUpTab'" class="sahl-auth-card paylink-auth-panel flex flex-col justify-center border p-4 sm:p-6 lg:p-7">
            @if (activeView() === 'signin') {
              <div class="sahl-auth-switch flex h-full flex-col justify-center gap-5">
                <div>
                  <p class="sahl-form-overline">{{ store.lang() === 'ar' ? 'مساحتك المالية، في مكانها' : 'YOUR FINANCIAL SPACE, IN FOCUS' }}</p>
                  <h1 class="mt-2 font-headline text-headline-lg">{{ store.t().welcomeTitle }}</h1>
                  <p class="mt-1 font-body text-body-md text-light-on-surface-variant">{{ store.t().welcomeSub }}</p>
                </div>
                @if (signinError()) {
                  <p class="rounded-xl bg-light-error-container px-3 py-2 font-body text-body-md text-light-on-error-container" role="alert">{{ signinError() }}</p>
                }
                <form [formGroup]="signinForm" (ngSubmit)="submitSignIn()" novalidate class="flex flex-col gap-4">
                  <label class="flex flex-col gap-1.5">
                    <span class="font-label text-label-md">{{ store.t().emailOrPhone }}</span>
                    <div class="sahl-auth-input-wrap"><mat-icon aria-hidden="true">alternate_email</mat-icon><input type="text" formControlName="identifier" autocomplete="username" class="min-h-12 w-full border border-light-outline-variant font-body text-body-lg focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/20" /></div>
                    @if (signinSubmitted() && signinForm.controls.identifier.invalid) {
                      <span class="font-label text-label-sm text-light-error" role="alert">{{ msg().identifier }}</span>
                    }
                  </label>
                  <label class="flex flex-col gap-1.5">
                    <span class="font-label text-label-md">{{ store.t().password }}</span>
                    <div class="sahl-auth-input-wrap sahl-auth-password-wrap"><mat-icon aria-hidden="true">key</mat-icon>
                      <input [type]="showSignInPass() ? 'text' : 'password'" formControlName="password" autocomplete="current-password" class="min-h-12 w-full border border-light-outline-variant pe-12 ps-3.5 font-body text-body-lg focus:border-light-primary focus:outline-none focus:ring-2 focus:ring-light-primary/20" />
                      <button type="button" (click)="showSignInPass.set(!showSignInPass())" [attr.aria-label]="showSignInPass() ? msg().hidePassword : msg().showPassword" class="absolute end-1.5 top-1.5 inline-flex h-9 w-9 items-center justify-center rounded-lg text-light-on-surface-variant">
                        <mat-icon>{{ showSignInPass() ? 'visibility_off' : 'visibility' }}</mat-icon>
                      </button>
                    </div>
                    @if (signinSubmitted() && signinForm.controls.password.invalid) {
                      <span class="font-label text-label-sm text-light-error" role="alert">{{ msg().passwordRule }}</span>
                    }
                  </label>
                  <button type="submit" [disabled]="signingIn()" class="sahl-auth-submit inline-flex min-h-12 items-center justify-center gap-2 font-label text-label-lg text-light-on-primary disabled:opacity-60">
                    @if (signingIn()) { <mat-icon class="animate-spin">progress_activity</mat-icon> }
                    {{ store.t().signInBtn }}
                  </button>
                </form>
              </div>
            } @else {
              <div class="sahl-auth-switch flex h-full flex-col justify-center gap-3">
                <div>
                  <p class="sahl-form-overline">{{ store.lang() === 'ar' ? 'ابدأ محفظتك مع سهل' : 'START YOUR SAHL WALLET' }}</p>
                  <h1 class="mt-2 font-headline text-headline-lg">{{ store.t().createTitle }}</h1>
                  <p class="mt-1 font-body text-body-md text-light-on-surface-variant">{{ msg().signupLead }}</p>
                </div>
                @if (signupError()) {
                  <p class="sahl-auth-error rounded-xl bg-light-error-container px-3 py-2 font-body text-body-md text-light-on-error-container md:col-span-2" role="alert">{{ signupMessage() || msg().signupInvalid }}</p>
                }
                <form [formGroup]="signupForm" (ngSubmit)="submitSignup()" novalidate class="sahl-signup-form grid grid-cols-1 gap-x-3 gap-y-2.5 md:grid-cols-2 md:gap-y-2">
                  <label class="sahl-auth-label flex flex-col gap-1 md:col-span-2">
                    <span class="font-label text-label-md">{{ store.t().fullName }}</span>
                    <input type="text" formControlName="name" autocomplete="name" class="min-h-11 rounded-xl border border-light-outline-variant bg-light-surface-container-lowest px-3.5 font-body text-body-md transition-shadow focus:border-light-primary focus:outline-none focus:ring-4 focus:ring-light-primary/10" />
                  </label>
                  <label class="sahl-auth-label flex flex-col gap-1.5">
                    <span class="font-label text-label-md">{{ store.t().emailAddress }}</span>
                    <input type="email" formControlName="email" autocomplete="email" class="min-h-11 rounded-xl border border-light-outline-variant bg-light-surface-container-lowest px-3.5 font-body text-body-md transition-shadow focus:border-light-primary focus:outline-none focus:ring-4 focus:ring-light-primary/10" />
                  </label>
                  <label class="sahl-auth-label flex flex-col gap-1.5">
                    <span class="font-label text-label-md">{{ store.t().mobileNumber }}</span>
                    <input type="tel" inputmode="tel" formControlName="phone" autocomplete="tel" class="min-h-11 rounded-xl border border-light-outline-variant bg-light-surface-container-lowest px-3.5 font-body text-body-md transition-shadow focus:border-light-primary focus:outline-none focus:ring-4 focus:ring-light-primary/10" />
                  </label>
                  <p class="sahl-auth-hint font-body text-label-sm leading-5 text-light-on-surface-variant md:col-span-2">{{ msg().contactHint }}</p>
                  <label class="sahl-auth-label flex flex-col gap-1.5">
                    <span class="font-label text-label-md">{{ store.t().password }}</span>
                    <div class="relative">
                      <input [type]="showSignUpPass() ? 'text' : 'password'" formControlName="pass1" autocomplete="new-password" class="min-h-11 w-full rounded-xl border border-light-outline-variant bg-light-surface-container-lowest pe-12 ps-3.5 font-body text-body-md transition-shadow focus:border-light-primary focus:outline-none focus:ring-4 focus:ring-light-primary/10" />
                      <button type="button" (click)="showSignUpPass.set(!showSignUpPass())" [attr.aria-label]="showSignUpPass() ? msg().hidePassword : msg().showPassword" class="absolute end-1.5 top-1 inline-flex h-9 w-9 items-center justify-center rounded-lg text-light-on-surface-variant">
                        <mat-icon>{{ showSignUpPass() ? 'visibility_off' : 'visibility' }}</mat-icon>
                      </button>
                    </div>
                  </label>
                  <label class="sahl-auth-label flex flex-col gap-1.5">
                    <span class="font-label text-label-md">{{ msg().confirmPassword }}</span>
                    <input [type]="showSignUpPass() ? 'text' : 'password'" formControlName="pass2" autocomplete="new-password" class="min-h-11 rounded-xl border border-light-outline-variant bg-light-surface-container-lowest px-3.5 font-body text-body-md transition-shadow focus:border-light-primary focus:outline-none focus:ring-4 focus:ring-light-primary/10" />
                  </label>
                  <ul class="sahl-password-rules flex flex-wrap gap-x-4 gap-y-1 px-3 py-2 font-body text-label-sm text-light-on-surface-variant md:col-span-2">
                    <li class="flex items-center gap-1"><mat-icon class="!h-4 !w-4 !text-[16px] text-light-primary">check_circle</mat-icon>{{ msg().passwordRule }}</li>
                    <li class="flex items-center gap-1"><mat-icon class="!h-4 !w-4 !text-[16px] text-light-primary">check_circle</mat-icon>{{ msg().passwordMix }}</li>
                  </ul>
                  <button type="submit" [disabled]="signingIn()" class="sahl-auth-submit inline-flex min-h-12 items-center justify-center gap-2 font-label text-label-lg text-light-on-primary disabled:opacity-60 md:col-span-2">
                    @if (signingIn()) { <mat-icon class="animate-spin">progress_activity</mat-icon> }
                    {{ store.t().createAccountLink }}
                  </button>
                </form>
              </div>
            }
          </section>
        </main>
      </div>
    </div>
  `,
})
export class SignInPage implements OnInit {
  readonly store = inject(SahlStore);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly session = inject(AuthSession);

  readonly activeView = signal<AuthView>('signin');
  readonly showSignInPass = signal(false);
  readonly showSignUpPass = signal(false);
  readonly signinSubmitted = signal(false);
  readonly signingIn = signal(false);
  readonly signinError = signal('');
  readonly signupError = signal(false);
  readonly signupMessage = signal('');
  readonly msg = computed(() => AUTH_MSG[this.store.lang()]);
  readonly backHome = computed(() => this.store.lang() === 'ar' ? 'العودة للرئيسية' : 'Back to home');

  readonly signinForm = this.fb.nonNullable.group({
    identifier: ['', [Validators.required, Validators.minLength(5)]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  readonly signupForm = this.fb.nonNullable.group({
    name: ['', [Validators.required]],
    email: ['', [Validators.email]],
    phone: [''],
    pass1: ['', [Validators.required, Validators.minLength(8)]],
    pass2: ['', [Validators.required, Validators.minLength(8)]],
  });

  ngOnInit(): void {
    if (this.session.accessToken()) {
      void this.router.navigateByUrl('/overview');
      return;
    }
    if (this.route.snapshot.queryParamMap.get('mode') === 'signup') this.activeView.set('signup');
  }

  switchView(view: AuthView): void {
    this.activeView.set(view);
    this.signinError.set('');
    this.signupError.set(false);
  }

  submitSignIn(): void {
    this.signinSubmitted.set(true);
    if (this.signinForm.invalid) return;
    const { identifier, password } = this.signinForm.getRawValue();
    this.signingIn.set(true);
    this.signinError.set('');
    this.store.login(identifier.trim(), password).subscribe({
      next: () => { this.signingIn.set(false); void this.router.navigateByUrl('/overview'); },
      error: (error: Error) => { this.signingIn.set(false); this.signinError.set(error.message); },
    });
  }

  submitSignup(): void {
    const v = this.signupForm.getRawValue();
    const email = v.email.trim();
    const phone = v.phone.trim();
    const contact = email || phone;
    const ok =
      v.name.trim().length > 0 &&
      contact.length >= 7 &&
      (email.length === 0 || !this.signupForm.controls.email.invalid) &&
      (phone.length === 0 || phone.length >= 8) &&
      v.pass1.length >= 8 &&
      /[A-Za-z]/.test(v.pass1) &&
      /\d/.test(v.pass1) &&
      v.pass1 === v.pass2;
    this.signupError.set(!ok);
    this.signupMessage.set('');
    if (!ok) return;
    this.signingIn.set(true);
    this.store.register(contact, v.name.trim(), v.pass1, email || null, phone || null).subscribe({
      next: () => { this.signingIn.set(false); void this.router.navigateByUrl('/overview'); },
      error: (error: Error) => {
        this.signingIn.set(false);
        this.signupError.set(true);
        this.signupMessage.set(error.message);
      },
    });
  }
}

const AUTH_MSG = {
  en: {
    identifier: 'Enter the email or mobile number you registered with.',
    passwordRule: 'Password must be at least 8 characters.',
    passwordMix: 'Include at least one letter and one number.',
    showPassword: 'Show password',
    hidePassword: 'Hide password',
    signupLead: 'Use the same email or mobile number as your sign-in contact.',
    signupInvalid: 'Add your name, an email or mobile number, and a matching password that contains a letter and a number.',
    contactHint: 'Provide an email, a mobile number, or both. The one you use to sign in must match.',
    confirmPassword: 'Confirm password',
  },
  ar: {
    identifier: 'أدخل البريد أو رقم الموبايل الذي سجّلت به.',
    passwordRule: 'كلمة المرور يجب أن تكون ٨ أحرف على الأقل.',
    passwordMix: 'يجب أن تحتوي على حرف ورقم على الأقل.',
    showPassword: 'إظهار كلمة المرور',
    hidePassword: 'إخفاء كلمة المرور',
    signupLead: 'استخدم البريد أو رقم الموبايل نفسه الذي ستسجّل به الدخول.',
    signupInvalid: 'أدخل الاسم، وبريداً أو رقم موبايل، وكلمة مرور متطابقة تحتوي على حرف ورقم.',
    contactHint: 'أدخل بريداً أو رقم موبايل أو كليهما. معرّف الدخول يجب أن يطابق أحدهما.',
    confirmPassword: 'تأكيد كلمة المرور',
  },
};
