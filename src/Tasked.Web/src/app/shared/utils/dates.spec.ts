import { addDays, daysBetween, isOverdue, localToday } from './dates';

describe('dates (TR-F14)', () => {
  it('localToday uses the local calendar date, not UTC', () => {
    // 23:30 local on 5 Dec is the 5th locally, whatever the UTC date is.
    expect(localToday(new Date(2026, 11, 5, 23, 30))).toBe('2026-12-05');
    expect(localToday(new Date(2026, 0, 9, 0, 5))).toBe('2026-01-09');
  });

  it('addDays crosses month and year ends without time-zone drift', () => {
    expect(addDays('2026-12-30', 3)).toBe('2027-01-02');
    expect(addDays('2026-03-01', -1)).toBe('2026-02-28');
  });

  it('daysBetween counts calendar days', () => {
    expect(daysBetween('2026-12-05', '2026-12-08')).toBe(3);
    expect(daysBetween('2026-12-05', '2026-12-01')).toBe(-4);
  });

  it('BR-T-11 a task is overdue only when due before today and not completed', () => {
    expect(isOverdue('2026-12-04', 'inProgress', '2026-12-05')).toBe(true);
    expect(isOverdue('2026-12-04', 'completed', '2026-12-05')).toBe(false);
    expect(isOverdue('2026-12-05', 'notStarted', '2026-12-05')).toBe(false);
  });
});
