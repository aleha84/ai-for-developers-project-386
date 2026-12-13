import { useCallback, useEffect, useState } from 'react'
import {
  listAdminBookings,
  type BookingResponse,
  type MeetingType,
  type listAdminBookingsResponse,
} from '../api/generated/call-calendar'
import {
  MOSCOW_TIME_ZONE,
  formatDateKey,
  formatTimeRange,
  formatWeekdayDate,
} from '../lib/time'

type BookingsState =
  | { status: 'loading' }
  | { status: 'ready'; items: BookingResponse[]; loadedAt: number }
  | { status: 'error' }

type Tab = 'upcoming' | 'past'

type BookingMoment = 'upcoming' | 'current' | 'past'

type DayGroup = {
  key: string
  heading: string
  items: BookingResponse[]
}

const DAY_MS = 24 * 60 * 60 * 1000

const UNAVAILABLE_TYPE_TITLE = 'Тип встречи недоступен'
const UPCOMING_EMPTY =
  'Предстоящих записей нет. Записи появятся здесь, когда гость забронирует время.'
const PAST_EMPTY = 'Прошедших записей пока нет.'

function toBookingsState(
  response: listAdminBookingsResponse,
): BookingsState {
  return response.status === 200
    ? { status: 'ready', items: response.data, loadedAt: Date.now() }
    : { status: 'error' }
}

async function loadBookingsState(): Promise<BookingsState> {
  try {
    return toBookingsState(await listAdminBookings())
  } catch {
    return { status: 'error' }
  }
}

function startTimestamp(booking: BookingResponse) {
  return new Date(booking.start).getTime()
}

function classify(booking: BookingResponse, now: number): BookingMoment {
  const start = startTimestamp(booking)
  const end = new Date(booking.end).getTime()

  if (end <= now) {
    return 'past'
  }

  return start <= now ? 'current' : 'upcoming'
}

function groupByMoscowDay(
  items: BookingResponse[],
  now: number,
): DayGroup[] {
  const todayKey = formatDateKey(now, MOSCOW_TIME_ZONE)
  const tomorrowKey = formatDateKey(now + DAY_MS, MOSCOW_TIME_ZONE)
  const groups: DayGroup[] = []

  for (const item of items) {
    const key = formatDateKey(item.start, MOSCOW_TIME_ZONE)
    const heading =
      key === todayKey
        ? 'Сегодня'
        : key === tomorrowKey
          ? 'Завтра'
          : formatWeekdayDate(item.start, MOSCOW_TIME_ZONE)
    const group = groups.at(-1)

    if (group?.key === key) {
      group.items.push(item)
    } else {
      groups.push({ key, heading, items: [item] })
    }
  }

  return groups
}

export function AdminBookings({ catalog }: { catalog: MeetingType[] | null }) {
  const [state, setState] = useState<BookingsState>({ status: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)
  const [tab, setTab] = useState<Tab>('upcoming')

  useEffect(() => {
    let cancelled = false

    void loadBookingsState().then((nextState) => {
      if (!cancelled) {
        setState(nextState)
      }
    })

    return () => {
      cancelled = true
    }
  }, [reloadKey])

  const refresh = useCallback(() => {
    setState({ status: 'loading' })
    setReloadKey((key) => key + 1)
  }, [])

  // ADR 0013: состояние пересчитывается при рендере и по кнопке «Обновить».
  // Oxlint `react/purity` запрещает читать часы в рендере, поэтому «сейчас»
  // берётся из момента загрузки ответа: при каждом fetch, в том числе по
  // «Обновить», снимок обновляется вместе с данными.
  const now = state.status === 'ready' ? state.loadedAt : 0
  const items = state.status === 'ready' ? state.items : []
  const upcomingItems = items
    .filter((item) => classify(item, now) !== 'past')
    .sort((left, right) => startTimestamp(left) - startTimestamp(right))
  const pastItems = items
    .filter((item) => classify(item, now) === 'past')
    .sort((left, right) => startTimestamp(right) - startTimestamp(left))
  const visibleItems = tab === 'upcoming' ? upcomingItems : pastItems
  const groups = groupByMoscowDay(visibleItems, now)
  const titles = new Map(
    (catalog ?? []).map((meetingType) => [meetingType.id, meetingType.title]),
  )

  return (
    <section className="admin-section" aria-labelledby="bookings-heading">
      <div className="admin-section__header">
        <h2 id="bookings-heading">Записи</h2>
        <button
          className="button button--ghost"
          type="button"
          onClick={refresh}
          disabled={state.status === 'loading'}
        >
          Обновить
        </button>
      </div>

      <div className="booking-tabs" role="group" aria-label="Записи">
        <button
          className="booking-tab"
          type="button"
          aria-pressed={tab === 'upcoming'}
          onClick={() => setTab('upcoming')}
        >
          Предстоящие · {upcomingItems.length}
        </button>
        <button
          className="booking-tab"
          type="button"
          aria-pressed={tab === 'past'}
          onClick={() => setTab('past')}
        >
          Прошедшие · {pastItems.length}
        </button>
      </div>

      {state.status === 'loading' && (
        <p className="catalog-state" role="status">
          Загружаем записи…
        </p>
      )}

      {state.status === 'error' && (
        <div className="catalog-state catalog-state--error" role="alert">
          <p>Не удалось загрузить записи.</p>
          <button className="button button--ghost" type="button" onClick={refresh}>
            Повторить
          </button>
        </div>
      )}

      {state.status === 'ready' && visibleItems.length === 0 && (
        <p className="catalog-state">
          {tab === 'upcoming' ? UPCOMING_EMPTY : PAST_EMPTY}
        </p>
      )}

      {state.status === 'ready' &&
        groups.map((group) => (
          <section className="booking-day" key={group.key}>
            <h3 className="booking-day__heading">{group.heading}</h3>
            <ul className="booking-list">
              {group.items.map((item) => {
                const moment = classify(item, now)
                const classNames = ['booking-row']

                if (moment === 'current') {
                  classNames.push('booking-row--current')
                } else if (moment === 'past') {
                  classNames.push('booking-row--past')
                }

                return (
                  <li className={classNames.join(' ')} key={item.id}>
                    <div className="booking-row__time">
                      <span className="booking-row__range">
                        {formatTimeRange(item.start, item.end, MOSCOW_TIME_ZONE)}
                      </span>
                      {moment === 'current' && (
                        <span className="booking-row__badge booking-row__badge--current">
                          Идёт сейчас
                        </span>
                      )}
                      {moment === 'past' && (
                        <span className="booking-row__badge">Прошла</span>
                      )}
                    </div>
                    <p className="booking-row__type">
                      {titles.get(item.meetingTypeId) ?? UNAVAILABLE_TYPE_TITLE}
                    </p>
                    <p className="booking-row__guest">{item.name}</p>
                    <a
                      className="booking-row__email"
                      href={`mailto:${item.email}`}
                    >
                      {item.email}
                    </a>
                  </li>
                )
              })}
            </ul>
          </section>
        ))}
    </section>
  )
}
