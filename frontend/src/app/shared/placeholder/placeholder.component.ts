import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

/** Stands in for a screen that is built in a later section. It is replaced there. */
@Component({
  selector: 'app-placeholder',
  template: `
    <h1>{{ title }}</h1>
    <p>Esta pantalla se construye en una sección siguiente.</p>
  `,
})
export class PlaceholderComponent {
  protected readonly title = inject(ActivatedRoute).snapshot.title ?? '';
}
