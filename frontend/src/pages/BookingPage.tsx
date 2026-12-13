import {
  useCallback,
  useEffect,
  useState,
  type FormEvent,
  type ReactNode,
} from 'react'
import {
  createBooking,
  getAvailability,
  getBookingWindow,
  listMeetingTypes,
  type AvailabilitySlot,
  type BookingResponse,
  type MeetingType,
  type createBookingResponse,
  type getAvailabilityResponse,
  type getBookingWindowResponse,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'
import { GuestCalendar } from '../components/GuestCalendar'
import {
  MOSCOW_TIME_ZONE,
  browserTimeZone,
  formatDate,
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

type FieldName = 'name' | 'email'

type FieldErrors = Partial<Record<FieldName, string>>

const SLOT_SKELETON_ITEMS = 6
const MINIMUM_SUBMIT_MS = 500
const MAX_NAME_LENGTH = 100
const MAX_EMAIL_LENGTH = 200

const FIELD_MESSAGES = {
  name: 'Имя: от 2 до 100 символов.',
  emailRequired: 'Email: обязательное поле.',
  email: 'Email: некорректный адрес.',
} as const

const SLOT_UNAVAILABLE_MESSAGE = 'Слот больше недоступен'
const MEETING_TYPE_DELETED_MESSAGE =
  'Тип встречи больше не доступен. Выберите другой.'
const FALLBACK_ERROR = 'Не удалось создать запись. Попробуйте ещё раз.'
const NETWORK_ERROR =
  'Не удалось связаться с сервером. Проверьте подключение и попробуйте ещё раз.'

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

function isEmailValid(email: string): boolean {
  if ([...email].some((character) => character.trim() === '')) {
    return false
  }

  const atIndex = email.indexOf('@')
  if (atIndex <= 0 || atIndex !== email.lastIndexOf('@')) {
    return false
  }

  const domain = email.slice(atIndex + 1)

  return domain.length > 0 && domain.includes('.')
}

function validateFields(name: string, email: string): FieldErrors {
  const errors: FieldErrors = {}
  const trimmedName = name.trim()
  const trimmedEmail = email.trim()

  if (trimmedName.length < 2 || trimmedName.length > MAX_NAME_LENGTH) {
    errors.name = FIELD_MESSAGES.name
  }

  if (trimmedEmail === '') {
    errors.email = FIELD_MESSAGES.emailRequired
  } else if (
    trimmedEmail.length > MAX_EMAIL_LENGTH ||
    !isEmailValid(trimmedEmail)
  ) {
    errors.email = FIELD_MESSAGES.email
  }

  return errors
}

function waitForMinimumSubmit(startedAt: number) {
  const remaining = MINIMUM_SUBMIT_MS - (Date.now() - startedAt)

  return remaining > 0
    ? new Promise((resolve) => setTimeout(resolve, remaining))
    : Promise.resolve()
}

function problemDetail(data: { detail?: string }) {
  const detail = data.detail?.trim()

  return detail ? detail : undefined
}

function bookingFieldErrors(response: createBookingResponse): {
  fieldErrors: FieldErrors
  generalMessages: string[]
} {
  if (
    response.status !== 400 ||
    !('errors' in response.data) ||
    !response.data.errors
  ) {
    return { fieldErrors: {}, generalMessages: [] }
  }

  const fieldErrors: FieldErrors = {}
  const generalMessages: string[] = []

  for (const error of response.data.errors) {
    if (error.field === 'name' || error.field === 'email') {
      fieldErrors[error.field] = error.message
    } else {
      generalMessages.push(error.message)
    }
  }

  return { fieldErrors, generalMessages }
}

function ConfirmationRow({
  term,
  children,
}: {
  term: string
  children: ReactNode
}) {
  return (
    <>
      <dt>{term}</dt>
      <dd>{children}</dd>
    </>
  )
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
  const [guestName, setGuestName] = useState('')
  const [guestEmail, setGuestEmail] = useState('')
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [bookingError, setBookingError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [confirmedBooking, setConfirmedBooking] = useState<BookingResponse | null>(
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
    setBookingError(null)
    setSelectedTypeId(meetingTypeId)
  }, [])

  const selectSlot = useCallback((slot: AvailabilitySlot) => {
    setBookingError(null)
    setSelectedSlot((currentSlot) =>
      currentSlot?.start === slot.start ? null : slot,
    )
  }, [])

  const changeName = useCallback((value: string) => {
    setGuestName(value)
    setFieldErrors((current) =>
      current.name === undefined ? current : { ...current, name: undefined },
    )
  }, [])

  const changeEmail = useCallback((value: string) => {
    setGuestEmail(value)
    setFieldErrors((current) =>
      current.email === undefined ? current : { ...current, email: undefined },
    )
  }, [])

  const bookAgain = useCallback(() => {
    setConfirmedBooking(null)
    setSelectedSlot(null)
    setSlotsReloadKey((key) => key + 1)
  }, [])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (submitting || selectedSlot === null || selectedType === null) {
      return
    }

    setBookingError(null)
    const errors = validateFields(guestName, guestEmail)
    setFieldErrors(errors)

    if (Object.keys(errors).length > 0) {
      return
    }

    const startedAt = Date.now()
    setSubmitting(true)

    try {
      const response = await createBooking({
        typeId: selectedType.id,
        start: selectedSlot.start,
        name: guestName.trim(),
        email: guestEmail.trim(),
      })

      await waitForMinimumSubmit(startedAt)

      if (response.status === 201) {
        setGuestName('')
        setGuestEmail('')
        setFieldErrors({})
        setSelectedSlot(null)
        setConfirmedBooking(response.data)
        setSlotsReloadKey((key) => key + 1)
        return
      }

      if (response.status === 409) {
        if (response.data.code === 'slot_unavailable') {
          setBookingError(SLOT_UNAVAILABLE_MESSAGE)
          setSelectedSlot(null)
          setSlotsReloadKey((key) => key + 1)
          return
        }

        setBookingError(null)
        setAvailabilityNotice(MEETING_TYPE_DELETED_MESSAGE)
        setSelectedTypeId(null)
        setSelectedSlot(null)
        setSlotsSnapshot(null)
        setCatalogReloadKey((key) => key + 1)
        return
      }

      if (response.status === 400) {
        const { fieldErrors: nextFieldErrors, generalMessages } =
          bookingFieldErrors(response)

        setFieldErrors(nextFieldErrors)

        if (generalMessages.length > 0) {
          setBookingError(generalMessages.join(' '))
        } else if (Object.keys(nextFieldErrors).length === 0) {
          setBookingError(problemDetail(response.data) ?? FALLBACK_ERROR)
        }

        return
      }

      setBookingError(problemDetail(response.data) ?? FALLBACK_ERROR)
    } catch {
      await waitForMinimumSubmit(startedAt)
      setBookingError(NETWORK_ERROR)
    } finally {
      setSubmitting(false)
    }
  }

  const guestTimeZone = browserTimeZone()
  const showsLocalTime = guestTimeZone !== MOSCOW_TIME_ZONE
  const hasWindow = windowState.status === 'ready' && selectedDate !== null
  const confirmedTypeTitle =
    confirmedBooking === null
      ? null
      : (catalogState.status === 'ready'
          ? (catalogState.items.find(
              (item) => item.id === confirmedBooking.meetingTypeId,
            )?.title ?? 'Тип встречи недоступен')
          : 'Тип встречи недоступен')
  const confirmedMoscowDate =
    confirmedBooking === null
      ? null
      : formatDate(confirmedBooking.start, MOSCOW_TIME_ZONE)
  const confirmedLocalDate =
    confirmedBooking === null
      ? null
      : formatDate(confirmedBooking.start, guestTimeZone)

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

                  {bookingError !== null && (
                    <div className="form-error" role="alert">
                      {bookingError}
                    </div>
                  )}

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
                                onClick={() => selectSlot(slot)}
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

                  {slotsState.status === 'ready' &&
                    slotsState.slots.length > 0 &&
                    confirmedBooking === null && (
                      <form
                        className="booking-form"
                        aria-labelledby="booking-form-heading"
                        onSubmit={handleSubmit}
                        noValidate
                      >
                        <h2 id="booking-form-heading">Ваши данные</h2>

                        <div className="form-field">
                          <label htmlFor="booking-name">Имя</label>
                          <input
                            id="booking-name"
                            type="text"
                            autoComplete="name"
                            maxLength={MAX_NAME_LENGTH}
                            value={guestName}
                            disabled={submitting}
                            aria-invalid={fieldErrors.name ? true : undefined}
                            aria-describedby={
                              fieldErrors.name ? 'booking-name-error' : undefined
                            }
                            onChange={(event) => changeName(event.target.value)}
                          />
                          {fieldErrors.name && (
                            <p className="form-field__error" id="booking-name-error">
                              {fieldErrors.name}
                            </p>
                          )}
                        </div>

                        <div className="form-field">
                          <label htmlFor="booking-email">Email</label>
                          <input
                            id="booking-email"
                            type="email"
                            autoComplete="email"
                            maxLength={MAX_EMAIL_LENGTH}
                            value={guestEmail}
                            disabled={submitting}
                            aria-invalid={fieldErrors.email ? true : undefined}
                            aria-describedby={
                              fieldErrors.email
                                ? 'booking-email-error'
                                : undefined
                            }
                            onChange={(event) => changeEmail(event.target.value)}
                          />
                          {fieldErrors.email && (
                            <p className="form-field__error" id="booking-email-error">
                              {fieldErrors.email}
                            </p>
                          )}
                        </div>

                        <button
                          className="button"
                          type="submit"
                          disabled={submitting || selectedSlot === null}
                        >
                          {submitting ? 'Записываемся…' : 'Записаться'}
                        </button>
                      </form>
                    )}

                  {confirmedBooking !== null && confirmedTypeTitle !== null && (
                    <section
                      className="booking-confirmation"
                      aria-labelledby="booking-confirmation-heading"
                    >
                      <h2 id="booking-confirmation-heading">Вы записаны</h2>

                      <dl className="booking-confirmation__details">
                        <ConfirmationRow term="Тип встречи">
                          {confirmedTypeTitle}
                        </ConfirmationRow>
                        <ConfirmationRow term="Дата и время">
                          {confirmedMoscowDate}, по Москве{' '}
                          {formatTimeRange(
                            confirmedBooking.start,
                            confirmedBooking.end,
                            MOSCOW_TIME_ZONE,
                          )}
                          {showsLocalTime && (
                            <span className="booking-confirmation__local-time">
                              {' '}
                              (по вашему времени
                              {confirmedLocalDate === confirmedMoscowDate
                                ? ''
                                : ` ${confirmedLocalDate},`}{' '}
                              {formatTimeRange(
                                confirmedBooking.start,
                                confirmedBooking.end,
                                guestTimeZone,
                              )}
                              )
                            </span>
                          )}
                        </ConfirmationRow>
                        <ConfirmationRow term="Имя">
                          {confirmedBooking.name}
                        </ConfirmationRow>
                        <ConfirmationRow term="Email">
                          {confirmedBooking.email}
                        </ConfirmationRow>
                      </dl>

                      <div className="booking-confirmation__actions">
                        <button
                          className="button"
                          type="button"
                          onClick={bookAgain}
                        >
                          Записаться ещё
                        </button>
                        <a className="button button--ghost" href="/">
                          На главную
                        </a>
                      </div>
                    </section>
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
