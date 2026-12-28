import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** A simple picture of a W-2 with the boxes to look at highlighted. Not the real form: it only shows where to look. */
@Component({
  selector: 'app-w2-diagram',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[style.order]': 'after() ? 2 : 0', style: 'display: block' },
  template: `
    <figure class="w2" aria-label="Where to look on your Form W-2">
      <div class="left" aria-hidden="true">
        @for (cell of left; track cell.id) {
          <div class="cell" [class.on]="highlight().includes(cell.id)">
            <b>{{ cell.id }}</b> {{ cell.text }}
          </div>
        }
      </div>
      <div class="right" aria-hidden="true">
        @for (cell of right; track cell.id) {
          <div class="cell" [class.on]="highlight().includes(cell.id)">
            <b>{{ cell.id }}</b> {{ cell.text }}
          </div>
        }
      </div>
    </figure>
  `,
  styles: `
    .w2 {
      display: grid;
      grid-template-columns: 1fr 1.4fr;
      gap: 6px;
      margin: 0 0 16px;
      padding: 8px;
      border: 1px solid var(--color-border);
      border-radius: var(--radius);
      background: var(--color-surface-alt);
      font-size: 0.78rem;
    }
    .left,
    .right {
      display: grid;
      gap: 6px;
      align-content: start;
    }
    .right {
      grid-template-columns: 1fr 1fr;
    }
    .cell {
      padding: 6px 8px;
      border: 1px solid var(--color-border);
      border-radius: 6px;
      background: var(--color-surface);
      color: var(--color-text-muted);
    }
    .cell.on {
      border-color: var(--color-primary);
      background: var(--color-primary);
      color: var(--color-primary-contrast);
      font-weight: 600;
    }
  `,
})
export class W2Diagram {
  /** Box labels to highlight, such as ['1'] or ['3', '4', '5', '6']. */
  readonly highlight = input<string[]>([]);
  /** In a flex column, show the picture after the input boxes. */
  readonly after = input(false);

  protected readonly left = [
    { id: 'a', text: 'Your SSN' },
    { id: 'b', text: 'Employer ID' },
    { id: 'c', text: 'Employer name' },
    { id: 'e', text: 'Your name' },
  ];
  protected readonly right = [
    { id: '1', text: 'Wages' },
    { id: '2', text: 'Tax withheld' },
    { id: '3', text: 'Soc. Sec. wages' },
    { id: '4', text: 'Soc. Sec. tax' },
    { id: '5', text: 'Medicare wages' },
    { id: '6', text: 'Medicare tax' },
    { id: '7', text: 'Soc. Sec. tips' },
    { id: '8', text: 'Allocated tips' },
    { id: '10', text: 'Dependent care' },
    { id: '13', text: 'Check boxes' },
    { id: '12', text: 'Codes (letters)' },
    { id: '14', text: 'Other' },
  ];
}
