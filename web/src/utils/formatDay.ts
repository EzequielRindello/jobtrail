// "Nov 23, 2026" for a plain yyyy-mm-dd day, built as a local date so it never shifts a day.
export function formatDay(day: string) {
  const [year, month, date] = day.split('-').map(Number);
  return new Date(year, month - 1, date).toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  });
}
