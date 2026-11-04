import {
  ChangeDetectionStrategy,
  Component,
  OnDestroy,
  computed,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { usStates } from '@shared/utilities/states';

const ssnPattern = /^\d{3}-?\d{2}-?\d{4}$/;
const optionalSsn = Validators.pattern(ssnPattern);

@Component({
  selector: 'app-print-step',
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="form" (ngSubmit)="generate()">
      <section class="card">
        <h2>Mailing address</h2>
        <div class="field">
          <label for="street">Street address</label
          ><input id="street" autocomplete="address-line1" formControlName="addressLine1" />
        </div>
        <div class="field">
          <label for="apt">Apartment, suite (optional)</label
          ><input id="apt" autocomplete="address-line2" formControlName="addressLine2" />
        </div>
        <div class="row">
          <div class="field">
            <label for="city">City</label
            ><input id="city" autocomplete="address-level2" formControlName="city" />
          </div>
          <div class="field">
            <label for="state">State</label>
            <select id="state" formControlName="state">
              <option value="" disabled>Choose a state</option>
              @for (state of states; track state.code) {
                <option [value]="state.code">{{ state.name }}</option>
              }
            </select>
          </div>
          <div class="field">
            <label for="zip">ZIP code</label
            ><input id="zip" autocomplete="postal-code" formControlName="postalCode" />
          </div>
        </div>
      </section>

      <section class="card" formGroupName="ssns">
        <h2>Social Security numbers</h2>
        <p class="muted">
          They are encrypted when saved and used only to fill in your forms. They are never shown
          again; the page shows the last 4 digits.
        </p>
        @for (filer of filers(); track filer.filerId) {
          <div class="field">
            <label [for]="'ssn' + filer.filerId">{{ filer.firstName }} {{ filer.lastName }}</label>
            <input
              [id]="'ssn' + filer.filerId"
              type="password"
              inputmode="numeric"
              autocomplete="off"
              [formControlName]="filer.filerId"
              [placeholder]="
                filer.ssnLast4
                  ? 'Saved, ending ' + filer.ssnLast4 + '. Type to replace.'
                  : '123-45-6789'
              "
            />
            @if (form.controls.ssns.controls[filer.filerId].invalid) {
              <span class="error">Enter 9 digits.</span>
            }
          </div>
        }
        @for (dependent of dependents(); track dependent.dependentId) {
          <div class="field">
            <label [for]="'ssn' + dependent.dependentId"
              >{{ dependent.firstName }} {{ dependent.lastName }} (dependent)</label
            >
            <input
              [id]="'ssn' + dependent.dependentId"
              type="password"
              inputmode="numeric"
              autocomplete="off"
              [formControlName]="dependent.dependentId"
              [placeholder]="
                dependent.ssnLast4
                  ? 'Saved, ending ' + dependent.ssnLast4 + '. Type to replace.'
                  : '123-45-6789'
              "
            />
            @if (form.controls.ssns.controls[dependent.dependentId].invalid) {
              <span class="error">Enter 9 digits.</span>
            }
          </div>
        }
      </section>

      <section class="card" formGroupName="deposit">
        <h2>Direct deposit</h2>
        <p class="muted">
          The IRS began phasing out paper refund checks for individuals on September 30, 2025,
          so direct deposit is the way to get a refund. You can still file without it.
        </p>
        <p class="muted">
          If your return claims the Earned Income Credit or the Additional Child Tax Credit, the IRS
          cannot issue the refund before mid-February, even if you file earlier.
        </p>
        @if (store.taxReturn()?.hasDirectDeposit) {
          <p>
            Direct deposit details are saved. Type new numbers to replace them, or
            <button type="button" (click)="clearDeposit.set(true)" [disabled]="clearDeposit()">
              remove them</button
            >.
          </p>
        }
        <div class="row">
          <div class="field">
            <label for="routing">Routing number</label
            ><input
              id="routing"
              type="password"
              inputmode="numeric"
              autocomplete="off"
              formControlName="routing"
            />
          </div>
          <div class="field">
            <label for="account">Account number</label
            ><input
              id="account"
              type="password"
              inputmode="numeric"
              autocomplete="off"
              formControlName="account"
            />
          </div>
        </div>
      </section>

      @if (store.problem()) {
        <div class="banner error" role="alert">
          The packet could not be built. See the message above.
        </div>
      }

      <div class="actions">
        <a routerLink="../review">Back</a>
        <button class="primary" type="submit" [disabled]="form.invalid || store.saving()">
          Create my PDF
        </button>
      </div>
    </form>

    @if (downloadUrl(); as url) {
      <section class="card">
        <h2>Your packet is ready</h2>
        <p>
          It opened in a new tab. You can also
          <a [href]="url" download="tax-return-packet.pdf">download it</a>.
        </p>
      </section>
    }

    <section class="card">
      <h2>Before you mail it</h2>
      <ol>
        <li>Print the whole packet. The last page lists where to mail it for your state.</li>
        <li>
          Sign and date the return in ink. If you are filing jointly, both of you sign and date.
        </li>
        <li>Attach W-2 Copy B to the front of the return, and attach any schedules.</li>
        <li>
          If you owe, pay through
          <a href="https://www.irs.gov/payments/direct-pay" target="_blank" rel="noopener"
            >IRS Direct Pay</a
          >, or enclose a check or money order with Form 1040-V.
        </li>
        <li>Mail it by April 15, {{ (store.taxReturn()?.taxYear ?? 0) + 1 }}.</li>
      </ol>
    </section>
  `,
})
export class PrintStep implements OnDestroy {
  protected readonly store = inject(ReturnDraftStore);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly states = usStates;
  protected readonly downloadUrl = signal<string | null>(null);
  protected readonly clearDeposit = signal(false);

  protected readonly filers = computed(() => this.store.taxReturn()?.filers ?? []);
  protected readonly dependents = computed(() => this.store.taxReturn()?.dependents ?? []);

  protected readonly form = this.buildForm();

  private buildForm() {
    const taxReturn = this.store.taxReturn()!;
    const ssns: Record<string, FormControl<string>> = {};
    for (const f of taxReturn.filers) ssns[f.filerId] = this.fb.control('', optionalSsn);
    for (const d of taxReturn.dependents) ssns[d.dependentId] = this.fb.control('', optionalSsn);

    return this.fb.group({
      addressLine1: [taxReturn.addressLine1 ?? '', Validators.required],
      addressLine2: [taxReturn.addressLine2 ?? ''],
      city: [taxReturn.city ?? '', Validators.required],
      state: [taxReturn.state === 'Unknown' ? '' : taxReturn.state, Validators.required],
      postalCode: [
        taxReturn.postalCode ?? '',
        [Validators.required, Validators.pattern(/^\d{5}(-\d{4})?$/)],
      ],
      ssns: this.fb.group(ssns),
      deposit: this.fb.group({
        routing: ['', Validators.pattern(/^\d{9}$/)],
        account: ['', Validators.pattern(/^\d{4,17}$/)],
      }),
    });
  }

  protected async generate(): Promise<void> {
    if (this.form.invalid) return;
    const value = this.form.getRawValue();
    const taxReturn = this.store.taxReturn()!;

    const filerSsns: Record<string, string> = {};
    const dependentSsns: Record<string, string> = {};
    for (const f of taxReturn.filers)
      if (value.ssns[f.filerId]) filerSsns[f.filerId] = value.ssns[f.filerId].replace(/\D/g, '');
    for (const d of taxReturn.dependents)
      if (value.ssns[d.dependentId])
        dependentSsns[d.dependentId] = value.ssns[d.dependentId].replace(/\D/g, '');

    const saved =
      (await this.store.savePrintDetails({
        addressLine1: value.addressLine1,
        addressLine2: value.addressLine2,
        city: value.city,
        state: value.state,
        postalCode: value.postalCode,
        routingNumber: value.deposit.routing,
        accountNumber: value.deposit.account,
        clearBankInfo: this.clearDeposit() && !value.deposit.routing,
      })) && (await this.store.saveSsns(filerSsns, dependentSsns));
    if (!saved) return;

    // The numbers are saved; clear them from the page so they are not left in the DOM.
    this.form.controls.ssns.reset();
    this.form.controls.deposit.reset();
    this.clearDeposit.set(false);

    const blob = await this.store.buildPacket();
    if (!blob) return;

    const previous = this.downloadUrl();
    if (previous) URL.revokeObjectURL(previous);
    const url = URL.createObjectURL(blob);
    this.downloadUrl.set(url);
    window.open(url, '_blank', 'noopener');
  }

  ngOnDestroy(): void {
    const url = this.downloadUrl();
    if (url) URL.revokeObjectURL(url);
  }
}
