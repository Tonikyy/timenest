import { afterNextRender, Component, ElementRef, inject, Injector } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { SiteHeader } from './shared/site-header';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, SiteHeader],
  template: `
    <a class="skip-link" href="#page-content" (click)="skipToContent($event)">Siirry sisältöön</a>
    <app-site-header />
    <router-outlet (activate)="pageActivated()" />
  `,
})
export class App {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  pageActivated() {
    // Component activation excludes query-only changes such as clearing an email token.
    afterNextRender(() => this.focusHeading(), { injector: this.injector });
  }

  skipToContent(event: Event) {
    event.preventDefault();
    this.focusHeading();
  }

  private focusHeading() {
    const main = this.element.nativeElement.querySelector('main');
    const heading = main?.querySelector('h1');
    if (!main || !heading) return;
    main.id = 'page-content';
    heading.tabIndex = -1;
    heading.focus();
  }
}
