import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  IsActiveMatchOptions,
  NavigationEnd,
  NavigationSkipped,
  Router,
  RouterLink,
  RouterLinkActive,
} from '@angular/router';

@Component({
  selector: 'app-site-header',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './site-header.html',
  styleUrl: './site-header.css',
})
export class SiteHeader {
  readonly menuOpen = signal(false);
  readonly exactPath: Partial<IsActiveMatchOptions> = { paths: 'exact', queryParams: 'ignored' };

  constructor() {
    inject(Router)
      .events.pipe(takeUntilDestroyed())
      .subscribe((event) => {
        if (event instanceof NavigationEnd || event instanceof NavigationSkipped)
          this.menuOpen.set(false);
      });
  }

  closeOnEscape(toggle: HTMLButtonElement) {
    if (this.menuOpen()) {
      this.menuOpen.set(false);
      toggle.focus();
    }
  }
}
