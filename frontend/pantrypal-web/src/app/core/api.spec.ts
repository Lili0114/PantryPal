import { HttpErrorResponse } from '@angular/common/http';
import { errorMessage } from './api';

describe('API error feedback', () => {
  it('explains an unreachable local API', () => expect(errorMessage(new HttpErrorResponse({ status: 0 }))).toContain('scripts/dev.sh'));
  it('preserves safe backend validation messages', () => expect(errorMessage(new HttpErrorResponse({ status: 400, error: { detail: 'Not enough usable stock.' } }))).toBe('Not enough usable stock.'));
  it('handles rate limits', () => expect(errorMessage(new HttpErrorResponse({ status: 429 }))).toContain('wait a minute'));
  it('includes Docker startup guidance', () => expect(errorMessage(new HttpErrorResponse({ status: 502 }))).toContain('Docker Compose'));
  it('preserves provider-disabled details', () => expect(errorMessage(new HttpErrorResponse({ status: 503, error: { detail: 'AI is off.' } }))).toBe('AI is off.'));
});
