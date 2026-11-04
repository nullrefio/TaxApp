import { vi } from 'vitest';

type Spied<T> = {
  [K in keyof T]: T[K] extends (...args: never[]) => unknown
    ? ReturnType<typeof vi.fn> & T[K]
    : T[K];
};

/** A test double for a class: every prototype method becomes a vi.fn(). Configure only what the test uses. */
export function autoSpy<T extends object>(type: new (...args: never[]) => T): Spied<T> {
  const spy: Record<string, unknown> = {};
  let proto: object | null = type.prototype;
  while (proto && proto !== Object.prototype) {
    for (const name of Object.getOwnPropertyNames(proto)) {
      if (name === 'constructor' || name in spy) continue;
      const descriptor = Object.getOwnPropertyDescriptor(proto, name);
      if (typeof descriptor?.value === 'function') spy[name] = vi.fn();
    }
    proto = Object.getPrototypeOf(proto);
  }
  return spy as Spied<T>;
}
