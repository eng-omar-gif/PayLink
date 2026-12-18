import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-brand-mark',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 36 36" fill="none" aria-hidden="true">
      <rect width="36" height="36" rx="11" fill="#155EEF"></rect>
      <path d="M8 20.2c0-4.2 3.4-7.6 7.6-7.6H27c0 4.2-3.4 7.6-7.6 7.6H8Z" fill="#48C6C8"></path>
      <path d="M11 24.6c0-2.4 1.9-4.3 4.3-4.3h10.2c0 2.4-1.9 4.3-4.3 4.3H11Z" fill="#FFFFFF"></path>
    </svg>
  `,
})
export class BrandMark {
  readonly size = input(36);
}
