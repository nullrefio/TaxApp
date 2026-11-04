const dollars = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
  maximumFractionDigits: 0,
});

/** Whole-dollar display, matching the whole-dollar lines on the printed return. */
export function formatDollars(amount: number): string {
  return dollars.format(Math.round(amount));
}

/** Parses what a filer typed into a money box: digits, commas, dollar sign and cents. Returns null when it is not a number. */
export function parseMoney(text: string): number | null {
  const cleaned = text.replace(/[$,\s]/g, '');
  if (cleaned === '') return null;
  const value = Number(cleaned);
  return Number.isFinite(value) ? value : null;
}
