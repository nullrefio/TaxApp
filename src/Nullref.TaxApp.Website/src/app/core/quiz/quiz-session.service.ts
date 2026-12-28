import { Injectable, computed, signal } from '@angular/core';
import { QuizAnswers, isComplete } from './quiz-flow';

const storageKey = 'taxapp.quiz';
const maxAgeMs = 30 * 24 * 60 * 60 * 1000;

interface QuizState {
  /** A random id for this browser, kept until the answers are moved into an account. */
  sessionId: string;
  updatedAt: number;
  answers: Record<string, boolean | number>;
}

function newId(): string {
  try {
    return crypto.randomUUID();
  } catch {
    return `${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}`;
  }
}

function fresh(): QuizState {
  return { sessionId: newId(), updatedAt: Date.now(), answers: {} };
}

/**
 * The yes/no answers a person gives before they have an account. They live in this browser only (localStorage) under a
 * random session id, so closing the tab does not lose them, and they hold nothing sensitive: no name, number or email.
 * After sign-up the answers are saved into the new return and cleared here. Storage can throw (private windows), so
 * every access is guarded and the answers still work in memory.
 */
@Injectable({ providedIn: 'root' })
export class QuizSession {
  private readonly state = signal<QuizState>(this.restore());

  readonly sessionId = computed(() => this.state().sessionId);
  readonly answers = computed<QuizAnswers>(() => this.state().answers);
  /** True when the person answered every question and nothing stopped them. */
  readonly isComplete = computed(() => isComplete(this.state().answers));

  set(id: string, value: boolean | number): void {
    this.update({ ...this.state().answers, [id]: value });
  }

  /** Forgets everything, for a fresh start or once the answers are in an account. */
  reset(): void {
    this.state.set(fresh());
    try {
      localStorage.removeItem(storageKey);
    } catch {
      /* storage unavailable */
    }
  }

  private update(answers: Record<string, boolean | number>): void {
    const next = { ...this.state(), answers, updatedAt: Date.now() };
    this.state.set(next);
    try {
      localStorage.setItem(storageKey, JSON.stringify(next));
    } catch {
      /* storage unavailable */
    }
  }

  private restore(): QuizState {
    try {
      const raw = localStorage.getItem(storageKey);
      if (!raw) return fresh();
      const parsed = JSON.parse(raw) as Partial<QuizState>;
      const answers: Record<string, boolean | number> = {};
      if (parsed.answers && typeof parsed.answers === 'object')
        for (const [key, value] of Object.entries(parsed.answers))
          if (typeof value === 'boolean' || typeof value === 'number') answers[key] = value;
      const updatedAt = typeof parsed.updatedAt === 'number' ? parsed.updatedAt : 0;
      if (Date.now() - updatedAt > maxAgeMs || typeof parsed.sessionId !== 'string') return fresh();
      return { sessionId: parsed.sessionId, updatedAt, answers };
    } catch {
      return fresh();
    }
  }
}
