import type { AvailabilitySlot } from '../src/api/generated/call-calendar'

export const MOSCOW_TIME_ZONE = 'Europe/Moscow'

const MONTHS_NOMINATIVE = [
  'январь',
  'февраль',
  'март',
  'апрель',
  'май',
  'июнь',
  'июль',
  'август',
  'сентябрь',
  'октябрь',
  'ноябрь',
  'декабрь',
]

const MONTHS_GENITIVE = [
  'января',
  'февраля',
  'марта',
  'апреля',
  'мая',
  'июня',
  'июля',
  'августа',
  'сентября',
  'октября',
  'ноября',
  'декабря',
]

const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
  timeZone: MOSCOW_TIME_ZONE,
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
})

const timeFormatter = new Intl.DateTimeFormat('ru-RU', {
  timeZone: MOSCOW_TIME_ZONE,
  hour: '2-digit',
  minute: '2-digit',
  hour12: false,
})

function parseIsoDate(isoDate: string): [number, number, number] {
  const [year, month, day] = isoDate.split('-').map(Number)
  return [year, month, day]
}

/** Московская дата в том виде, в котором её показывает интерфейс: `15.12.2026`. */
export function moscowDateText(moment: string): string {
  return dateFormatter.format(new Date(moment))
}

/** Московский диапазон слота: `10:00–10:30`. */
export function moscowTimeRangeText(slot: AvailabilitySlot): string {
  return `${timeFormatter.format(new Date(slot.start))}\u2013${timeFormatter.format(
    new Date(slot.end),
  )}`
}

/** Заголовок месяца в календаре гостя: `Декабрь 2026`. */
export function calendarMonthTitle(isoDate: string): string {
  const [year, month] = parseIsoDate(isoDate)
  const monthName = MONTHS_NOMINATIVE[month - 1]

  return `${monthName.charAt(0).toUpperCase()}${monthName.slice(1)} ${year}`
}

/** Подпись дня в календаре гостя: `15 декабря 2026`. */
export function calendarDayLabel(isoDate: string): string {
  const [year, month, day] = parseIsoDate(isoDate)

  return `${day} ${MONTHS_GENITIVE[month - 1]} ${year}`
}

export function escapeRegExp(value: string): string {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}
