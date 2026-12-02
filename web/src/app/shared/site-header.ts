import { ViewportScroller } from '@angular/common';
import { afterNextRender, Component, DestroyRef, ElementRef, inject, signal } from '@angular/core';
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
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const scroller = inject(ViewportScroller);
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const root = host.ownerDocument.documentElement;
      const observer = new ResizeObserver(() => {
        root.style.setProperty('--site-header-height', host.offsetHeight + 'px');
      });
      observer.observe(host);
      scroller.setOffset(() => [0, host.offsetHeight]);
      destroyRef.onDestroy(() => {
        observer.disconnect();
        root.style.removeProperty('--site-header-height');
      });
    });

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
