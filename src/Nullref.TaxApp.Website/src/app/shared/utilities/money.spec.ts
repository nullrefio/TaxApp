import { formatDollars, parseMoney } from './money';

describe('money', () => {
  it('formats whole dollars', () => {
    expect(formatDollars(1234.5)).toBe('$1,235');
    expect(formatDollars(0)).toBe('$0');
  });

  it('parses typed amounts', () => {
    expect(parseMoney('$1,234.50')).toBe(1234.5);
    expect(parseMoney('')).toBeNull();
    expect(parseMoney('abc')).toBeNull();
  });
});
