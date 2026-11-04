import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ReturnStatus } from '@core/api/api.types';

/** The one place a return's status is shown. Colours come from the design tokens only. */
@Component({
  selector: 'app-status-chip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="chip" [class]="tone()">{{ status() }}</span>`,
  styles: `
    .chip {
      display: inline-block;
      padding: 2px 10px;
      border-radius: 999px;
      font-size: 0.8rem;
      font-weight: 600;
    }
    .draft {
      background: var(--color-chip-draft-bg);
      color: var(--color-chip-draft-text);
    }
    .ready {
      background: var(--color-chip-ready-bg);
      color: var(--color-chip-ready-text);
    }
    .printed {
      background: var(--color-chip-printed-bg);
      color: var(--color-chip-printed-text);
    }
  `,
})
export class StatusChip {
  readonly status = input.required<ReturnStatus>();
  protected readonly tone = computed(() => `chip ${this.status().toLowerCase()}`);
}
