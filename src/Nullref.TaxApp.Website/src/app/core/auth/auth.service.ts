import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { Account, Credentials, Token } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';

const storageKey = 'taxapp.session';

interface Session {
  accessToken: string;
  expiresTimestamp: string;
  account: Account;
}

/**
 * Holds the one bearer token. It is kept in sessionStorage, so closing the tab signs the filer out; tax data
 * should not outlive the sitting on a shared computer. Storage can throw (private windows), so every access is guarded.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(TaxApiService);
  private readonly router = inject(Router);
  private readonly session = signal<Session | null>(this.restore());

  readonly account = computed(() => this.session()?.account ?? null);
  readonly isSignedIn = computed(() => {
    const session = this.session();
    return session !== null && new Date(session.expiresTimestamp).getTime() > Date.now();
  });

  get accessToken(): string | null {
    return this.isSignedIn() ? this.session()!.accessToken : null;
  }

  signUp(credentials: Credentials) {
    return this.api.createAccount(credentials).pipe(tap((token) => this.start(token)));
  }

  signIn(credentials: Credentials) {
    return this.api.createToken(credentials).pipe(tap((token) => this.start(token)));
  }

  signOut(redirect = true): void {
    this.session.set(null);
    try {
      sessionStorage.removeItem(storageKey);
    } catch {
      /* storage unavailable */
    }
    if (redirect) void this.router.navigate(['/sign-in']);
  }

  private start(token: Token): void {
    const session: Session = {
      accessToken: token.accessToken,
      expiresTimestamp: token.expiresTimestamp,
      account: token.account,
    };
    this.session.set(session);
    try {
      sessionStorage.setItem(storageKey, JSON.stringify(session));
    } catch {
      /* storage unavailable */
    }
  }

  private restore(): Session | null {
    try {
      const raw = sessionStorage.getItem(storageKey);
      return raw ? (JSON.parse(raw) as Session) : null;
    } catch {
      return null;
    }
  }
}
