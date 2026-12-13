import { useId, useState } from 'react'

const MONTH_NAMES = [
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
] as const

const MONTH_NAMES_GENITIVE = [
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
] as const

const WEEKDAY_LABELS = ['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Вс'] as const

type CalendarMonth = {
  year: number
  month: number
}

type ParsedDate = {
  year: number
  month: number
  day: number
}

type GuestCalendarProps = {
  windowDates: string[]
  selectedDate: string
  onSelectDate: (date: string) => void
}

function parseIsoDate(isoDate: string): ParsedDate {
  const [year, month, day] = isoDate.split('-').map(Number)
  return { year, month, day }
}

function collectMonths(firstDate: string, lastDate: string): CalendarMonth[] {
  const first = parseIsoDate(firstDate)
  const last = parseIsoDate(lastDate)
  const months: CalendarMonth[] = []

  let { year, month } = first
  while (year < last.year || (year === last.year && month <= last.month)) {
    months.push({ year, month })
    month += 1
    if (month > 12) {
      month = 1
      year += 1
    }
  }

  return months
}

function daysInMonth({ year, month }: CalendarMonth) {
  return new Date(Date.UTC(year, month, 0)).getUTCDate()
}

function mondayFirstWeekday({ year, month }: CalendarMonth) {
  return (new Date(Date.UTC(year, month - 1, 1)).getUTCDay() + 6) % 7
}

function formatIsoDate({ year, month, day }: ParsedDate) {
  return `${year}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`
}

function capitalize(value: string) {
  return value.charAt(0).toUpperCase() + value.slice(1)
}

export function GuestCalendar({
  windowDates,
  selectedDate,
  onSelectDate,
}: GuestCalendarProps) {
  const headingId = useId()
  const [monthOffset, setMonthOffset] = useState(0)
  const months = collectMonths(
    windowDates[0],
    windowDates[windowDates.length - 1],
  )
  const activeOffset = Math.min(monthOffset, months.length - 1)
  const currentMonth = months[activeOffset]
  const isFirstMonth = activeOffset === 0
  const isLastMonth = activeOffset === months.length - 1
  const windowDateSet = new Set(windowDates)
  const leadingBlanks = mondayFirstWeekday(currentMonth)
  const monthDays = daysInMonth(currentMonth)
  const cellCount = leadingBlanks + monthDays
  const trailingBlanks = (7 - (cellCount % 7)) % 7
  const monthTitle = `${capitalize(
    MONTH_NAMES[currentMonth.month - 1],
  )} ${currentMonth.year}`

  const days = Array.from({ length: monthDays }, (_, index) => {
    const day = index + 1
    const isoDate = formatIsoDate({
      year: currentMonth.year,
      month: currentMonth.month,
      day,
    })
    const isInWindow = windowDateSet.has(isoDate)

    return { day, isoDate, isInWindow }
  })

  return (
    <div className="guest-calendar">
      <div className="guest-calendar__header">
        <button
          className="guest-calendar__arrow"
          type="button"
          aria-label="Предыдущий месяц"
          disabled={isFirstMonth}
          onClick={() => setMonthOffset(activeOffset - 1)}
        >
          ‹
        </button>
        <h3 className="guest-calendar__title" id={headingId}>
          {monthTitle}
        </h3>
        <button
          className="guest-calendar__arrow"
          type="button"
          aria-label="Следующий месяц"
          disabled={isLastMonth}
          onClick={() => setMonthOffset(activeOffset + 1)}
        >
          ›
        </button>
      </div>

      <div className="guest-calendar__weekdays" aria-hidden="true">
        {WEEKDAY_LABELS.map((weekday) => (
          <span className="guest-calendar__weekday" key={weekday}>
            {weekday}
          </span>
        ))}
      </div>

      <div
        className="guest-calendar__grid"
        role="group"
        aria-labelledby={headingId}
      >
        {Array.from({ length: leadingBlanks }, (_, index) => (
          <span
            className="guest-calendar__blank"
            aria-hidden="true"
            key={`leading-${index}`}
          />
        ))}

        {days.map(({ day, isoDate, isInWindow }) => {
          const isToday = isoDate === windowDates[0]
          const isSelected = isoDate === selectedDate
          const parsedDate = parseIsoDate(isoDate)
          const classNames = ['guest-calendar__day']

          if (!isInWindow) {
            classNames.push('guest-calendar__day--inactive')
          }
          if (isToday) {
            classNames.push('guest-calendar__day--today')
          }
          if (isSelected) {
            classNames.push('guest-calendar__day--selected')
          }

          return (
            <button
              className={classNames.join(' ')}
              type="button"
              key={isoDate}
              disabled={!isInWindow}
              aria-label={`${day} ${
                MONTH_NAMES_GENITIVE[parsedDate.month - 1]
              } ${parsedDate.year}`}
              aria-current={isToday ? 'date' : undefined}
              aria-pressed={isSelected}
              onClick={() => onSelectDate(isoDate)}
            >
              {day}
            </button>
          )
        })}

        {Array.from({ length: trailingBlanks }, (_, index) => (
          <span
            className="guest-calendar__blank"
            aria-hidden="true"
            key={`trailing-${index}`}
          />
        ))}
      </div>
    </div>
  )
}
