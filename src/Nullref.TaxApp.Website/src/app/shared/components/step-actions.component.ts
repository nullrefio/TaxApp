import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-step-actions',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="actions">
      @if (back(); as link) {
        <a [routerLink]="link">Back</a>
      } @else {
        <span></span>
      }
      <button class="primary" type="button" [disabled]="disabled()" (click)="next.emit()">
        {{ label() }}
      </button>
    </div>
  `,
})
export class StepActions {
  readonly back = input<string[] | null>(null);
  readonly label = input('Next');
  readonly disabled = input(false);
  readonly next = output();
}
