import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TaxApiService } from './tax-api.service';

describe('TaxApiService browser session calls', () => {
  let api: TaxApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(TaxApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('starts a session without any token', () => {
    api.startBrowserSession().subscribe();

    const request = http.expectOne((r) => r.url.endsWith('/browser-session'));
    expect(request.request.method).toBe('POST');
    expect(request.request.headers.has('X-Browser-Session')).toBe(false);
    request.flush({ token: 't', expiresTimestamp: '' });
  });

  it('sends the token in a header and never in the address', () => {
    api.getBrowserSession('secret-token').subscribe();

    const request = http.expectOne((r) => r.url.endsWith('/browser-session'));
    expect(request.request.headers.get('X-Browser-Session')).toBe('secret-token');
    expect(request.request.urlWithParams).not.toContain('secret-token');
    request.flush({});
  });

  it('sends the file to the read call as a form upload and nothing else', () => {
    const file = new File(['%PDF'], 'w2.pdf', { type: 'application/pdf' });

    api.readBrowserSessionW2('t', file).subscribe();

    const request = http.expectOne((r) => r.url.endsWith('/browser-session/w2/read'));
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toBeInstanceOf(FormData);
    expect(request.request.headers.get('X-Browser-Session')).toBe('t');
    request.flush({});
  });

  it('removes and claims with the token header', () => {
    api.deleteBrowserSessionW2('t', 'w-1').subscribe();
    const del = http.expectOne((r) => r.url.endsWith('/browser-session/w2/w-1'));
    expect(del.request.method).toBe('DELETE');
    expect(del.request.headers.get('X-Browser-Session')).toBe('t');
    del.flush(null);

    api.claimBrowserSession('t').subscribe();
    const claim = http.expectOne((r) => r.url.endsWith('/browser-session/claim'));
    expect(claim.request.method).toBe('POST');
    expect(claim.request.headers.get('X-Browser-Session')).toBe('t');
    claim.flush({});
  });
});
