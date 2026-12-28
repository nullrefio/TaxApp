import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** A plain question with two big buttons. Nothing is highlighted until it has an answer. */
@Component({
  selector: 'app-yes-no',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .q {
      font-size: 1.3rem;
      font-weight: 700;
      margin: 0 0 4px;
    }
    .help {
      margin: 0 0 8px;
      color: var(--color-text-muted);
    }
    .row {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 12px;
      margin: 8px 0 16px;
    }
    .row button {
      min-height: 56px;
      font-size: 1.1rem;
    }
  `,
  template: `
    <p class="q" [id]="id()">{{ question() }}</p>
    @if (help()) {
      <p class="help">{{ help() }}</p>
    }
    <div class="row" role="group" [attr.aria-labelledby]="id()">
      <button type="button" [class.primary]="value() === false" (click)="answer.emit(false)">No</button>
      <button type="button" [class.primary]="value() === true" (click)="answer.emit(true)">Yes</button>
    </div>
  `,
})
export class YesNo {
  readonly id = input.required<string>();
  readonly question = input.required<string>();
  readonly help = input('');
  readonly value = input<boolean | null>(null);
  readonly answer = output<boolean>();
}
