import { W2Values } from './w2-values';

/** One word the photo reader found, with its box in the picture (pixels). */
export interface OcrWord {
  text: string;
  x0: number;
  y0: number;
  x1: number;
  y1: number;
}

/** The boxes that could be read from a photo, plus plain-words notes for the person. */
export interface PhotoReading {
  values: Partial<W2Values>;
  /** How many dollar boxes were filled in. */
  boxesFound: number;
  notes: string[];
}

type MoneyKey = 'box1' | 'box2' | 'box3' | 'box4' | 'box5' | 'box6' | 'box7' | 'box8' | 'box10';

/** The printed label of each box: the first words of it, in the order they are printed. */
const labels: { key: MoneyKey; words: string[] }[] = [
  { key: 'box1', words: ['wages', 'tips', 'other'] },
  { key: 'box2', words: ['federal', 'income', 'tax'] },
  { key: 'box3', words: ['social', 'security', 'wages'] },
  { key: 'box4', words: ['social', 'security', 'tax'] },
  { key: 'box5', words: ['medicare', 'wages', 'and'] },
  { key: 'box6', words: ['medicare', 'tax', 'withheld'] },
  { key: 'box7', words: ['social', 'security', 'tips'] },
  { key: 'box8', words: ['allocated', 'tips'] },
  { key: 'box10', words: ['dependent', 'care', 'benefits'] },
];

/** How far below a label (in label heights) an amount can sit and still belong to it. */
const maxRowsBelow = 8;

const letters = (text: string): string => text.toLowerCase().replace(/[^a-z]/g, '');

function editDistance(a: string, b: string): number {
  const row = Array.from({ length: b.length + 1 }, (_, i) => i);
  for (let i = 1; i <= a.length; i++) {
    let previous = row[0];
    row[0] = i;
    for (let j = 1; j <= b.length; j++) {
      const current = row[j];
      row[j] = Math.min(row[j] + 1, row[j - 1] + 1, previous + (a[i - 1] === b[j - 1] ? 0 : 1));
      previous = current;
    }
  }
  return row[b.length];
}

/** Photos misread a letter now and then, so longer words may be one letter off. */
function sameWord(read: string, wanted: string): boolean {
  if (read === wanted) return true;
  return wanted.length >= 5 && read.length >= 4 && editDistance(read, wanted) <= 1;
}

/**
 * The text of a dollar amount, or null when the word is not one. Social Security numbers (nine digits, with or without
 * dashes), employer ID numbers (with a dash) and years are never amounts, so they can never be picked up by accident.
 */
export function moneyText(raw: string): string | null {
  const word = raw
    .trim()
    .replace(/^[|_[(]+|[|_\])]+$/g, '')
    .replace(/^\$/, '');
  if (/-/.test(word)) return null;
  const digits = word.replace(/\D/g, '');
  if (digits.length === 9 && !word.includes('.')) return null;
  const withCommas = /^\d{1,3}(,\d{3})+(\.\d{2})?$/.test(word);
  const withCents = /^\d+\.\d{2}$/.test(word);
  const whole = /^\d{3,8}$/.test(word);
  if (!withCommas && !withCents && !whole) return null;
  if (whole && /^(19|20|21)\d\d$/.test(word)) return null;
  return word.replace(/,/g, '');
}

interface Anchor {
  key: MoneyKey;
  x0: number;
  y0: number;
  x1: number;
  y1: number;
}

function findAnchors(words: OcrWord[]): Anchor[] {
  const read = words.map((w) => letters(w.text));
  const anchors: Anchor[] = [];
  for (const label of labels) {
    for (let start = 0; start + label.words.length <= words.length; start++) {
      if (!label.words.every((wanted, i) => sameWord(read[start + i], wanted))) continue;
      const parts = words.slice(start, start + label.words.length);
      anchors.push({
        key: label.key,
        x0: Math.min(...parts.map((p) => p.x0)),
        y0: Math.min(...parts.map((p) => p.y0)),
        x1: Math.max(...parts.map((p) => p.x1)),
        y1: Math.max(...parts.map((p) => p.y1)),
      });
    }
  }
  return anchors;
}

/**
 * Reads the dollar boxes, the employer ID and the tax year from the words of a photographed W-2. A box is the amount printed
 * just under its label. A photo often shows more than one copy of the form, so every label is matched with its closest
 * unused amount, closest pairs first, and each label and amount is used once.
 *
 * It never returns a Social Security number: nine-digit numbers are not read as amounts and no name or address is guessed.
 * Names, addresses, Box 12 and Box 13 are left for the person to type.
 */
export function readW2Words(words: OcrWord[]): PhotoReading {
  const amounts = words
    .map((word, index) => ({ index, word, text: moneyText(word.text) }))
    .filter((c): c is { index: number; word: OcrWord; text: string } => c.text !== null);

  const pairs: { key: MoneyKey; amount: number; distance: number }[] = [];
  for (const anchor of findAnchors(words)) {
    const height = Math.max(1, anchor.y1 - anchor.y0);
    const centerX = (anchor.x0 + anchor.x1) / 2;
    for (const candidate of amounts) {
      const w = candidate.word;
      const down = (w.y0 + w.y1) / 2 - anchor.y1;
      if (down < -height * 0.25 || down > height * maxRowsBelow) continue;
      const across = Math.abs((w.x0 + w.x1) / 2 - centerX);
      pairs.push({
        key: anchor.key,
        amount: candidate.index,
        distance: Math.max(0, down) + across * 1.5,
      });
    }
  }
  pairs.sort((a, b) => a.distance - b.distance);

  const values: Partial<W2Values> = {};
  const usedAmounts = new Set<number>();
  let boxesFound = 0;
  for (const pair of pairs) {
    if (values[pair.key] !== undefined || usedAmounts.has(pair.amount)) continue;
    values[pair.key] = amounts.find((a) => a.index === pair.amount)!.text;
    usedAmounts.add(pair.amount);
    boxesFound++;
  }

  const ein = words.map((w) => w.text.trim()).find((t) => /^\d{2}-\d{7}$/.test(t));
  if (ein) values.ein = ein;

  const years = new Map<string, number>();
  for (const word of words) {
    const year = word.text.trim();
    if (/^20\d\d$/.test(year)) years.set(year, (years.get(year) ?? 0) + 1);
  }
  const likelyYear = [...years.entries()].sort((a, b) => b[1] - a[1])[0];
  if (likelyYear) values.taxYear = likelyYear[0];

  const notes: string[] = [];
  if (boxesFound < 3)
    notes.push(
      'We could not read much from this photo. A flat, bright, close-up photo works best. You can also type the boxes.',
    );
  else
    notes.push(
      'We read these from your photo on this phone. Photos are easy to misread, so look at every box and fix any that are wrong.',
    );
  notes.push('Your name, address and the other boxes are not read from photos. Please type them.');
  return { values, boxesFound, notes };
}

/** The size a photo is shrunk to before reading. Big phone photos are slow and no more accurate. */
export function scaledSize(
  width: number,
  height: number,
  longEdge = 2400,
): { width: number; height: number } {
  const longest = Math.max(width, height);
  if (longest <= longEdge) return { width, height };
  const scale = longEdge / longest;
  return { width: Math.round(width * scale), height: Math.round(height * scale) };
}
