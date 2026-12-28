import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { FilerRole, FilingStatus, ParsedW2 } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { toFilerWrite, toUpdateReturn, toW2Fields } from './w2-import.mapping';

export interface ImportedPerson {
  role: FilerRole;
  parsed: ParsedW2;
  dateOfBirth: string;
}

/** Turns confirmed W-2 imports into a return, using the same endpoints the wizard uses. */
@Injectable({ providedIn: 'root' })
export class W2ImportService {
  private readonly api = inject(TaxApiService);

  /**
   * Creates the return, its filing status and address, its filers and a W-2 for each person, and returns the new return's id.
   * If anything after the return itself fails, the half-built return is deleted so the person is not left with a broken draft.
   */
  async createReturn(
    taxYear: number,
    filingStatus: FilingStatus,
    people: ImportedPerson[],
    moreW2s: Pick<ImportedPerson, 'role' | 'parsed'>[] = [],
  ): Promise<string> {
    // Fails with a conflict when the year already has a return; nothing exists yet to clean up.
    const created = await firstValueFrom(this.api.createTaxReturn(taxYear));
    const id = created.taxReturnId;

    try {
      await firstValueFrom(this.api.updateTaxReturn(id, toUpdateReturn(people[0].parsed, filingStatus)));
      await firstValueFrom(
        this.api.updateFilers(
          id,
          people.map((p) => toFilerWrite(p.parsed, p.role, p.dateOfBirth)),
        ),
      );
      for (const person of [...people, ...moreW2s])
        await firstValueFrom(this.api.createW2(id, toW2Fields(person.parsed, person.role)));
    } catch (error) {
      try {
        await firstValueFrom(this.api.deleteTaxReturn(id));
      } catch {
        // The original error is the one worth showing.
      }
      throw error;
    }
    return id;
  }
}
