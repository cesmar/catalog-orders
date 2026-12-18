import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/** Message shown instead of a table with no rows. */
@Component({
  selector: 'app-empty-state',
  imports: [MatIconModule],
  template: `
    <mat-icon aria-hidden="true">{{ icon() }}</mat-icon>
    <p>{{ message() }}</p>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 8px;
      padding: 48px 16px;
      color: var(--mat-sys-on-surface-variant);
    }
    mat-icon {
      font-size: 40px;
      width: 40px;
      height: 40px;
    }
    p {
      margin: 0;
    }
  `,
})
export class EmptyStateComponent {
  readonly message = input.required<string>();
  readonly icon = input('search_off');
}
