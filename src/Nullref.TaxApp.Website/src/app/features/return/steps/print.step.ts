import {
  ChangeDetectionStrategy,
  Component,
  OnDestroy,
  computed,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators, ValidatorFn } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { YesNo } from '@shared/components/yes-no.component';
import { usStates } from '@shared/utilities/states';

const ssnPattern = /^\d{3}-?\d{2}-?\d{4}$/;
/** A number may be left empty only when one is already saved; otherwise the PDF could not be made at the end. */
const neededUnless =
  (saved: () => boolean, pattern: RegExp): ValidatorFn =>
  (control) => {
    if (!control.value) return saved() ? null : { required: true };
    return pattern.test(control.value) ? null : { pattern: true };
  };

@Component({
  selector: 'app-print-step',
  imports: [ReactiveFormsModule, RouterLink, YesNo],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="form" (ngSubmit)="generate()">
      <p class="count">Part {{ step() + 1 }} of 4</p>
      @switch (step()) {
        @case (0) {
          <section class="card">
            <h2>Where do you live?</h2>
            <p class="muted">The IRS writes to this address.</p>
            <div class="field">
              <label for="street">Street</label
              ><input id="street" autocomplete="address-line1" formControlName="addressLine1" />
            </div>
            <div class="field">
              <label for="apt">Apartment (if any)</label
              ><input id="apt" autocomplete="address-line2" formControlName="addressLine2" />
            </div>
            <div class="field">
              <label for="city">City</label
              ><input id="city" autocomplete="address-level2" formControlName="city" />
            </div>
            <div class="field">
              <label for="state">State</label>
              <select id="state" formControlName="state">
                <option value="" disabled>Pick your state</option>
                @for (state of states; track state.code) {
                  <option [value]="state.code">{{ state.name }}</option>
                }
              </select>
            </div>
            <div class="field">
              <label for="zip">ZIP code</label
              ><input id="zip" inputmode="numeric" autocomplete="postal-code" formControlName="postalCode" />
              @if (form.controls.postalCode.invalid && form.controls.postalCode.dirty) {
                <span class="error">Type 5 numbers.</span>
              }
            </div>
            <div class="actions">
              <a routerLink="../review">Back</a>
              <button class="primary" type="button" [disabled]="!addressOk()" (click)="go(1)">Next</button>
            </div>
          </section>
        }
        @case (1) {
          <section class="card" formGroupName="ssns">
            <h2>Social Security numbers</h2>
            <p class="muted">We keep these locked. We only use them to fill in your forms.</p>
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
                    filer.ssnLast4 ? 'Saved, ending ' + filer.ssnLast4 + '. Type to change.' : '123-45-6789'
                  "
                />
                @if (form.controls.ssns.controls[filer.filerId].invalid) {
                  <span class="hint">Type all 9 numbers. We need it to make your forms.</span>
                }
              </div>
            }
            @for (dependent of dependents(); track dependent.dependentId) {
              <div class="field">
                <label [for]="'ssn' + dependent.dependentId"
                  >{{ dependent.firstName }} {{ dependent.lastName }} (child or relative)</label
                >
                <input
                  [id]="'ssn' + dependent.dependentId"
                  type="password"
                  inputmode="numeric"
                  autocomplete="off"
                  [formControlName]="dependent.dependentId"
                  [placeholder]="
                    dependent.ssnLast4
                      ? 'Saved, ending ' + dependent.ssnLast4 + '. Type to change.'
                      : '123-45-6789'
                  "
                />
                @if (form.controls.ssns.controls[dependent.dependentId].invalid) {
                  <span class="hint">Type all 9 numbers. We need it to make your forms.</span>
                }
              </div>
            }
            <div class="actions">
              <button type="button" (click)="go(0)">Back</button>
              <button class="primary" type="button" [disabled]="form.controls.ssns.invalid" (click)="go(2)">
                Next
              </button>
            </div>
          </section>
        }
        @case (2) {
          <section class="card" formGroupName="deposit">
            <h2>Get your refund in your bank?</h2>
            <p class="muted">The IRS is stopping paper checks. Your bank is the fast way to get your money.</p>
            <app-yes-no
              id="depositq"
              question="Do you want a bank deposit?"
              help="Say No if you owe money."
              [value]="wantDeposit()"
              (answer)="chooseDeposit($event)"
            />
            @if (wantDeposit()) {
              @if (store.taxReturn()?.hasDirectDeposit) {
                <p class="muted">Your bank is already saved. Type new numbers only to change it.</p>
              }
              <div class="field">
                <label for="routing">Bank routing number (9 numbers)</label
                ><input id="routing" type="password" inputmode="numeric" autocomplete="off" formControlName="routing" />
                <span class="hint">It is on the bottom left of a check.</span>
                @if (form.controls.deposit.controls.routing.invalid) {
                  <span class="error">Type all 9 numbers.</span>
                }
              </div>
              <div class="field">
                <label for="account">Bank account number</label
                ><input id="account" type="password" inputmode="numeric" autocomplete="off" formControlName="account" />
                @if (form.controls.deposit.controls.account.invalid) {
                  <span class="error">Type 4 to 17 numbers.</span>
                }
              </div>
            }
            <div class="actions">
              <button type="button" (click)="go(1)">Back</button>
              <button
                class="primary"
                type="button"
                [disabled]="!depositOk()"
                (click)="go(3)"
              >
                Next
              </button>
            </div>
          </section>
        }
        @case (3) {
          <section class="card">
            <h2>Make your return</h2>
            <p class="muted">We will make a PDF. Print it, sign it and mail it.</p>
            @if (store.problem()) {
              <div class="banner error" role="alert">We could not make the PDF. Read the message above.</div>
            }
            <div class="actions">
              <button type="button" (click)="go(2)">Back</button>
              <button class="primary" type="submit" [disabled]="form.invalid || store.saving()">
                Make my PDF
              </button>
            </div>
          </section>
        }
      }
    </form>

    @if (downloadUrl(); as url) {
      <section class="card">
        <h2>Your PDF is ready</h2>
        <p><a class="btn primary" [href]="url" target="_blank" rel="noopener">Open my PDF</a></p>
        <p><a [href]="url" download="tax-return-packet.pdf">Save it to this device</a></p>
      </section>
    }

    @if (step() === 3) {
    <section class="card">
      <h2>How to mail it</h2>
      <ol>
        <li>Print every page.</li>
        <li>Sign and date it in ink. Married filing together? You both sign.</li>
        <li>Clip your W-2 to the front.</li>
        <li>Put it in an envelope. Mail it to the address on the last page.</li>
        <li>Use mail you can track, and keep a copy for yourself.</li>
        <li>
          Owe money? Pay at
          <a href="https://www.irs.gov/payments/direct-pay" target="_blank" rel="noopener">IRS Direct Pay</a>,
          or put a check in the envelope with Form 1040-V.
        </li>
        <li>Mail it by April 15, {{ (store.taxReturn()?.taxYear ?? 0) + 1 }}.</li>
      </ol>
    </section>
    }
  `,
})
export class PrintStep implements OnDestroy {
  protected readonly store = inject(ReturnDraftStore);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly states = usStates;
  protected readonly downloadUrl = signal<string | null>(null);
  protected readonly clearDeposit = signal(false);
  protected readonly step = signal(0);
  protected readonly wantDeposit = signal<boolean | null>(
    this.store.taxReturn()?.hasDirectDeposit ? true : null,
  );

  protected readonly filers = computed(() => this.store.taxReturn()?.filers ?? []);
  protected readonly dependents = computed(() => this.store.taxReturn()?.dependents ?? []);

  protected readonly form = this.buildForm();

  protected addressOk(): boolean {
    const c = this.form.controls;
    return c.addressLine1.valid && c.city.valid && c.state.valid && c.postalCode.valid;
  }

  /** "Yes" needs both numbers unless a bank is already saved and neither is being changed. */
  protected depositOk(): boolean {
    const want = this.wantDeposit();
    if (want === null || this.form.controls.deposit.invalid) return false;
    if (!want) return true;
    const { routing, account } = this.form.controls.deposit.getRawValue();
    if (routing && account) return true;
    return !routing && !account && !!this.store.taxReturn()?.hasDirectDeposit;
  }

  protected go(step: number): void {
    this.step.set(step);
    window.scrollTo({ top: 0 });
  }

  protected chooseDeposit(yes: boolean): void {
    this.wantDeposit.set(yes);
    if (!yes) {
      this.form.controls.deposit.reset();
      this.clearDeposit.set(!!this.store.taxReturn()?.hasDirectDeposit);
    } else this.clearDeposit.set(false);
  }

  private buildForm() {
    const taxReturn = this.store.taxReturn()!;
    const ssns: Record<string, FormControl<string>> = {};
    for (const f of taxReturn.filers) ssns[f.filerId] = this.fb.control(
        '',
        neededUnless(() => !!this.filers().find((x) => x.filerId === f.filerId)?.ssnLast4, ssnPattern),
      );
    for (const d of taxReturn.dependents) ssns[d.dependentId] = this.fb.control(
        '',
        neededUnless(
          () => !!this.dependents().find((x) => x.dependentId === d.dependentId)?.ssnLast4,
          ssnPattern,
        ),
      );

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
  }

  ngOnDestroy(): void {
    const url = this.downloadUrl();
    if (url) URL.revokeObjectURL(url);
  }
}
