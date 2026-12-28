import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import {
  Account,
  ApiProblem,
  BrowserSessionData,
  BrowserSessionStarted,
  Calculation,
  Credentials,
  Dependent,
  DependentWrite,
  EligibilityAnswers,
  EligibilityResult,
  Filer,
  FilerWrite,
  IncomeDocument,
  IncomeDocumentFields,
  ListItems,
  ParsedW2,
  SessionW2,
  SessionW2Write,
  TaxReturn,
  TaxReturnSummary,
  TaxYear,
  Token,
  UpdateTaxReturn,
  W2,
  W2Fields,
} from './api.types';

const base = '/api/v1';

const sessionHeaders = (token: string) => ({
  headers: new HttpHeaders({ 'X-Browser-Session': token }),
});

/** Maps an HTTP error body to an ApiProblem. Never includes request bodies, so taxpayer data stays out of messages. */
export function toProblem(error: HttpErrorResponse): ApiProblem {
  const body = error.error as Record<string, unknown> | string | null;
  const messages: string[] = [];
  const fields: Record<string, string[]> = {};

  // The API sends { message } objects per field, "Error" for ones that belong to no field, and errorMessage for conflicts.
  const text = (item: unknown): string =>
    item && typeof item === 'object' ? String((item as { message?: unknown }).message ?? '') : String(item);

  if (typeof body === 'string' && body) messages.push(body);
  else if (body && typeof body === 'object') {
    const errors = body['errors'];
    if (errors && typeof errors === 'object' && !Array.isArray(errors)) {
      for (const [key, value] of Object.entries(errors as Record<string, unknown>)) {
        const list = (Array.isArray(value) ? value : [value]).map(text).filter(Boolean);
        if (key.toLowerCase() === 'error') messages.push(...list);
        else fields[key.charAt(0).toLowerCase() + key.slice(1)] = list;
      }
    } else if (Array.isArray(errors)) messages.push(...errors.map(text));
    // The title ("Unprocessable Entity") means nothing to a filer, so it is only used when there is nothing better.
    if (messages.length === 0 && Object.keys(fields).length === 0) {
      for (const key of ['errorMessage', 'message', 'detail', 'title']) {
        const value = body[key];
        if (typeof value === 'string' && value) {
          messages.push(value);
          break;
        }
      }
    }
  }
  if (messages.length === 0 && Object.keys(fields).length === 0)
    messages.push('Something went wrong. Try again.');
  return { status: error.status, messages, fields };
}

/**
 * The only class that calls the API. Replace its internals with the generated services once swagger.json exists;
 * the store and components do not change.
 */
@Injectable({ providedIn: 'root' })
export class TaxApiService {
  private readonly http = inject(HttpClient);

  private wrap<T>(source: Observable<T>): Observable<T> {
    return source.pipe(catchError((e: HttpErrorResponse) => throwError(() => toProblem(e))));
  }

  createAccount(model: Credentials) {
    return this.wrap(this.http.post<Token>(`${base}/account`, model));
  }
  createToken(model: Credentials) {
    return this.wrap(this.http.post<Token>(`${base}/account/token`, model));
  }
  getAccount() {
    return this.wrap(this.http.get<Account>(`${base}/account`));
  }
  requestPasswordReset(email: string) {
    return this.wrap(this.http.post<void>(`${base}/account/password-reset`, { email }));
  }
  resetPassword(token: string, newPassword: string) {
    return this.wrap(this.http.put<void>(`${base}/account/password-reset`, { token, newPassword }));
  }

  /** Uploads a W-2 PDF to be read. The API stores nothing; it returns what the document says. */
  parseW2(file: File) {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.wrap(this.http.post<ParsedW2>(`${base}/w2-import`, body));
  }

  // Before sign-up: a browser session. Its token travels in a header the API reads, never in the address.
  startBrowserSession() {
    return this.wrap(this.http.post<BrowserSessionStarted>(`${base}/browser-session`, null));
  }
  getBrowserSession(token: string) {
    return this.wrap(
      this.http.get<BrowserSessionData>(`${base}/browser-session`, sessionHeaders(token)),
    );
  }
  saveBrowserSessionAnswers(token: string, answers: BrowserSessionData['answers']) {
    return this.wrap(
      this.http.put<BrowserSessionData['answers']>(
        `${base}/browser-session/answers`,
        answers,
        sessionHeaders(token),
      ),
    );
  }
  /** Reads a W-2 PDF. Nothing is stored and the Social Security number is removed on the server. */
  readBrowserSessionW2(token: string, file: File) {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.wrap(
      this.http.post<ParsedW2>(`${base}/browser-session/w2/read`, body, sessionHeaders(token)),
    );
  }
  createBrowserSessionW2(token: string, model: SessionW2Write) {
    return this.wrap(
      this.http.post<SessionW2>(`${base}/browser-session/w2`, model, sessionHeaders(token)),
    );
  }
  deleteBrowserSessionW2(token: string, id: string) {
    return this.wrap(
      this.http.delete<void>(`${base}/browser-session/w2/${id}`, sessionHeaders(token)),
    );
  }
  claimBrowserSession(token: string) {
    return this.wrap(
      this.http.post<BrowserSessionData>(
        `${base}/browser-session/claim`,
        null,
        sessionHeaders(token),
      ),
    );
  }

  getTaxYear(taxYear: number) {
    return this.wrap(this.http.get<TaxYear>(`${base}/tax-year/${taxYear}`));
  }

  getTaxReturns() {
    return this.wrap(this.http.get<ListItems<TaxReturnSummary>>(`${base}/tax-return`));
  }
  createTaxReturn(taxYear: number) {
    return this.wrap(this.http.post<TaxReturn>(`${base}/tax-return`, { taxYear }));
  }
  getTaxReturn(id: string) {
    return this.wrap(this.http.get<TaxReturn>(`${base}/tax-return/${id}`));
  }
  updateTaxReturn(id: string, model: UpdateTaxReturn) {
    return this.wrap(this.http.put<TaxReturn>(`${base}/tax-return/${id}`, model));
  }
  deleteTaxReturn(id: string) {
    return this.wrap(this.http.delete<void>(`${base}/tax-return/${id}`));
  }

  updateEligibility(id: string, model: EligibilityAnswers) {
    return this.wrap(
      this.http.put<EligibilityResult>(`${base}/tax-return/${id}/eligibility`, model),
    );
  }
  updateFilers(id: string, filers: FilerWrite[]) {
    return this.wrap(this.http.put<ListItems<Filer>>(`${base}/tax-return/${id}/filer`, { filers }));
  }
  createDependent(id: string, model: DependentWrite) {
    return this.wrap(this.http.post<Dependent>(`${base}/tax-return/${id}/dependent`, model));
  }
  updateDependent(id: string, dependentId: string, model: DependentWrite) {
    return this.wrap(
      this.http.put<Dependent>(`${base}/tax-return/${id}/dependent/${dependentId}`, model),
    );
  }
  deleteDependent(id: string, dependentId: string) {
    return this.wrap(this.http.delete<void>(`${base}/tax-return/${id}/dependent/${dependentId}`));
  }

  createW2(id: string, model: W2Fields) {
    return this.wrap(this.http.post<W2>(`${base}/tax-return/${id}/w2`, model));
  }
  updateW2(id: string, w2Id: string, model: W2Fields) {
    return this.wrap(this.http.put<W2>(`${base}/tax-return/${id}/w2/${w2Id}`, model));
  }
  deleteW2(id: string, w2Id: string) {
    return this.wrap(this.http.delete<void>(`${base}/tax-return/${id}/w2/${w2Id}`));
  }

  createIncomeDocument(id: string, model: IncomeDocumentFields) {
    return this.wrap(
      this.http.post<IncomeDocument>(`${base}/tax-return/${id}/income-document`, model),
    );
  }
  updateIncomeDocument(id: string, documentId: string, model: IncomeDocumentFields) {
    return this.wrap(
      this.http.put<IncomeDocument>(
        `${base}/tax-return/${id}/income-document/${documentId}`,
        model,
      ),
    );
  }
  deleteIncomeDocument(id: string, documentId: string) {
    return this.wrap(
      this.http.delete<void>(`${base}/tax-return/${id}/income-document/${documentId}`),
    );
  }

  createCalculation(id: string) {
    return this.wrap(this.http.post<Calculation>(`${base}/tax-return/${id}/calculation`, {}));
  }
  getCalculation(id: string) {
    return this.wrap(this.http.get<Calculation>(`${base}/tax-return/${id}/calculation`));
  }
  getForm(id: string) {
    return this.wrap(this.http.get(`${base}/tax-return/${id}/form`, { responseType: 'blob' }));
  }
}
