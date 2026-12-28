import { describe, expect, it } from 'vitest';
import { OcrWord, moneyText, readW2Words, scaledSize } from './w2-ocr-parse';

/** A word at a position; each character is about 10 px wide and a line is 20 px tall. */
function word(text: string, x: number, y: number): OcrWord {
  return { text, x0: x, y0: y, x1: x + text.length * 10, y1: y + 20 };
}

/** Words of a label such as "Wages, tips, other" laid out left to right starting at x. */
function label(text: string, x: number, y: number): OcrWord[] {
  let at = x;
  return text.split(' ').map((part) => {
    const w = word(part, at, y);
    at = w.x1 + 8;
    return w;
  });
}

/** A two-column W-2 photo: boxes 1 and 2 on one row, 3 and 4 on the next, amounts under their labels. */
function grid(): OcrWord[] {
  return [
    ...label('1 Wages, tips, other compensation', 20, 100),
    ...label('2 Federal income tax withheld', 420, 100),
    word('52,000.50', 150, 130),
    word('4000.00', 540, 130),
    ...label('3 Social security wages', 20, 200),
    ...label('4 Social security tax withheld', 420, 200),
    word('52000.50', 150, 230),
    word('3224.03', 540, 230),
    ...label('5 Medicare wages and tips', 20, 300),
    ...label('6 Medicare tax withheld', 420, 300),
    word('52000.50', 150, 330),
    word('754.01', 540, 330),
  ];
}

describe('moneyText', () => {
  it('accepts amounts with or without commas and cents', () => {
    expect(moneyText('52,000.50')).toBe('52000.50');
    expect(moneyText('$4000.00')).toBe('4000.00');
    expect(moneyText('52000')).toBe('52000');
    expect(moneyText('|754.01|')).toBe('754.01');
  });

  it('never treats a Social Security number, employer ID, year or box number as an amount', () => {
    expect(moneyText('123-45-6789')).toBeNull();
    expect(moneyText('123456789')).toBeNull();
    expect(moneyText('12-3456789')).toBeNull();
    expect(moneyText('2025')).toBeNull();
    expect(moneyText('12')).toBeNull();
    expect(moneyText('wages')).toBeNull();
  });
});

describe('readW2Words', () => {
  it('matches each amount to the box printed above it, even in two columns', () => {
    const reading = readW2Words(grid());

    expect(reading.values).toMatchObject({
      box1: '52000.50',
      box2: '4000.00',
      box3: '52000.50',
      box4: '3224.03',
      box5: '52000.50',
      box6: '754.01',
    });
    expect(reading.boxesFound).toBe(6);
  });

  it('forgives one misread letter in a long label word', () => {
    const words = grid().map((w) => (w.text === 'Federal' ? { ...w, text: 'Fedcral' } : w));

    expect(readW2Words(words).values.box2).toBe('4000.00');
  });

  it('uses every amount once when the photo shows two copies of the form', () => {
    const copy = grid().map((w) => ({ ...w, y0: w.y0 + 700, y1: w.y1 + 700 }));

    const reading = readW2Words([...grid(), ...copy]);

    expect(reading.boxesFound).toBe(6);
    expect(reading.values.box4).toBe('3224.03');
  });

  it('reads the employer ID and the most common tax year', () => {
    const words = [
      ...grid(),
      word('12-3456789', 20, 40),
      word('2025', 600, 20),
      word('2025', 600, 900),
      word('2024', 100, 900),
    ];

    const reading = readW2Words(words);

    expect(reading.values.ein).toBe('12-3456789');
    expect(reading.values.taxYear).toBe('2025');
  });

  it('never returns a Social Security number, a name or an address', () => {
    const words = [
      ...grid(),
      ...label('a Employee social security number', 20, 20),
      word('123-45-6789', 300, 20),
      word('123456789', 300, 60),
      word('AVERY', 20, 400),
    ];

    const reading = readW2Words(words);

    const everything = JSON.stringify(reading);
    expect(everything).not.toContain('123-45-6789');
    expect(everything).not.toContain('123456789');
    expect(everything).not.toContain('AVERY');
    expect(reading.values.firstName).toBeUndefined();
  });

  it('ignores an amount that is far below a label', () => {
    const words = [
      ...label('1 Wages, tips, other compensation', 20, 100),
      word('99999.00', 150, 900),
    ];

    expect(readW2Words(words).values.box1).toBeUndefined();
  });

  it('tells the person when it could not read much', () => {
    const reading = readW2Words([word('blurry', 10, 10)]);

    expect(reading.boxesFound).toBe(0);
    expect(reading.notes[0]).toContain('could not read much');
  });

  it('warns the person to check every box when it did read some', () => {
    expect(readW2Words(grid()).notes[0]).toContain('look at every box');
  });
});

describe('scaledSize', () => {
  it('keeps a small photo and shrinks a big one keeping its shape', () => {
    expect(scaledSize(1200, 1600)).toEqual({ width: 1200, height: 1600 });
    expect(scaledSize(4800, 3600)).toEqual({ width: 2400, height: 1800 });
    expect(scaledSize(3000, 6000, 2400)).toEqual({ width: 1200, height: 2400 });
  });
});
