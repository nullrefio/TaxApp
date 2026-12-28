import { Injectable } from '@angular/core';
import { OcrWord, PhotoReading, readW2Words, scaledSize } from '@shared/w2/w2-ocr-parse';

/** Where the reader files are served from. They are part of the site, so nothing is fetched from another company. */
export const ocrPaths = {
  worker: '/ocr/worker.min.js',
  core: '/ocr/core',
  lang: '/ocr/lang',
};

/** Reads a W-2 photo on the phone itself. The photo and the text found in it are never sent anywhere or kept. */
@Injectable({ providedIn: 'root' })
export class W2PhotoReader {
  /** Reads the boxes from a photo. `progress` gets a number from 0 to 1 while it works. */
  async read(file: File, progress?: (done: number) => void): Promise<PhotoReading> {
    const canvas = await this.prepare(file);
    // tesseract.js is a CommonJS package, so the browser build may hand back its functions under `default`.
    const loaded = await import('tesseract.js');
    const createWorker =
      loaded.createWorker ?? (loaded as unknown as { default: typeof loaded }).default.createWorker;
    const worker = await createWorker('eng', 1, {
      workerPath: ocrPaths.worker,
      corePath: ocrPaths.core,
      langPath: ocrPaths.lang,
      gzip: true,
      workerBlobURL: false,
      logger: (m) => {
        if (m.status === 'recognizing text') progress?.(m.progress);
      },
    });
    try {
      const result = await worker.recognize(canvas, {}, { blocks: true });
      return readW2Words(wordsOf(result.data.blocks ?? []));
    } finally {
      await worker.terminate();
      canvas.width = 0;
      canvas.height = 0;
    }
  }

  /** Shrinks the photo, turns it upright and makes it black and white-ish so the reader does better. */
  private async prepare(file: File): Promise<HTMLCanvasElement> {
    const bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' });
    const size = scaledSize(bitmap.width, bitmap.height);
    const canvas = document.createElement('canvas');
    canvas.width = size.width;
    canvas.height = size.height;
    const context = canvas.getContext('2d', { willReadFrequently: true });
    if (!context) throw new Error('Canvas is not available.');
    context.filter = 'grayscale(1) contrast(1.4)';
    context.drawImage(bitmap, 0, 0, size.width, size.height);
    bitmap.close();
    return canvas;
  }
}

interface RecognizedBlock {
  paragraphs: {
    lines: {
      words: { text: string; bbox: { x0: number; y0: number; x1: number; y1: number } }[];
    }[];
  }[];
}

function wordsOf(blocks: RecognizedBlock[]): OcrWord[] {
  return blocks.flatMap((b) =>
    b.paragraphs.flatMap((p) =>
      p.lines.flatMap((l) => l.words.map((w) => ({ text: w.text, ...w.bbox }))),
    ),
  );
}
