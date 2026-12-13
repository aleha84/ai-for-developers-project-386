import { useCallback, useEffect, useState } from 'react'
import {
  getBookingWindow,
  listMeetingTypes,
  type MeetingType,
  type getBookingWindowResponse,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'
import { GuestCalendar } from '../components/GuestCalendar'

type CatalogState =
  | { status: 'loading' }
  | { status: 'ready'; items: MeetingType[] }
  | { status: 'error' }

type WindowState =
  | { status: 'loading' }
  | { status: 'ready'; dates: string[] }
  | { status: 'error' }

function formatDuration(minutes: number) {
  return `${minutes} минут`
}

function toCatalogState(response: listMeetingTypesResponse): CatalogState {
  return response.status === 200
    ? { status: 'ready', items: response.data }
    : { status: 'error' }
}

function toWindowState(response: getBookingWindowResponse): WindowState {
  return response.status === 200
    ? { status: 'ready', dates: response.data }
    : { status: 'error' }
}

async function loadCatalogState(): Promise<CatalogState> {
  try {
    return toCatalogState(await listMeetingTypes())
  } catch {
    return { status: 'error' }
  }
}

async function loadWindowState(): Promise<WindowState> {
  try {
    return toWindowState(await getBookingWindow())
  } catch {
    return { status: 'error' }
  }
}

export function BookingPage() {
  const [catalogState, setCatalogState] = useState<CatalogState>({
    status: 'loading',
  })
  const [windowState, setWindowState] = useState<WindowState>({
    status: 'loading',
  })
  const [catalogReloadKey, setCatalogReloadKey] = useState(0)
  const [windowReloadKey, setWindowReloadKey] = useState(0)
  const [selectedTypeId, setSelectedTypeId] = useState<string | null>(null)
  const [selectedDate, setSelectedDate] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false

    void loadCatalogState().then((nextState) => {
      if (!cancelled) {
        setCatalogState(nextState)
      }
    })

    return () => {
      cancelled = true
    }
  }, [catalogReloadKey])

  const hasCatalogItems =
    catalogState.status === 'ready' && catalogState.items.length > 0

  useEffect(() => {
    if (!hasCatalogItems) {
      return
    }

    let cancelled = false

    void loadWindowState().then((nextState) => {
      if (cancelled) {
        return
      }

      setWindowState(nextState)
      if (nextState.status === 'ready' && nextState.dates.length > 0) {
        setSelectedDate((currentDate) =>
          currentDate && nextState.dates.includes(currentDate)
            ? currentDate
            : nextState.dates[0],
        )
      }
    })

    return () => {
      cancelled = true
    }
  }, [hasCatalogItems, windowReloadKey])

  const retryCatalog = useCallback(() => {
    setCatalogState({ status: 'loading' })
    setCatalogReloadKey((key) => key + 1)
  }, [])

  const retryWindow = useCallback(() => {
    setWindowState({ status: 'loading' })
    setWindowReloadKey((key) => key + 1)
  }, [])

  const selectedType =
    catalogState.status === 'ready'
      ? catalogState.items.find((item) => item.id === selectedTypeId) ?? null
      : null

  return (
    <main className="page">
      <h1>Запись на звонок</h1>

      {catalogState.status === 'loading' && (
        <p className="catalog-state" role="status">
          Загружаем типы встреч…
        </p>
      )}

      {catalogState.status === 'error' && (
        <div className="catalog-state catalog-state--error" role="alert">
          <p>Не удалось загрузить типы встреч.</p>
          <button
            className="button button--ghost"
            type="button"
            onClick={retryCatalog}
          >
            Повторить
          </button>
        </div>
      )}

      {catalogState.status === 'ready' &&
        catalogState.items.length === 0 && (
          <div className="catalog-state">
            <p className="stub__badge">Пока нет доступных типов встреч.</p>
            <p>Владелец ещё не создал ни одного типа.</p>
          </div>
        )}

      {catalogState.status === 'ready' && catalogState.items.length > 0 && (
        <section aria-labelledby="meeting-types-heading">
          <h2 id="meeting-types-heading">Выберите тип встречи</h2>
          <ul className="meeting-types">
            {catalogState.items.map((meetingType) => {
              const isSelected = meetingType.id === selectedTypeId
              const classNames = ['meeting-type', 'meeting-type--selectable']

              if (isSelected) {
                classNames.push('meeting-type--selected')
              }

              return (
                <li key={meetingType.id}>
                  <button
                    className={classNames.join(' ')}
                    type="button"
                    aria-pressed={isSelected}
                    onClick={() => setSelectedTypeId(meetingType.id)}
                  >
                    <span className="meeting-type__title">
                      {meetingType.title}
                    </span>
                    <span className="meeting-type__duration">
                      {formatDuration(meetingType.durationMinutes)}
                    </span>
                    {meetingType.description && (
                      <span className="meeting-type__description">
                        {meetingType.description}
                      </span>
                    )}
                  </button>
                </li>
              )
            })}
          </ul>

          {selectedType === null && (
            <p className="booking-hint">
              Выберите тип встречи, чтобы увидеть календарь.
            </p>
          )}

          {selectedType !== null && (
            <section
              className="booking-calendar"
              aria-labelledby="guest-calendar-heading"
            >
              <h2 id="guest-calendar-heading">Календарь гостя</h2>

              {windowState.status === 'loading' && (
                <p className="catalog-state" role="status">
                  Загружаем окно записи…
                </p>
              )}

              {windowState.status === 'error' && (
                <div
                  className="catalog-state catalog-state--error"
                  role="alert"
                >
                  <p>Не удалось загрузить окно записи.</p>
                  <button
                    className="button button--ghost"
                    type="button"
                    onClick={retryWindow}
                  >
                    Повторить
                  </button>
                </div>
              )}

              {windowState.status === 'ready' &&
                windowState.dates.length > 0 &&
                selectedDate !== null && (
                  <GuestCalendar
                    key={`${windowState.dates[0]}:${
                      windowState.dates[windowState.dates.length - 1]
                    }`}
                    windowDates={windowState.dates}
                    selectedDate={selectedDate}
                    onSelectDate={setSelectedDate}
                  />
                )}
            </section>
          )}
        </section>
      )}
    </main>
  )
}
