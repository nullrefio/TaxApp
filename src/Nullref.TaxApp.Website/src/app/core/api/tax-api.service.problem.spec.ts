import { HttpErrorResponse } from '@angular/common/http';
import { toProblem } from './tax-api.service';

const problem = (status: number, error: unknown) =>
  toProblem(new HttpErrorResponse({ status, error }));

describe('toProblem', () => {
  it('shows the API message, not the object or the status title', () => {
    const result = problem(422, {
      title: 'Unprocessable Entity',
      errors: { Error: [{ message: 'Password must be at least 12 characters.', errorNumber: 0 }] },
    });
    expect(result.messages).toEqual(['Password must be at least 12 characters.']);
    expect(result.fields).toEqual({});
  });

  it('keeps field messages under the field name', () => {
    const result = problem(422, {
      title: 'Unprocessable Entity',
      errors: { EmployerName: [{ message: 'Type the employer.' }] },
    });
    expect(result.messages).toEqual([]);
    expect(result.fields).toEqual({ employerName: ['Type the employer.'] });
  });

  it('reads the message of a conflict', () => {
    const result = problem(409, { title: 'Conflict', errorMessage: 'That email is taken.' });
    expect(result.messages).toEqual(['That email is taken.']);
  });
});
