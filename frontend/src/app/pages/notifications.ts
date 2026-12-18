import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { SahlStore } from '../core/sahl-store';
import { SahlShell } from '../layout/shell';

@Component({
  selector: 'app-notifications',
  imports: [SahlShell, RouterLink, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-shell [pageTitle]="store.t().notificationsTitle">
      <main class="w-full max-w-[900px] mx-auto p-gutter-md md:p-gutter-lg flex flex-col gap-gutter-md">
        <div class="flex flex-wrap items-center justify-between gap-3">
          <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().notifSub }}</p>
          <div class="flex gap-2">
            <button
              type="button"
              (click)="store.markAllNotificationsRead()"
              class="min-h-[40px] px-4 rounded-md bg-light-primary text-light-on-primary font-label text-label-md hover:bg-light-primary-container whitespace-nowrap transition-colors"
            >
              {{ store.t().markAllRead }}
            </button>
          </div>
        </div>

        @if (store.notifications().length > 0) {
          <section class="flex flex-col gap-3">
            @for (n of store.notifications(); track n.id) {
              <div
                class="rounded-xl border p-gutter-md flex flex-col sm:flex-row sm:items-center justify-between gap-3 transition-colors"
                [class.bg-light-primary-tint/35]="n.unread"
                [class.border-light-primary]="n.unread"
                [class.bg-light-surface-container-lowest]="!n.unread"
                [class.border-light-outline-variant]="!n.unread"
              >
                <a [routerLink]="n.route" class="flex-1 flex flex-col gap-1">
                  <div class="flex items-center gap-2">
                    @if (n.unread) {
                      <span class="font-label text-label-sm text-light-secondary">Unread ·</span>
                    }
                    <h2 class="font-title text-title-md text-light-on-surface">{{ n.title }}</h2>
                  </div>
                  <p class="font-body text-body-md text-light-on-surface-variant text-pretty">{{ n.desc }}</p>
                  <span class="font-label text-label-sm text-light-on-surface-variant">{{ n.time }}</span>
                </a>
                @if (n.unread) {
                  <button
                    type="button"
                    (click)="store.markNotificationRead(n.id)"
                    class="self-start sm:self-center min-h-[36px] px-3 rounded-md border border-light-outline-variant bg-light-surface-container-lowest font-label text-label-sm hover:bg-light-surface-container-low whitespace-nowrap"
                  >
                    {{ store.t().markRead }}
                  </button>
                } @else {
                  <span class="font-label text-label-sm text-light-on-surface-variant">{{ store.t().readLabel }}</span>
                }
              </div>
            }
          </section>
        } @else {
          <section
            class="rounded-xl bg-light-surface-container-lowest border border-light-outline-variant p-gutter-xl text-center flex flex-col items-center gap-2"
          >
            <mat-icon class="text-[36px] text-light-outline">notifications_off</mat-icon>
            <h2 class="font-headline text-headline-md">{{ store.t().caughtUpTitle }}</h2>
            <p class="font-body text-body-md text-light-on-surface-variant">{{ store.t().caughtUpSub }}</p>
          </section>
        }
      </main>
    </app-shell>
  `,
})
export class NotificationsPage {
  readonly store = inject(SahlStore);
}
