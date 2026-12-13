export const MOSCOW_TIME_ZONE = 'Europe/Moscow'

export function browserTimeZone(): string {
  return Intl.DateTimeFormat().resolvedOptions().timeZone
}

export function formatTimeRange(
  start: string,
  end: string,
  timeZone: string,
): string {
  return `${formatTime(start, timeZone)}–${formatTime(end, timeZone)}`
}

function formatTime(moment: string, timeZone: string): string {
  return new Intl.DateTimeFormat('ru-RU', {
    timeZone,
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(new Date(moment))
}
