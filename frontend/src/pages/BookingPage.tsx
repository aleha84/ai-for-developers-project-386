import { useCallback, useEffect, useState } from 'react'
import {
  getAvailability,
  getBookingWindow,
  listMeetingTypes,
  type AvailabilitySlot,
  type MeetingType,
  type getAvailabilityResponse,
  type getBookingWindowResponse,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'
import { GuestCalendar } from '../components/GuestCalendar'
import {
  MOSCOW_TIME_ZONE,
  browserTimeZone,
  formatTimeRange,
} from '../lib/time'

type CatalogState =
  | { status: 'loading' }
  | { status: 'ready'; items: MeetingType[] }
  | { status: 'error' }

type WindowState =
  | { status: 'loading' }
  | { status: 'ready'; dates: string[] }
  | { status: 'error' }

type SlotsState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'ready'; slots: AvailabilitySlot[] }
  | { status: 'error' }

type SlotsLoadResult =
  | { status: 'ok'; slots: AvailabilitySlot[] }
  | { status: 'type-unavailable' }
  | { status: 'error' }

type SlotsSnapshot = {
  key: string
  result: SlotsLoadResult
}

const SLOT_SKELETON_ITEMS = 6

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

async function loadSlots(
  meetingTypeId: string,
  date: string,
): Promise<SlotsLoadResult> {
  try {
    return toSlotsLoadResult(await getAvailability({ meetingTypeId, date }))
  } catch {
    return { status: 'error' }
  }
}

function toSlotsLoadResult(response: getAvailabilityResponse): SlotsLoadResult {
  if (response.status === 200) {
    return { status: 'ok', slots: response.data }
  }

  if (
    response.status === 404 &&
    response.data.code === 'meeting_type_not_found'
  ) {
    return { status: 'type-unavailable' }
  }

  return { status: 'error' }
}

function toSlotsState(
  slotsKey: string | null,
  snapshot: SlotsSnapshot | null,
): SlotsState {
  if (slotsKey === null) {
    return { status: 'idle' }
  }

  if (snapshot === null || snapshot.key !== slotsKey) {
    return { status: 'loading' }
  }

  return snapshot.result.status === 'ok'
    ? { status: 'ready', slots: snapshot.result.slots }
    : { status: 'error' }
}

export function BookingPage() {
  const [catalogState, setCatalogState] = useState<CatalogState>({
    status: 'loading',
  })
  const [windowState, setWindowState] = useState<WindowState>({
    status: 'loading',
  })
  const [slotsSnapshot, setSlotsSnapshot] = useState<SlotsSnapshot | null>(null)
  const [catalogReloadKey, setCatalogReloadKey] = useState(0)
  const [windowReloadKey, setWindowReloadKey] = useState(0)
  const [slotsReloadKey, setSlotsReloadKey] = useState(0)
  const [selectedTypeId, setSelectedTypeId] = useState<string | null>(null)
  const [selectedDate, setSelectedDate] = useState<string | null>(null)
  const [selectedSlot, setSelectedSlot] = useState<AvailabilitySlot | null>(
    null,
  )
  const [availabilityNotice, setAvailabilityNotice] = useState<string | null>(
    null,
  )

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

  const selectedType =
    catalogState.status === 'ready'
      ? catalogState.items.find((item) => item.id === selectedTypeId) ?? null
      : null
  const activeTypeId = selectedType?.id ?? null
  const activeDate = selectedDate

  const slotsKey =
    activeTypeId !== null && activeDate !== null
      ? `${activeTypeId}:${activeDate}:${slotsReloadKey}`
      : null
  const slotsState = toSlotsState(slotsKey, slotsSnapshot)

  useEffect(() => {
    if (activeTypeId === null || activeDate === null) {
      return
    }

    let cancelled = false
    const key = `${activeTypeId}:${activeDate}:${slotsReloadKey}`

    void loadSlots(activeTypeId, activeDate).then((result) => {
      if (cancelled) {
        return
      }

      if (result.status === 'type-unavailable') {
        setSlotsSnapshot(null)
        setSelectedSlot(null)
        setSelectedTypeId(null)
        setAvailabilityNotice(
          'Тип встречи больше не доступен. Выберите другой.',
        )
        setCatalogReloadKey((requestKey) => requestKey + 1)
        return
      }

      setSlotsSnapshot({ key, result })

      if (result.status === 'ok') {
        setSelectedSlot((currentSlot) =>
          currentSlot === null
            ? null
            : (result.slots.find((slot) => slot.start === currentSlot.start) ??
              null),
        )
      }
    })

    return () => {
      cancelled = true
    }
  }, [activeTypeId, activeDate, slotsReloadKey])

  useEffect(() => {
    if (activeTypeId === null || activeDate === null) {
      return
    }

    const refreshSlots = () => {
      setSlotsReloadKey((key) => key + 1)
    }
    const refreshOnVisible = () => {
      if (document.visibilityState === 'visible') {
        refreshSlots()
      }
    }

    window.addEventListener('focus', refreshSlots)
    document.addEventListener('visibilitychange', refreshOnVisible)

    return () => {
      window.removeEventListener('focus', refreshSlots)
      document.removeEventListener('visibilitychange', refreshOnVisible)
    }
  }, [activeTypeId, activeDate])

  const retryCatalog = useCallback(() => {
    setCatalogState({ status: 'loading' })
    setCatalogReloadKey((key) => key + 1)
  }, [])

  const retryWindow = useCallback(() => {
    setWindowState({ status: 'loading' })
    setWindowReloadKey((key) => key + 1)
  }, [])

  const retrySlots = useCallback(() => {
    setSlotsReloadKey((key) => key + 1)
  }, [])

  const selectMeetingType = useCallback((meetingTypeId: string) => {
    setAvailabilityNotice(null)
    setSelectedTypeId(meetingTypeId)
  }, [])

  const guestTimeZone = browserTimeZone()
  const showsLocalTime = guestTimeZone !== MOSCOW_TIME_ZONE
  const hasWindow = windowState.status === 'ready' && selectedDate !== null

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

          {availabilityNotice !== null && (
            <p className="booking-notice" role="status">
              {availabilityNotice}
            </p>
          )}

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
                    onClick={() => selectMeetingType(meetingType.id)}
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

              {hasWindow && selectedDate !== null && (
                <GuestCalendar
                  key={`${windowState.dates[0]}:${
                    windowState.dates[windowState.dates.length - 1]
                  }`}
                  windowDates={windowState.dates}
                  selectedDate={selectedDate}
                  onSelectDate={setSelectedDate}
                />
              )}

              {hasWindow && selectedDate !== null && (
                <section
                  className="slot-picker"
                  aria-labelledby="slot-picker-heading"
                >
                  <h2 id="slot-picker-heading">Свободные слоты</h2>

                  {slotsState.status === 'loading' && (
                    <div className="slot-skeleton" role="status">
                      <span className="visually-hidden">Загружаем слоты…</span>
                      {Array.from(
                        { length: SLOT_SKELETON_ITEMS },
                        (_, index) => (
                          <span
                            className="slot-skeleton__item"
                            aria-hidden="true"
                            key={`slot-skeleton-${index}`}
                          />
                        ),
                      )}
                    </div>
                  )}

                  {slotsState.status === 'error' && (
                    <div
                      className="catalog-state catalog-state--error"
                      role="alert"
                    >
                      <p>Не удалось загрузить слоты.</p>
                      <button
                        className="button button--ghost"
                        type="button"
                        onClick={retrySlots}
                      >
                        Повторить
                      </button>
                    </div>
                  )}

                  {slotsState.status === 'ready' &&
                    slotsState.slots.length === 0 && (
                      <p className="slot-picker__empty">
                        На этот день свободных слотов нет. Выберите другую дату.
                      </p>
                    )}

                  {slotsState.status === 'ready' &&
                    slotsState.slots.length > 0 && (
                      <ul className="slot-grid">
                        {slotsState.slots.map((slot) => {
                          const isSelected = selectedSlot?.start === slot.start
                          const classNames = ['slot']

                          if (isSelected) {
                            classNames.push('slot--selected')
                          }

                          return (
                            <li key={slot.start}>
                              <button
                                className={classNames.join(' ')}
                                type="button"
                                aria-pressed={isSelected}
                                onClick={() =>
                                  setSelectedSlot(isSelected ? null : slot)
                                }
                              >
                                <span className="slot__range">
                                  {formatTimeRange(
                                    slot.start,
                                    slot.end,
                                    MOSCOW_TIME_ZONE,
                                  )}
                                </span>
                                {showsLocalTime && (
                                  <span className="slot__local-time">
                                    по вашему времени{' '}
                                    {formatTimeRange(
                                      slot.start,
                                      slot.end,
                                      guestTimeZone,
                                    )}
                                  </span>
                                )}
                              </button>
                            </li>
                          )
                        })}
                      </ul>
                    )}
                </section>
              )}
            </section>
          )}
        </section>
      )}
    </main>
  )
}
