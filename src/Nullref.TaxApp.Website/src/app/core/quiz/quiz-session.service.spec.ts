import { TestBed } from '@angular/core/testing';
import { quizScreens } from './quiz-flow';
import { QuizSession } from './quiz-session.service';

function make(): QuizSession {
  TestBed.resetTestingModule();
  return TestBed.inject(QuizSession);
}

describe('QuizSession', () => {
  beforeEach(() => localStorage.clear());

  it('keeps an answer and survives a reload', () => {
    const first = make();
    first.set('hasW2', true);
    first.set('jobs', 2);
    const id = first.sessionId();

    const again = make();
    expect(again.answers()).toEqual({ hasW2: true, jobs: 2 });
    expect(again.sessionId()).toBe(id);
  });

  it('starts empty and not complete', () => {
    const session = make();
    expect(session.answers()).toEqual({});
    expect(session.isComplete()).toBe(false);
  });

  it('is complete once every question has a non-stopping answer', () => {
    const session = make();
    for (const screen of quizScreens)
      session.set(screen.id, screen.kind === 'choice' ? 1 : screen.stopOn === 'no');
    expect(session.isComplete()).toBe(true);
  });

  it('is not complete when an answer stops', () => {
    const session = make();
    for (const screen of quizScreens)
      session.set(screen.id, screen.kind === 'choice' ? 1 : screen.stopOn === 'no');
    session.set('selfEmployed', true);
    expect(session.isComplete()).toBe(false);
  });

  it('forgets everything on reset and picks a new id', () => {
    const session = make();
    session.set('hasW2', true);
    const id = session.sessionId();
    session.reset();
    expect(session.answers()).toEqual({});
    expect(session.sessionId()).not.toBe(id);
    expect(localStorage.getItem('taxapp.quiz')).toBeNull();
  });

  it('drops answers older than 30 days', () => {
    localStorage.setItem(
      'taxapp.quiz',
      JSON.stringify({ sessionId: 'old', updatedAt: Date.now() - 31 * 24 * 60 * 60 * 1000, answers: { hasW2: true } }),
    );
    const session = make();
    expect(session.answers()).toEqual({});
    expect(session.sessionId()).not.toBe('old');
  });

  it('ignores damaged storage and keeps only yes/no and number answers', () => {
    localStorage.setItem('taxapp.quiz', '{not json');
    expect(make().answers()).toEqual({});
    localStorage.setItem(
      'taxapp.quiz',
      JSON.stringify({ sessionId: 's', updatedAt: Date.now(), answers: { hasW2: true, evil: 'x', n: null } }),
    );
    expect(make().answers()).toEqual({ hasW2: true });
  });
});
