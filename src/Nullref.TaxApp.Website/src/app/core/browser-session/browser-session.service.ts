import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ParsedW2, SessionW2, SessionW2Write } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';

const storageKey = 'taxapp.browser-session';

/**
 * The visitor's session on our server before they have an account. The token lives in this browser only (a different
 * browser or device is a different session). It holds the answers to the quiz and the W-2 values the person checked.
 * No file and no Social Security number is ever sent or kept. Everything here is best-effort: when the server is not
 * reachable the person can still make an account and type their W-2.
 */
@Injectable({ providedIn: 'root' })
export class BrowserSession {
  private readonly api = inject(TaxApiService);

  /** The W-2s saved in the session, newest last. */
  readonly w2List = signal<SessionW2[]>([]);

  /** W-2s that were claimed by the new account, waiting for the import page to use. */
  readonly handoff = signal<SessionW2[]>([]);

  hasToken(): boolean {
    return this.token() !== null;
  }

  /** Loads what the server holds. A session the server no longer knows is forgotten. */
  async load(): Promise<void> {
    const token = this.token();
    if (!token) return;
    try {
      const data = await firstValueFrom(this.api.getBrowserSession(token));
      this.w2List.set(data.w2List);
    } catch {
      this.forget();
    }
  }

  async saveAnswers(yesNo: Record<string, boolean>, jobCount: number | null): Promise<void> {
    try {
      const token = await this.ensure();
      await firstValueFrom(this.api.saveBrowserSessionAnswers(token, { yesNo, jobCount }));
    } catch {
      // Best-effort: the answers are also kept in this browser.
    }
  }

  /** Reads a W-2 PDF on the server. Throws the API problem so the page can show its message. */
  async readW2(file: File): Promise<ParsedW2> {
    const token = await this.ensure();
    return firstValueFrom(this.api.readBrowserSessionW2(token, file));
  }

  async saveW2(values: SessionW2Write): Promise<SessionW2> {
    const token = await this.ensure();
    const saved = await firstValueFrom(this.api.createBrowserSessionW2(token, values));
    this.w2List.update((list) => [...list, saved]);
    return saved;
  }

  async removeW2(id: string): Promise<void> {
    const token = this.token();
    if (!token) return;
    await firstValueFrom(this.api.deleteBrowserSessionW2(token, id));
    this.w2List.update((list) => list.filter((w) => w.browserSessionW2Id !== id));
  }

  /**
   * After sign-up or sign-in: ties the session to the account. The W-2s come back for the import page to use, and the
   * browser forgets the token. Nothing happens, and nothing fails, when there is no session.
   */
  async claim(): Promise<void> {
    const token = this.token();
    if (!token) return;
    try {
      const data = await firstValueFrom(this.api.claimBrowserSession(token));
      this.handoff.set(data.w2List);
    } catch {
      this.handoff.set([]);
    }
    this.forget();
  }

  takeHandoff(): SessionW2[] {
    const list = this.handoff();
    this.handoff.set([]);
    return list;
  }

  private async ensure(): Promise<string> {
    const existing = this.token();
    if (existing) return existing;
    const started = await firstValueFrom(this.api.startBrowserSession());
    this.write(started.token);
    return started.token;
  }

  private forget(): void {
    try {
      localStorage.removeItem(storageKey);
    } catch {
      // Storage can be blocked; there is nothing else to clear.
    }
    memoryToken = null;
    this.w2List.set([]);
  }

  private token(): string | null {
    try {
      return localStorage.getItem(storageKey) ?? memoryToken;
    } catch {
      return memoryToken;
    }
  }

  private write(token: string): void {
    try {
      localStorage.setItem(storageKey, token);
    } catch {
      // Without storage the session lasts only until the page is closed.
      memoryToken = token;
    }
  }
}

let memoryToken: string | null = null;
