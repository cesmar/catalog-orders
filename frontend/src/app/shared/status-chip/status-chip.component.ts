import { Component, input } from '@angular/core';

export type ChipTone = 'success' | 'neutral' | 'warn';

/** Small label for a state: Activa, Inactiva, Registrada, Anulada. */
@Component({
  selector: 'app-status-chip',
  template: `<span class="chip" [class]="tone()">{{ label() }}</span>`,
  styles: `
    .chip {
      display: inline-block;
      padding: 2px 10px;
      border-radius: 12px;
      font: var(--mat-sys-label-medium);
      white-space: nowrap;
    }
    .success {
      background: #e1f3e5;
      color: #1b5e2f;
    }
    .neutral {
      background: var(--mat-sys-surface-container-highest);
      color: var(--mat-sys-on-surface-variant);
    }
    .warn {
      background: var(--mat-sys-error-container);
      color: var(--mat-sys-on-error-container);
    }
  `,
})
export class StatusChipComponent {
  readonly label = input.required<string>();
  readonly tone = input<ChipTone>('neutral');
}
