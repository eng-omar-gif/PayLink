import { isPlatformBrowser } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, OnDestroy, PLATFORM_ID, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { LANDING_COPY } from '../core/i18n';
import { PayLinkApi } from '../core/paylink-api';
import { AuthSession } from '../core/auth-session';
import { SahlStore } from '../core/sahl-store';
import { BrandMark } from '../shared/brand-mark';

interface ServiceCard {
  name: string;
  category: string;
  icon: string;
}

@Component({
  selector: 'app-landing',
  imports: [RouterLink, MatIconModule, BrandMark],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="sahl-page min-h-screen bg-light-background text-light-on-background">
      <header class="sahl-landing-nav sticky top-0 z-30 border-b border-light-outline-variant/50 backdrop-blur-xl">
        <div class="mx-auto flex h-16 max-w-6xl items-center justify-between gap-3 px-4 sm:px-6">
          <a routerLink="/" class="flex items-center gap-2.5 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-light-primary">
            <app-brand-mark [size]="34" />
            <span class="font-headline text-headline-md text-light-primary">{{ store.t().brand }}</span>
          </a>

          <nav class="hidden items-center gap-1 lg:flex" [attr.aria-label]="copy().navHome">
            @for (link of links; track link.href) {
              <a [href]="link.href" class="rounded-md px-3 py-2 font-label text-label-md text-light-on-surface-variant hover:bg-light-surface-container-low hover:text-light-on-surface">
                {{ link.label() }}
              </a>
            }
          </nav>

          <div class="flex items-center gap-2">
            <button type="button" (click)="store.toggleLang()" [attr.aria-label]="store.t().langSwitch" class="inline-flex h-10 w-10 sm:w-auto items-center justify-center gap-1.5 rounded-xl border border-light-outline-variant bg-light-surface-container-lowest px-2.5 font-label text-label-md shadow-sm">
              <mat-icon class="text-[18px]">translate</mat-icon>
              <span class="hidden sm:inline">{{ store.t().langSwitch }}</span>
            </button>
            <button type="button" (click)="store.toggleTheme()" [attr.aria-label]="store.theme() === 'dark' ? (store.lang() === 'ar' ? 'التبديل إلى الوضع الفاتح' : 'Switch to light mode') : (store.lang() === 'ar' ? 'التبديل إلى الوضع الداكن' : 'Switch to dark mode')" [title]="store.theme() === 'dark' ? 'Light mode' : 'Dark mode'" class="inline-flex h-10 w-10 items-center justify-center rounded-xl border border-light-outline-variant bg-light-surface-container-lowest text-light-primary transition-colors hover:bg-light-surface-container-low">
              <mat-icon class="text-[19px]">{{ store.theme() === 'dark' ? 'light_mode' : 'dark_mode' }}</mat-icon>
            </button>
            @if (signedIn()) {
              <a routerLink="/overview" class="hidden min-h-10 items-center rounded-xl bg-light-primary px-3.5 font-label text-label-md text-light-on-primary shadow-sm hover:bg-light-primary-container sm:inline-flex">
                {{ copy().openApp }}
              </a>
            } @else {
              <a routerLink="/sign-in" class="hidden min-h-10 items-center rounded-md px-3 font-label text-label-md text-light-primary sm:inline-flex">
                {{ copy().signIn }}
              </a>
              <a routerLink="/sign-in" [queryParams]="{ mode: 'signup' }" class="hidden min-h-10 items-center rounded-xl bg-light-primary px-3.5 font-label text-label-md text-light-on-primary shadow-sm hover:bg-light-primary-container sm:inline-flex">
                {{ copy().createAccount }}
              </a>
            }
            <button type="button" class="inline-flex h-10 w-10 items-center justify-center rounded-md border border-light-outline-variant lg:hidden" [attr.aria-label]="menuOpen() ? copy().closeMenu : copy().menu" (click)="menuOpen.set(!menuOpen())">
              <mat-icon>{{ menuOpen() ? 'close' : 'menu' }}</mat-icon>
            </button>
          </div>
        </div>
        @if (menuOpen()) {
          <nav class="sahl-menu-enter flex flex-col gap-1 border-t border-light-outline-variant px-4 py-3 lg:hidden" [attr.aria-label]="copy().navHome">
            @for (link of links; track link.href) {
              <a [href]="link.href" (click)="menuOpen.set(false)" class="min-h-11 rounded-md px-3 py-2 font-label text-label-lg">{{ link.label() }}</a>
            }
            @if (!signedIn()) {
              <a routerLink="/sign-in" class="min-h-11 rounded-md px-3 py-2 font-label text-label-lg text-light-primary">{{ copy().signIn }}</a>
            }
          </nav>
        }
      </header>

      <main>
        <section id="home" class="sahl-hero sahl-cinematic-hero relative mx-auto flex max-w-[1440px] items-center justify-center overflow-hidden px-4 py-16 sm:px-8 sm:py-20 lg:min-h-[calc(100svh-68px)] lg:px-14 lg:py-16 xl:px-20">
          <div aria-hidden="true" class="sahl-hero-wash"></div>
          <div class="sahl-hero-copy relative z-10 flex w-full flex-col items-center gap-6 text-center sm:gap-7">
            <p class="sahl-hero-eyebrow font-label text-label-sm uppercase tracking-[.24em]">SAHL <span aria-hidden="true"></span> {{ store.lang() === 'ar' ? 'مدفوعات يومية بوضوح' : 'EVERYDAY, IN CLEARER VIEW' }}</p>
            <h1 class="sahl-hero-title max-w-4xl whitespace-pre-line font-headline text-[clamp(3.5rem,9.2vw,8rem)] leading-[.94] tracking-[-.07em] text-light-on-surface">
              {{ copy().heroTitle }}
            </h1>
            <p class="max-w-xl font-body text-base leading-7 text-light-on-surface-variant sm:text-lg sm:leading-8">{{ copy().heroBody }}</p>
            <div class="flex flex-wrap items-center justify-center gap-3 pt-1">
              <a [routerLink]="signedIn() ? '/overview' : '/sign-in'" [queryParams]="signedIn() ? {} : { mode: 'signup' }" class="sahl-cta sahl-primary-action inline-flex min-h-14 items-center justify-center gap-2 rounded-xl bg-light-primary px-7 font-label text-label-lg text-light-on-primary shadow-lg shadow-blue-900/15 hover:bg-light-primary-container">
                {{ signedIn() ? copy().openApp : copy().getStarted }}
                <mat-icon class="text-[18px] rtl-flip">arrow_forward</mat-icon>
              </a>
              <a href="#features" class="sahl-text-action inline-flex min-h-14 items-center gap-2 rounded-xl border border-light-outline-variant/70 px-6 font-label text-label-lg text-light-on-surface">{{ copy().explore }}</a>
            </div>
          </div>
        </section>

        <section class="sahl-trust-rail sahl-reveal sahl-reveal--trust relative px-4 py-8 sm:px-8 lg:px-14" aria-label="{{ store.lang() === 'ar' ? 'حقائق من التطبيق' : 'What Sahl actually does' }}">
          <div class="mx-auto grid max-w-7xl gap-5 border-y border-light-outline-variant/60 py-5 sm:grid-cols-[1fr_2fr] sm:items-center">
            <p class="font-label text-label-sm tracking-wide text-light-on-surface-variant">{{ store.lang() === 'ar' ? 'مصمم حول وظائف موجودة في التطبيق' : 'Designed around what is live in the app' }}</p>
            <div class="grid grid-cols-2 gap-x-5 gap-y-3 md:grid-cols-4">
              <span><mat-icon>account_balance_wallet</mat-icon>{{ store.lang() === 'ar' ? 'رصيد المحفظة' : 'Wallet balance' }}</span>
              <span><mat-icon>receipt_long</mat-icon>{{ store.lang() === 'ar' ? 'دليل الخدمات' : 'Live service catalog' }}</span>
              <span><mat-icon>request_quote</mat-icon>{{ store.lang() === 'ar' ? 'مراجعة الرسوم' : 'Fee review' }}</span>
              <span><mat-icon>history</mat-icon>{{ store.lang() === 'ar' ? 'سجل المعاملات' : 'Transaction history' }}</span>
            </div>
          </div>
        </section>

        <section id="features" class="sahl-reveal sahl-reveal--features relative mx-auto grid max-w-7xl gap-10 overflow-hidden px-4 py-16 sm:px-6 lg:grid-cols-[.8fr_1.2fr] lg:gap-20 lg:px-10 lg:py-24">
          <div aria-hidden="true" class="sahl-feature-sculpture relative hidden min-h-[390px] items-center justify-center lg:flex">
            <div class="sahl-feature-orbit"></div>
            <div class="sahl-feature-orbit sahl-feature-orbit-inner"></div>
            <div class="sahl-feature-core flex h-48 w-48 items-center justify-center rounded-full bg-gradient-to-br from-[#172D46] via-[#2789D8] to-[#48C6C8] text-white shadow-[0_30px_70px_-35px_rgba(21,94,239,.65)]"><mat-icon class="!h-20 !w-20 !text-[80px]">credit_card</mat-icon></div>
            <span class="sahl-feature-satellite sahl-feature-satellite-a"><mat-icon>bolt</mat-icon></span>
            <span class="sahl-feature-satellite sahl-feature-satellite-b"><mat-icon>receipt_long</mat-icon></span>
            <span class="sahl-feature-satellite sahl-feature-satellite-c"><mat-icon>send_money</mat-icon></span>
          </div>
          <div class="relative z-10 self-center">
            <p class="font-label text-label-md uppercase tracking-[.16em] text-light-primary">{{ store.lang() === 'ar' ? 'سهل في يومك' : 'Built around your day' }}</p>
            <h2 class="mt-3 max-w-xl font-headline text-3xl leading-tight tracking-[-.035em] text-light-on-surface sm:text-4xl">{{ copy().valueTitle }}</h2>
            <p class="mt-3 max-w-xl font-body text-body-lg leading-7 text-light-on-surface-variant">{{ copy().valueBody }}</p>
            <div class="mt-8 divide-y divide-light-outline-variant/80 border-y border-light-outline-variant/80">
              @for (item of copy().values; track item.title; let i = $index) {
                <article class="sahl-benefit-row group flex items-start gap-4 py-4" [style.--row-index]="i">
                  <span class="flex h-11 w-11 shrink-0 items-center justify-center rounded-2xl bg-light-surface-container-lowest text-light-primary shadow-[0_8px_22px_-16px_rgba(21,94,239,.75)] ring-1 ring-light-outline-variant/70 transition-transform duration-300 group-hover:-rotate-6 group-hover:scale-105">
                    <mat-icon>{{ item.icon }}</mat-icon>
                  </span>
                  <div><h3 class="font-title text-title-lg text-light-on-surface">{{ item.title }}</h3><p class="mt-1 font-body text-body-md leading-6 text-light-on-surface-variant">{{ item.body }}</p></div>
                  <span class="ms-auto hidden font-mono text-label-sm text-light-primary/60 sm:block">0{{ i + 1 }}</span>
                </article>
              }
            </div>
          </div>
        </section>

        <section id="wallet" class="sahl-wallet-story relative overflow-hidden px-4 py-16 sm:px-8 lg:px-14 lg:py-24">
          <div aria-hidden="true" class="sahl-wallet-story-light"></div>
          <div class="sahl-wallet-story-inner sahl-reveal sahl-reveal--wallet relative mx-auto grid max-w-7xl items-center gap-12 lg:grid-cols-[1.05fr_.95fr] lg:gap-20">
            <div class="sahl-product-stack relative mx-auto flex min-h-[340px] w-full max-w-[590px] items-center justify-center sm:min-h-[430px]" aria-hidden="true">
              <div class="sahl-wallet-story-ring"></div>
              <div class="sahl-story-card sahl-story-card-back"><span class="font-label text-label-sm tracking-[.2em]">SAHL / سهل</span><mat-icon>contactless</mat-icon><span class="sahl-card-chip"></span></div>
              <div class="sahl-story-card sahl-story-card-main">
                <div class="flex items-start justify-between"><div><span class="font-label text-label-sm tracking-[.2em] text-white/65">SAHL WALLET</span><mat-icon class="mt-2 block text-white/80">account_balance_wallet</mat-icon></div><app-brand-mark [size]="36" /></div>
                <div class="mt-auto"><span class="font-label text-label-sm text-white/70">{{ copy().previewBalance }}</span><p class="mt-1 font-headline text-3xl tracking-[.14em]">EGP <span class="text-white/65">••••</span></p></div>
                <div class="mt-5 flex items-center justify-between border-t border-white/20 pt-3 font-label text-label-sm text-white/70"><span>{{ store.lang() === 'ar' ? 'المتاح والمحجوز' : 'Available · Held' }}</span><mat-icon>north_east</mat-icon></div>
              </div>
              <div class="sahl-card-reflection"></div>
            </div>
            <div class="relative z-10 max-w-xl">
              <p class="sahl-section-index">{{ store.lang() === 'ar' ? '01 / المحفظة' : '01 / THE WALLET' }}</p>
              <h2 class="mt-4 font-headline text-4xl leading-[1.04] tracking-[-.05em] sm:text-6xl">{{ store.lang() === 'ar' ? 'أموالك، في صورة أوضح.' : 'A wallet with a clearer point of view.' }}</h2>
              <p class="mt-5 max-w-lg font-body text-body-lg leading-8 text-light-on-surface-variant">{{ store.lang() === 'ar' ? 'اعرف رصيدك المتاح والمبالغ المحجوزة، وأضف الأموال وتابع حركة المحفظة من مكان واحد.' : 'See available and held funds, add money, and follow wallet activity from one considered space.' }}</p>
              <div class="sahl-wallet-specs mt-9 grid max-w-md grid-cols-2 gap-x-7 border-t border-light-outline-variant/60 pt-5">
                <div><mat-icon>account_balance_wallet</mat-icon><p>{{ store.lang() === 'ar' ? 'رصيد من سجل المحفظة' : 'Ledger-backed balance' }}</p></div>
                <div><mat-icon>visibility</mat-icon><p>{{ store.lang() === 'ar' ? 'إخفاء الرصيد وقت الحاجة' : 'Balance visibility control' }}</p></div>
              </div>
              <a [routerLink]="signedIn() ? '/my-wallet' : '/sign-in'" class="mt-8 inline-flex items-center gap-2 font-label text-label-lg text-light-primary hover:gap-3 transition-all">{{ store.lang() === 'ar' ? 'استكشف المحفظة' : 'Explore the wallet' }} <mat-icon class="text-[18px] rtl-flip">arrow_forward</mat-icon></a>
            </div>
          </div>
        </section>

        <section id="services" class="sahl-service-band relative overflow-hidden bg-[#172D46] text-white">
          <div aria-hidden="true" class="sahl-service-wave"></div>
          <div class="sahl-reveal sahl-reveal--services relative z-10 mx-auto grid max-w-7xl gap-8 px-4 py-16 sm:px-6 lg:grid-cols-[.72fr_1.28fr] lg:gap-16 lg:px-10 lg:py-20">
            <div class="self-center">
              <p class="font-label text-label-md uppercase tracking-[.16em] text-[#48C6C8]">{{ store.lang() === 'ar' ? 'الخدمات المتاحة' : 'At your fingertips' }}</p>
              <h2 class="mt-3 font-headline text-3xl leading-tight tracking-[-.035em] sm:text-4xl">{{ copy().servicesTitle }}</h2>
              <p class="mt-3 max-w-md font-body text-body-lg leading-7 text-white/70">{{ copy().servicesBody }}</p>
              <a [routerLink]="signedIn() ? '/overview' : '/sign-in'" [queryParams]="signedIn() ? {} : { mode: 'signup' }" class="mt-6 inline-flex min-h-11 items-center gap-2 rounded-xl border border-white/25 bg-light-surface-container-lowest/10 px-4 font-label text-label-md text-white backdrop-blur transition hover:bg-light-surface-container-lowest/15">
                {{ signedIn() ? copy().openApp : copy().getStarted }} <mat-icon class="text-[18px] rtl-flip">arrow_forward</mat-icon>
              </a>
            </div>
            @if (servicesState() === 'loading') {
              <div class="grid content-center gap-3 sm:grid-cols-2" role="status" [attr.aria-label]="copy().servicesLoading">
                @for (slot of [0, 1, 2, 3]; track slot) {
                  <div class="flex items-center gap-4 border-b border-white/10 px-2 py-5 sm:px-4">
                    <span class="sahl-skeleton-shimmer h-12 w-12 rounded-2xl bg-light-surface-container-lowest/10"></span>
                    <span class="flex-1"><span class="sahl-skeleton-shimmer block h-3 w-3/5 rounded-full bg-light-surface-container-lowest/10"></span><span class="sahl-skeleton-shimmer mt-2 block h-2.5 w-2/5 rounded-full bg-light-surface-container-lowest/5"></span></span>
                  </div>
                }
              </div>
            } @else if (servicesState() === 'error') {
              <p class="self-center rounded-xl border border-white/15 bg-light-surface-container-lowest/10 px-4 py-3 font-body text-body-md text-white" role="status">{{ copy().servicesError }}</p>
            } @else if (services().length === 0) {
              <p class="self-center font-body text-body-md text-white/70">{{ copy().servicesEmpty }}</p>
            } @else {
              <div class="grid content-center sm:grid-cols-2">
                @for (service of services(); track service.name; let i = $index) {
                  <article class="sahl-service-row group flex items-center gap-4 border-b border-white/15 px-2 py-5 transition-colors hover:bg-light-surface-container-lowest/[.04] sm:px-4" [style.--service-index]="i">
                    <span class="flex h-12 w-12 items-center justify-center rounded-2xl bg-gradient-to-br from-white/20 to-white/5 text-[#48C6C8] ring-1 ring-white/15 transition-transform duration-300 group-hover:rotate-6 group-hover:scale-105">
                      <mat-icon class="text-[24px]">{{ service.icon }}</mat-icon>
                    </span>
                    <div class="min-w-0"><h3 class="font-title text-title-md text-white">{{ service.name }}</h3><p class="mt-0.5 font-label text-label-sm text-white/55">{{ service.category }}</p></div>
                    <span class="ms-auto font-mono text-label-sm text-white/35">0{{ i + 1 }}</span>
                  </article>
                }
              </div>
            }
          </div>
        </section>

        <section id="flow" class="sahl-flow-story relative overflow-hidden px-4 py-16 sm:px-8 lg:px-14 lg:py-24">
          <div class="sahl-reveal sahl-reveal--flow mx-auto grid max-w-7xl gap-10 lg:grid-cols-[.78fr_1.22fr] lg:items-center lg:gap-20">
            <div class="max-w-xl">
              <p class="sahl-section-index">{{ store.lang() === 'ar' ? '02 / حركة الأموال' : '02 / MONEY IN MOTION' }}</p>
              <h2 class="mt-4 font-headline text-4xl leading-[1.04] tracking-[-.05em] sm:text-6xl">{{ store.lang() === 'ar' ? 'من شخص لشخص، بخطوات مفهومة.' : 'A transfer, with every step in view.' }}</h2>
              <p class="mt-5 font-body text-body-lg leading-8 text-light-on-surface-variant">{{ store.lang() === 'ar' ? 'اختَر المستلم، راجع الرسوم والإجمالي، ثم تابع حالة التحويل من سجل معاملاتك.' : 'Choose a recipient, review the fee and total, then follow the transfer status in your transaction history.' }}</p>
              <a [routerLink]="signedIn() ? '/transfers' : '/sign-in'" class="mt-7 inline-flex items-center gap-2 font-label text-label-lg text-light-primary hover:gap-3 transition-all">{{ store.lang() === 'ar' ? 'اعرف المزيد عن التحويلات' : 'See how transfers work' }} <mat-icon class="text-[18px] rtl-flip">arrow_forward</mat-icon></a>
            </div>
            <div class="sahl-flow-visual relative min-h-[330px] sm:min-h-[390px]" role="img" [attr.aria-label]="store.lang() === 'ar' ? 'رسم توضيحي لخطوات التحويل: اختيار المستلم ومراجعة التحويل ثم تتبع الحالة' : 'Transfer journey: choose a recipient, review the transfer, and track its status'">
              <svg class="absolute inset-0 h-full w-full" viewBox="0 0 760 380" fill="none" aria-hidden="true">
                <defs><linearGradient id="sahl-transfer-line" x1="55" y1="320" x2="720" y2="60" gradientUnits="userSpaceOnUse"><stop stop-color="#2789D8" stop-opacity=".08"/><stop offset=".5" stop-color="#48C6C8"/><stop offset="1" stop-color="#2789D8" stop-opacity=".12"/></linearGradient><filter id="sahl-transfer-glow" x="0" y="0" width="760" height="380"><feGaussianBlur stdDeviation="8" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter></defs>
                <path class="sahl-transfer-rail" d="M32 270C132 270 114 116 256 116S389 275 494 275 583 112 728 112" stroke="url(#sahl-transfer-line)" stroke-width="2"/>
                <path class="sahl-transfer-pulse" d="M32 270C132 270 114 116 256 116S389 275 494 275 583 112 728 112" stroke="#48C6C8" stroke-width="3" filter="url(#sahl-transfer-glow)"/>
              </svg>
              <div class="sahl-flow-node sahl-flow-node-one"><span class="sahl-flow-node-icon"><mat-icon>person_search</mat-icon></span><b>01</b><strong>{{ store.lang() === 'ar' ? 'اختَر المستلم' : 'Choose recipient' }}</strong><small>{{ store.lang() === 'ar' ? 'رقم أو بريد مسجل' : 'Registered phone or email' }}</small></div>
              <div class="sahl-flow-node sahl-flow-node-two"><span class="sahl-flow-node-icon"><mat-icon>fact_check</mat-icon></span><b>02</b><strong>{{ store.lang() === 'ar' ? 'راجع التفاصيل' : 'Review details' }}</strong><small>{{ store.lang() === 'ar' ? 'المبلغ والرسوم قبل التأكيد' : 'Amount and fee before confirm' }}</small></div>
              <div class="sahl-flow-node sahl-flow-node-three"><span class="sahl-flow-node-icon"><mat-icon>manage_search</mat-icon></span><b>03</b><strong>{{ store.lang() === 'ar' ? 'تابع الحالة' : 'Track status' }}</strong><small>{{ store.lang() === 'ar' ? 'حالة ورقم مرجعي' : 'Status and reference' }}</small></div>
            </div>
          </div>
        </section>

        <section id="how" class="sahl-reveal sahl-reveal--how relative overflow-hidden px-4 py-16 sm:px-6 lg:py-24">
          <div class="mx-auto max-w-7xl lg:px-10">
            <div class="flex flex-col justify-between gap-4 sm:flex-row sm:items-end">
              <div><p class="font-label text-label-md uppercase tracking-[.16em] text-light-primary">{{ store.lang() === 'ar' ? 'خطوات واضحة' : 'A calmer way to pay' }}</p><h2 class="mt-2 max-w-xl font-headline text-3xl leading-tight tracking-[-.035em] sm:text-4xl">{{ copy().howTitle }}</h2></div>
              <p class="max-w-sm font-body text-body-md leading-6 text-light-on-surface-variant">{{ store.lang() === 'ar' ? 'من اختيار الخدمة إلى متابعة الحالة، كل خطوة تبقى واضحة.' : 'From choosing a service to tracking its status, each step stays clear.' }}</p>
            </div>
            <ol class="sahl-payment-path relative mt-10 grid gap-7 sm:grid-cols-2 lg:grid-cols-4 lg:gap-4">
              @for (step of copy().steps; track step.title; let i = $index) {
                <li class="sahl-path-step relative z-10 flex gap-4 lg:flex-col lg:gap-5" [style.--step-index]="i">
                  <span class="sahl-path-node relative flex h-12 w-12 shrink-0 items-center justify-center rounded-full border-[5px] border-light-background bg-light-surface-container-lowest font-mono text-label-sm font-semibold text-light-primary shadow-[0_0_0_1px_rgba(21,94,239,.2),0_8px_20px_-14px_rgba(21,94,239,.8)]">0{{ i + 1 }}</span>
                  <div class="pt-1 lg:max-w-[240px]"><h3 class="font-title text-title-lg">{{ step.title }}</h3><p class="mt-1 font-body text-body-md leading-6 text-light-on-surface-variant">{{ step.body }}</p></div>
                </li>
              }
            </ol>
          </div>
        </section>

        <section id="about" class="sahl-about-editorial relative overflow-hidden px-4 py-16 sm:px-8 lg:px-14 lg:py-24">
          <div class="sahl-about-orbit" aria-hidden="true"></div>
          <div class="sahl-reveal sahl-reveal--about relative mx-auto grid max-w-7xl gap-8 lg:grid-cols-[.65fr_1.35fr] lg:items-start lg:gap-20">
            <p class="sahl-section-index">{{ store.lang() === 'ar' ? '03 / عن سهل' : '03 / ABOUT SAHL' }}</p>
            <div class="max-w-4xl">
              <h2 class="font-headline text-4xl leading-[1.04] tracking-[-.05em] sm:text-6xl">{{ copy().aboutTitle }}<span class="sahl-editorial-period">.</span> {{ store.lang() === 'ar' ? 'للفواتير والمحفظة والتحويلات اليومية.' : 'For the everyday movement of money.' }}</h2>
              <div class="mt-7 grid gap-8 border-t border-light-outline-variant/60 pt-6 sm:grid-cols-[1fr_auto] sm:items-end">
                <p class="max-w-2xl font-body text-body-lg leading-8 text-light-on-surface-variant">{{ copy().aboutBody }}</p>
                <div id="support" class="max-w-xs">
                  <h3 class="font-title text-title-md">{{ copy().supportTitle }}</h3>
                  <p class="mt-1 font-body text-body-md leading-6 text-light-on-surface-variant">{{ copy().supportBody }}</p>
                  <a routerLink="/sign-in" class="mt-3 inline-flex items-center gap-2 font-label text-label-md text-light-primary hover:gap-3 transition-all">{{ copy().supportAction }} <mat-icon class="text-[18px] rtl-flip">arrow_forward</mat-icon></a>
                </div>
              </div>
            </div>
          </div>
        </section>

        <section id="security" class="sahl-security-story relative overflow-hidden px-4 py-16 sm:px-8 lg:px-14 lg:py-24">
          <div class="sahl-reveal sahl-reveal--security mx-auto grid max-w-7xl items-center gap-12 lg:grid-cols-[.9fr_1.1fr] lg:gap-20">
            <div class="sahl-security-visual relative mx-auto flex min-h-[300px] w-full max-w-[500px] items-center justify-center" role="img" [attr.aria-label]="store.lang() === 'ar' ? 'تصوير رمزي لمراجعة خطوات الدفع وحماية الوصول للحساب' : 'Illustration of sign-in protection and payment review'">
              <div class="sahl-security-orbit sahl-security-orbit-one"></div><div class="sahl-security-orbit sahl-security-orbit-two"></div>
              <svg class="sahl-shield-svg relative z-10" viewBox="0 0 220 250" fill="none" aria-hidden="true"><path d="M110 10 196 43v63c0 60-35 104-86 133-51-29-86-73-86-133V43l86-33Z" fill="url(#sahl-shield-fill)" stroke="url(#sahl-shield-stroke)" stroke-width="2"/><path d="m76 124 23 23 48-53" stroke="#DDF5F3" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/><defs><linearGradient id="sahl-shield-fill" x1="35" y1="20" x2="185" y2="230"><stop stop-color="#48C6C8" stop-opacity=".28"/><stop offset="1" stop-color="#172D46" stop-opacity=".78"/></linearGradient><linearGradient id="sahl-shield-stroke" x1="25" y1="30" x2="194" y2="215"><stop stop-color="#48C6C8"/><stop offset="1" stop-color="#2789D8"/></linearGradient></defs></svg>
              <span class="sahl-shield-label sahl-shield-label-top">{{ store.lang() === 'ar' ? 'مراجعة قبل الدفع' : 'REVIEW BEFORE PAY' }}</span><span class="sahl-shield-label sahl-shield-label-bottom">{{ store.lang() === 'ar' ? 'تتبّع بعد التأكيد' : 'TRACK AFTER CONFIRM' }}</span>
            </div>
            <div class="max-w-xl">
              <p class="sahl-section-index">{{ store.lang() === 'ar' ? '04 / الثقة بالتفاصيل' : '04 / CONFIDENCE IN THE DETAILS' }}</p>
              <h2 class="mt-4 font-headline text-4xl leading-[1.04] tracking-[-.05em] sm:text-6xl">{{ copy().trustTitle }}</h2>
              <p class="mt-5 font-body text-body-lg leading-8 text-light-on-surface-variant">{{ copy().trustBody }}</p>
              <div class="mt-8 divide-y divide-light-outline-variant/60 border-y border-light-outline-variant/60">
                @for (item of copy().trustItems.slice(0, 3); track item.title; let i = $index) {
                  <article class="flex gap-4 py-4"><span class="font-mono text-label-sm text-light-primary">0{{ i + 1 }}</span><div><h3 class="font-title text-title-md">{{ item.title }}</h3><p class="mt-1 font-body text-body-md leading-6 text-light-on-surface-variant">{{ item.body }}</p></div></article>
                }
              </div>
            </div>
          </div>
        </section>

        <section class="sahl-final-cta relative overflow-hidden px-4 py-20 sm:px-8 sm:py-28 lg:px-14">
          <div class="sahl-reveal sahl-reveal--cta sahl-footer-cta relative mx-auto flex max-w-7xl flex-col items-start justify-between gap-8 overflow-hidden px-2 py-5 text-white sm:gap-10 lg:flex-row lg:items-center">
            <div class="max-w-xl">
              <h2 class="font-headline text-3xl sm:text-4xl">{{ copy().ctaTitle }}</h2>
              <p class="mt-2 font-body text-body-lg opacity-80">{{ copy().ctaBody }}</p>
            </div>
            <div class="flex flex-wrap gap-3">
              @if (signedIn()) {
                <a routerLink="/overview" class="inline-flex min-h-12 items-center rounded-md bg-light-secondary-container px-5 font-label text-label-lg text-light-on-secondary-container">{{ copy().openApp }}</a>
              } @else {
                <a routerLink="/sign-in" [queryParams]="{ mode: 'signup' }" class="inline-flex min-h-12 items-center rounded-md bg-light-secondary-container px-5 font-label text-label-lg text-light-on-secondary-container">{{ copy().createAccount }}</a>
                <a routerLink="/sign-in" class="inline-flex min-h-12 items-center rounded-md border border-white/30 px-5 font-label text-label-lg">{{ copy().signIn }}</a>
              }
            </div>
          </div>
        </section>
      </main>

      <footer class="sahl-reveal sahl-reveal--footer border-t border-light-outline-variant">
        <div class="mx-auto flex max-w-6xl flex-col gap-6 px-4 py-10 sm:px-6 md:flex-row md:items-start md:justify-between">
          <div class="max-w-sm">
            <div class="flex items-center gap-2">
              <app-brand-mark [size]="30" />
              <span class="font-headline text-title-lg text-light-primary">{{ store.t().brand }}</span>
            </div>
            <p class="mt-3 font-body text-body-md text-light-on-surface-variant">{{ copy().footerBlurb }}</p>
          </div>
          <nav class="flex flex-col gap-2 font-label text-label-md" [attr.aria-label]="copy().navHome">
            @for (link of links; track link.href) {
              <a [href]="link.href" class="text-light-on-surface-variant hover:text-light-on-surface">{{ link.label() }}</a>
            }
          </nav>
        </div>
        <p class="border-t border-light-outline-variant px-4 py-4 text-center font-label text-label-sm text-light-on-surface-variant">
          © {{ year }} {{ copy().copyright }}
        </p>
      </footer>
    </div>
  `,
})
export class LandingPage implements OnDestroy {
  readonly store = inject(SahlStore);
  private readonly api = inject(PayLinkApi);
  private readonly session = inject(AuthSession);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly menuOpen = signal(false);
  readonly services = signal<ServiceCard[]>([]);
  readonly servicesState = signal<'loading' | 'ready' | 'error'>('loading');
  readonly signedIn = computed(() => !!this.session.accessToken());
  readonly copy = computed(() => LANDING_COPY[this.store.lang()]);
  readonly year = new Date().getFullYear();
  private scrollObserver: IntersectionObserver | null = null;
  private scrollMotionStarted = false;
  private readonly beginScrollMotion = () => {
    if (this.scrollMotionStarted || !this.browser || window.scrollY < 24 || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    const page = document.querySelector<HTMLElement>('.sahl-page');
    if (!page || !('IntersectionObserver' in window)) return;
    this.scrollMotionStarted = true;
    page.classList.add('sahl-motion-ready');
    this.scrollObserver = new IntersectionObserver((entries, observer) => {
      for (const entry of entries) {
        if (!entry.isIntersecting) continue;
        entry.target.classList.add('is-visible');
        observer.unobserve(entry.target);
      }
    }, { threshold: 0.12, rootMargin: '0px 0px -10% 0px' });
    page.querySelectorAll<HTMLElement>('.sahl-reveal').forEach((section) => this.scrollObserver?.observe(section));
    window.removeEventListener('scroll', this.beginScrollMotion);
  };

  readonly links = [
    { href: '#home', label: () => this.copy().navHome },
    { href: '#features', label: () => this.copy().navFeatures },
    { href: '#how', label: () => this.copy().navHow },
    { href: '#about', label: () => this.copy().navAbout },
    { href: '#support', label: () => this.copy().navSupport },
  ];

  constructor() {
    if (!this.browser) return;
    window.addEventListener('scroll', this.beginScrollMotion, { passive: true });
    this.api.billers().subscribe({
      next: (billers) => {
        const cards: ServiceCard[] = [];
        for (const biller of billers) {
          for (const service of biller.services.filter((item) => item.isActive)) {
            cards.push({
              name: service.name || biller.name,
              category: service.category || biller.name,
              icon: iconFor(service.category),
            });
          }
        }
        this.services.set(cards.slice(0, 8));
        this.servicesState.set('ready');
      },
      error: () => this.servicesState.set('error'),
    });
  }

  ngOnDestroy(): void {
    if (!this.browser) return;
    window.removeEventListener('scroll', this.beginScrollMotion);
    this.scrollObserver?.disconnect();
  }
}

function iconFor(category: string): string {
  const value = category.toLowerCase();
  if (value.includes('electric') || value.includes('كهرب')) return 'bolt';
  if (value.includes('water') || value.includes('مياه')) return 'water_drop';
  if (value.includes('mobile') || value.includes('موبايل')) return 'smartphone';
  if (value.includes('internet') || value.includes('نت') || value.includes('إنترنت')) return 'wifi';
  return 'receipt_long';
}
