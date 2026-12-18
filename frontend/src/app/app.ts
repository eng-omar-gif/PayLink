import {ChangeDetectionStrategy, Component, HostListener, inject} from '@angular/core';
import {RouterOutlet} from '@angular/router';
import {SahlStore} from './core/sahl-store';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly store = inject(SahlStore);

  @HostListener('window:focus')
  refreshCustomerWallet(): void {
    this.store.refreshWallet();
  }
}
