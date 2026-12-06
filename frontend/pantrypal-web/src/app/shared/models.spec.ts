import { addDays, foodEmoji, localDate } from './models';

describe('local date helpers', () => {
  it('formats a calendar date without a UTC conversion', () => expect(localDate(new Date(2026, 11, 1, 23, 30))).toBe('2026-12-01'));
  it('crosses month boundaries', () => expect(addDays('2026-12-31', 1)).toBe('2027-01-01'));
  it('crosses daylight saving dates by calendar day', () => expect(addDays('2026-03-28', 1)).toBe('2026-03-29'));
  it('supports a previous week', () => expect(addDays('2026-12-01', -7)).toBe('2026-11-24'));
});
describe('food presentation', () => {
  it('uses a stable local icon for spinach', () => expect(foodEmoji('Baby spinach')).toBe('🥬'));
  it('has an ingredient fallback', () => expect(foodEmoji('Something unfamiliar')).toBe('🫙'));
});
