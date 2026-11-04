import { checkW2 } from './w2-checks';

const base = {
  box1Wages: 50000,
  box2FederalTaxWithheld: 4000,
  box3SocialSecurityWages: 50000,
  box4SocialSecurityTaxWithheld: 3100,
  box5MedicareWages: 50000,
  box6MedicareTaxWithheld: 725,
  box8AllocatedTips: 0,
  box10DependentCareBenefits: 0,
  isStatutoryEmployee: false,
  box12Entries: [],
};

describe('checkW2', () => {
  it('passes a normal W-2', () => {
    expect(checkW2(base)).toEqual([]);
  });

  it('stops on allocated tips, dependent care, statutory employee and blocked box 12 codes', () => {
    const checks = checkW2({
      ...base,
      box8AllocatedTips: 1,
      box10DependentCareBenefits: 1,
      isStatutoryEmployee: true,
      box12Entries: [{ code: 'W', amount: 100 }],
    });
    expect(checks.filter((c) => c.kind === 'stop')).toHaveLength(4);
  });

  it('allows box 12 codes TP and TT', () => {
    expect(
      checkW2({
        ...base,
        box12Entries: [
          { code: 'TP', amount: 500 },
          { code: 'TT', amount: 800 },
        ],
      }),
    ).toEqual([]);
  });

  it('warns when box 2 is more than box 1', () => {
    expect(checkW2({ ...base, box2FederalTaxWithheld: 60000 }).map((c) => c.kind)).toEqual([
      'warning',
    ]);
  });

  it('warns when box 4 or box 6 is far from the usual rate', () => {
    const kinds = checkW2({
      ...base,
      box4SocialSecurityTaxWithheld: 1000,
      box6MedicareTaxWithheld: 100,
    }).map((c) => c.kind);
    expect(kinds).toEqual(['warning', 'warning']);
  });
});
