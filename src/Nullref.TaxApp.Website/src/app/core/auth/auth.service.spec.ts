import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { Token } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { autoSpy } from '@shared/utilities/test.utilities';
import { AuthService } from './auth.service';

const future = new Date(Date.now() + 3_600_000).toISOString();
const token: Token = {
  accessToken: 'jwt',
  expiresTimestamp: future,
  account: { accountId: 'a', email: 'a@example.com', isEmailVerified: false },
};

describe('AuthService', () => {
  let api: ReturnType<typeof autoSpy<TaxApiService>>;
  const router = { navigate: vi.fn() };

  beforeEach(() => {
    sessionStorage.clear();
    api = autoSpy(TaxApiService);
    api.createToken.mockReturnValue(of(token));
    TestBed.configureTestingModule({
      providers: [
        { provide: TaxApiService, useValue: api },
        { provide: Router, useValue: router },
      ],
    });
  });

  it('holds the token after sign in and clears it on sign out', () => {
    const auth = TestBed.inject(AuthService);
    auth.signIn({ email: 'a@example.com', password: 'x' }).subscribe();
    expect(auth.isSignedIn()).toBe(true);
    expect(auth.accessToken).toBe('jwt');
    auth.signOut();
    expect(auth.isSignedIn()).toBe(false);
    expect(sessionStorage.getItem('taxapp.session')).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/sign-in']);
  });

  it('treats an expired token as signed out', () => {
    sessionStorage.setItem(
      'taxapp.session',
      JSON.stringify({ ...token, expiresTimestamp: new Date(Date.now() - 1000).toISOString() }),
    );
    const auth = TestBed.inject(AuthService);
    expect(auth.isSignedIn()).toBe(false);
    expect(auth.accessToken).toBeNull();
  });
});
