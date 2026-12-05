/**
 * Calendar dates as `YYYY-MM-DD` strings (TR-F14). They are never converted to a UTC `Date`,
 * which would shift them by a day in some time zones.
 */
export type IsoDate = string;

const pad = (value: number) => String(value).padStart(2, '0');

/** Today's date in the user's local time zone. */
export function localToday(now: Date = new Date()): IsoDate {
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}

/** Parses `YYYY-MM-DD` as a local calendar date (noon, so DST changes can't move it). */
export function parseIsoDate(date: IsoDate): Date {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(year ?? 1970, (month ?? 1) - 1, day ?? 1, 12);
}

export function addDays(date: IsoDate, days: number): IsoDate {
  const value = parseIsoDate(date);
  value.setDate(value.getDate() + days);
  return localToday(value);
}

export function daysBetween(from: IsoDate, to: IsoDate): number {
  return Math.round((parseIsoDate(to).getTime() - parseIsoDate(from).getTime()) / 86_400_000);
}

/** BR-T-11: due before today and not completed. */
export function isOverdue(dueDate: IsoDate, status: string, today: IsoDate): boolean {
  return status !== 'completed' && dueDate < today;
}
