import { hsaFromForm, hsaWarnings } from './hsa-checks';

const months = Array(12).fill('SelfOnly');

describe('hsa checks', () => {
  it('warns when the personal amount repeats code W', () => {
    expect(hsaWarnings(1000, 1000)).toHaveLength(1);
    expect(hsaWarnings(500, 1000)).toEqual([]);
    expect(hsaWarnings(1000, 0)).toEqual([]);
  });

  it('drops expenses and disability when nothing was withdrawn', () => {
    const hsa = hsaFromForm({ months, personal: 0, distributions: 0, expenses: 50, disabled: true, share: 0.5 });
    expect(hsa.qualifiedExpensesPaid).toBe(0);
    expect(hsa.isDisabled).toBe(false);
  });

  it('caps expenses at the withdrawal', () => {
    const hsa = hsaFromForm({ months, personal: 0, distributions: 300, expenses: 500, disabled: false, share: 0.5 });
    expect(hsa.qualifiedExpensesPaid).toBe(300);
    expect(hsa.monthlyCoverage).toHaveLength(12);
  });
});
