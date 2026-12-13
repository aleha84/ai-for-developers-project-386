import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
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
import { BookingPage } from './BookingPage'

const timeZoneState = vi.hoisted(() => ({ browser: 'Europe/Moscow' }))

vi.mock('../lib/time', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../lib/time')>()
  return { ...actual, browserTimeZone: () => timeZoneState.browser }
})

vi.mock('../api/generated/call-calendar', () => ({
  getAvailability: vi.fn(),
  getBookingWindow: vi.fn(),
  listMeetingTypes: vi.fn(),
}))

const mockedListMeetingTypes = vi.mocked(listMeetingTypes)
const mockedGetBookingWindow = vi.mocked(getBookingWindow)
const mockedGetAvailability = vi.mocked(getAvailability)

const consultation: MeetingType = {
  id: '0b2c5f1e-1a2b-4c3d-8e9f-0123456789ab',
  title: 'Консультация',
  durationMinutes: 30,
  description: 'Разберём задачу и наметим шаги.',
}

const interview: MeetingType = {
  id: '7d8e9f00-1a2b-4c3d-8e9f-0123456789ab',
  title: 'Собеседование',
  durationMinutes: 60,
}

const windowDates = [
  '2026-12-20',
  '2026-12-21',
  '2026-12-22',
  '2026-12-23',
  '2026-12-24',
  '2026-12-25',
  '2026-12-26',
  '2026-12-27',
  '2026-12-28',
  '2026-12-29',
  '2026-12-30',
  '2026-12-31',
  '2027-01-01',
  '2027-01-02',
]

function catalogResponse(items: MeetingType[]): listMeetingTypesResponse {
  return {
    data: items,
    status: 200,
    headers: new Headers(),
  }
}

function catalogErrorResponse(): listMeetingTypesResponse {
  return {
    data: {
      type: '/problems/internal_error',
      title: 'Внутренняя ошибка сервера',
      status: 500,
      detail: 'Произошла непредвиденная ошибка.',
      instance: '/api/meeting-types',
      traceId: '0123456789abcdef0123456789abcdef',
      code: 'internal_error',
    },
    status: 500,
    headers: new Headers(),
  }
}

function windowResponse(
  dates: string[] = windowDates,
): getBookingWindowResponse {
  return {
    data: dates,
    status: 200,
    headers: new Headers(),
  }
}

function windowErrorResponse(): getBookingWindowResponse {
  return {
    data: {
      type: '/problems/internal_error',
      title: 'Внутренняя ошибка сервера',
      status: 500,
      detail: 'Произошла непредвиденная ошибка.',
      instance: '/api/booking-window',
      traceId: '0123456789abcdef0123456789abcdef',
      code: 'internal_error',
    },
    status: 500,
    headers: new Headers(),
  }
}

const daySlots: AvailabilitySlot[] = [
  { start: '2026-12-20T07:00:00Z', end: '2026-12-20T07:30:00Z' },
  { start: '2026-12-20T07:30:00Z', end: '2026-12-20T08:00:00Z' },
]

function availabilityResponse(
  slots: AvailabilitySlot[],
): getAvailabilityResponse {
  return {
    data: slots,
    status: 200,
    headers: new Headers(),
  }
}

function availabilityErrorResponse(): getAvailabilityResponse {
  return {
    data: {
      type: '/problems/internal_error',
      title: 'Внутренняя ошибка сервера',
      status: 500,
      detail: 'Произошла непредвиденная ошибка.',
      instance: '/api/availability',
      traceId: '0123456789abcdef0123456789abcdef',
      code: 'internal_error',
    },
    status: 500,
    headers: new Headers(),
  }
}

function availabilityNotFoundResponse(): getAvailabilityResponse {
  return {
    data: {
      type: '/problems/meeting_type_not_found',
      title: 'Тип встречи не найден',
      status: 404,
      detail: 'Тип встречи не найден или больше не доступен.',
      instance: '/api/availability',
      traceId: '0123456789abcdef0123456789abcdef',
      code: 'meeting_type_not_found',
    },
    status: 404,
    headers: new Headers(),
  }
}

async function selectMeetingType(
  user: ReturnType<typeof userEvent.setup>,
  name = /Консультация/,
) {
  await user.click(await screen.findByRole('button', { name }))
}

beforeEach(() => {
  timeZoneState.browser = 'Europe/Moscow'
  mockedListMeetingTypes.mockResolvedValue(
    catalogResponse([consultation, interview]),
  )
  mockedGetBookingWindow.mockResolvedValue(windowResponse())
  mockedGetAvailability.mockResolvedValue(availabilityResponse([]))
})

afterEach(() => {
  vi.clearAllMocks()
})

describe('страница записи: каталог типов встреч', () => {
  it('показывает загрузку, пока каталог не получен', () => {
    mockedListMeetingTypes.mockImplementation(
      () => new Promise<listMeetingTypesResponse>(() => {}),
    )

    render(<BookingPage />)

    expect(screen.getByRole('status')).toHaveTextContent(
      'Загружаем типы встреч…',
    )
    expect(mockedGetBookingWindow).not.toHaveBeenCalled()
  })

  it('показывает названия, длительность и описания типов', async () => {
    render(<BookingPage />)

    expect(await screen.findByText('Консультация')).toBeInTheDocument()
    expect(screen.getByText('30 минут')).toBeInTheDocument()
    expect(
      screen.getByText('Разберём задачу и наметим шаги.'),
    ).toBeInTheDocument()
    expect(screen.getByText('Собеседование')).toBeInTheDocument()
    expect(screen.getByText('60 минут')).toBeInTheDocument()
  })

  it('выделяет выбранный тип встречи без изменения маршрута', async () => {
    const user = userEvent.setup()
    render(<BookingPage />)

    const consultationCard = await screen.findByRole('button', {
      name: /Консультация/,
    })
    const interviewCard = screen.getByRole('button', { name: /Собеседование/ })

    expect(consultationCard).toHaveAttribute('aria-pressed', 'false')

    await user.click(interviewCard)

    expect(interviewCard).toHaveAttribute('aria-pressed', 'true')
    expect(consultationCard).toHaveAttribute('aria-pressed', 'false')
  })

  it('показывает заглушку, когда каталог пуст, и не запрашивает окно', async () => {
    mockedListMeetingTypes.mockResolvedValue(catalogResponse([]))

    render(<BookingPage />)

    expect(
      await screen.findByText('Пока нет доступных типов встреч.'),
    ).toBeInTheDocument()
    expect(mockedGetBookingWindow).not.toHaveBeenCalled()
  })

  it('показывает ошибку каталога и повторяет загрузку по кнопке', async () => {
    const user = userEvent.setup()
    mockedListMeetingTypes
      .mockRejectedValueOnce(new Error('network'))
      .mockResolvedValueOnce(catalogResponse([consultation]))

    render(<BookingPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Не удалось загрузить типы встреч.',
    )

    await user.click(screen.getByRole('button', { name: 'Повторить' }))

    expect(await screen.findByText('Консультация')).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('считает ответ сервера с ошибкой недоступностью каталога', async () => {
    mockedListMeetingTypes.mockResolvedValue(catalogErrorResponse())

    render(<BookingPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Не удалось загрузить типы встреч.',
    )
    expect(
      screen.getByRole('button', { name: 'Повторить' }),
    ).toBeInTheDocument()
  })
})

describe('страница записи: календарь гостя', () => {
  it('показывает календарь только после выбора типа встречи', async () => {
    const user = userEvent.setup()
    render(<BookingPage />)

    expect(await screen.findByText('Консультация')).toBeInTheDocument()
    expect(
      screen.queryByRole('heading', { name: 'Календарь гостя' }),
    ).not.toBeInTheDocument()
    expect(
      screen.getByText('Выберите тип встречи, чтобы увидеть календарь.'),
    ).toBeInTheDocument()

    await selectMeetingType(user)

    expect(
      screen.getByRole('heading', { name: 'Календарь гостя' }),
    ).toBeInTheDocument()
  })

  it('строит сетку месяца и выбирает сегодняшний день по умолчанию', async () => {
    const user = userEvent.setup()
    render(<BookingPage />)
    await selectMeetingType(user)

    expect(
      await screen.findByRole('heading', { name: 'Декабрь 2026' }),
    ).toBeInTheDocument()
    expect(screen.getByText('Пн')).toBeInTheDocument()
    expect(screen.getByText('Вс')).toBeInTheDocument()

    const today = screen.getByRole('button', { name: '20 декабря 2026' })
    expect(today).toHaveAttribute('aria-current', 'date')
    expect(today).toHaveAttribute('aria-pressed', 'true')
  })

  it('делает прошедшие и внеоконные дни инертными, оставляя дни окна активными', async () => {
    const user = userEvent.setup()
    render(<BookingPage />)
    await selectMeetingType(user)

    expect(await screen.findByText('Пн')).toBeInTheDocument()

    expect(
      screen.getByRole('button', { name: '19 декабря 2026' }),
    ).toBeDisabled()
    expect(
      screen.getByRole('button', { name: '1 декабря 2026' }),
    ).toBeDisabled()
    expect(
      screen.getByRole('button', { name: '20 декабря 2026' }),
    ).toBeEnabled()
    expect(
      screen.getByRole('button', { name: '31 декабря 2026' }),
    ).toBeEnabled()

    await user.click(screen.getByRole('button', { name: '19 декабря 2026' }))

    expect(
      screen.getByRole('button', { name: '20 декабря 2026' }),
    ).toHaveAttribute('aria-pressed', 'true')
  })

  it('листает только месяцы, пересекающиеся с окном записи', async () => {
    const user = userEvent.setup()
    render(<BookingPage />)
    await selectMeetingType(user)

    expect(await screen.findByText('Пн')).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: 'Предыдущий месяц' }),
    ).toBeDisabled()
    expect(
      screen.getByRole('button', { name: 'Следующий месяц' }),
    ).toBeEnabled()

    await user.click(screen.getByRole('button', { name: 'Следующий месяц' }))

    expect(
      screen.getByRole('heading', { name: 'Январь 2027' }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: 'Следующий месяц' }),
    ).toBeDisabled()
    expect(
      screen.getByRole('button', { name: 'Предыдущий месяц' }),
    ).toBeEnabled()
  })

  it('сохраняет выбранный день при листании месяцев', async () => {
    const user = userEvent.setup()
    render(<BookingPage />)
    await selectMeetingType(user)

    expect(await screen.findByText('Пн')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: '25 декабря 2026' }))
    expect(
      screen.getByRole('button', { name: '25 декабря 2026' }),
    ).toHaveAttribute('aria-pressed', 'true')

    await user.click(screen.getByRole('button', { name: 'Следующий месяц' }))
    await user.click(screen.getByRole('button', { name: 'Предыдущий месяц' }))

    expect(
      screen.getByRole('button', { name: '25 декабря 2026' }),
    ).toHaveAttribute('aria-pressed', 'true')
    expect(
      screen.getByRole('button', { name: '20 декабря 2026' }),
    ).toHaveAttribute('aria-current', 'date')
  })

  it('показывает загрузку окна записи', async () => {
    const user = userEvent.setup()
    mockedGetBookingWindow.mockImplementation(
      () => new Promise<getBookingWindowResponse>(() => {}),
    )

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(await screen.findByText('Загружаем окно записи…')).toBeInTheDocument()
  })

  it('показывает ошибку окна и повторяет его загрузку', async () => {
    const user = userEvent.setup()
    mockedGetBookingWindow
      .mockResolvedValueOnce(windowErrorResponse())
      .mockResolvedValueOnce(windowResponse())

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Не удалось загрузить окно записи.',
    )

    await user.click(screen.getByRole('button', { name: 'Повторить' }))

    expect(
      await screen.findByRole('heading', { name: 'Декабрь 2026' }),
    ).toBeInTheDocument()
    expect(mockedGetBookingWindow).toHaveBeenCalledTimes(2)
  })
})

describe('страница записи: слоты выбранного дня', () => {
  it('запрашивает слоты по выбранному типу и дате и показывает московские диапазоны', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(
      await screen.findByRole('button', { name: '10:00–10:30' }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: '10:30–11:00' }),
    ).toBeInTheDocument()
    expect(mockedGetAvailability).toHaveBeenCalledWith({
      meetingTypeId: consultation.id,
      date: '2026-12-20',
    })
  })

  it('не показывает подсказку локального времени, когда зона браузера совпадает с Москвой', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(
      await screen.findByRole('button', { name: '10:00–10:30' }),
    ).toBeInTheDocument()
    expect(screen.queryByText(/по вашему времени/)).not.toBeInTheDocument()
  })

  it('показывает подсказку локального времени, когда зона браузера отличается от Москвы', async () => {
    const user = userEvent.setup()
    timeZoneState.browser = 'Europe/Berlin'
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(
      await screen.findByRole('button', { name: /10:00–10:30/ }),
    ).toBeInTheDocument()
    expect(
      screen.getByText('по вашему времени 08:00–08:30'),
    ).toBeInTheDocument()
  })

  it('показывает одно сообщение на день без слотов', async () => {
    const user = userEvent.setup()

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(
      await screen.findByText(
        'На этот день свободных слотов нет. Выберите другую дату.',
      ),
    ).toBeInTheDocument()
  })

  it('показывает скелетон, пока слоты не получены', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockImplementation(
      () => new Promise<getAvailabilityResponse>(() => {}),
    )

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(await screen.findByText('Загружаем слоты…')).toBeInTheDocument()
  })

  it('показывает ошибку слотов и повторяет их загрузку', async () => {
    const user = userEvent.setup()
    mockedGetAvailability
      .mockResolvedValueOnce(availabilityErrorResponse())
      .mockResolvedValueOnce(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Не удалось загрузить слоты.',
    )

    await user.click(screen.getByRole('button', { name: 'Повторить' }))

    expect(
      await screen.findByRole('button', { name: '10:00–10:30' }),
    ).toBeInTheDocument()
    expect(mockedGetAvailability).toHaveBeenCalledTimes(2)
  })

  it('перечитывает слоты при смене типа встречи', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)
    await screen.findByRole('button', { name: '10:00–10:30' })

    await user.click(screen.getByRole('button', { name: /Собеседование/ }))

    await waitFor(() =>
      expect(mockedGetAvailability).toHaveBeenLastCalledWith({
        meetingTypeId: interview.id,
        date: '2026-12-20',
      }),
    )
  })

  it('перечитывает слоты при смене даты', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)
    await screen.findByRole('button', { name: '10:00–10:30' })

    await user.click(screen.getByRole('button', { name: '25 декабря 2026' }))

    await waitFor(() =>
      expect(mockedGetAvailability).toHaveBeenLastCalledWith({
        meetingTypeId: consultation.id,
        date: '2026-12-25',
      }),
    )
  })

  it('перечитывает слоты при возврате фокуса в окно', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)
    await screen.findByRole('button', { name: '10:00–10:30' })

    window.dispatchEvent(new Event('focus'))

    await waitFor(() => expect(mockedGetAvailability).toHaveBeenCalledTimes(2))
  })

  it('перечитывает слоты при возврате на вкладку', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)
    await screen.findByRole('button', { name: '10:00–10:30' })

    Object.defineProperty(document, 'visibilityState', {
      configurable: true,
      value: 'visible',
    })
    document.dispatchEvent(new Event('visibilitychange'))

    await waitFor(() => expect(mockedGetAvailability).toHaveBeenCalledTimes(2))
  })

  it('сохраняет выбранный слот, если он есть в новом ответе', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)

    const slot = await screen.findByRole('button', { name: '10:00–10:30' })
    await user.click(slot)
    expect(slot).toHaveAttribute('aria-pressed', 'true')

    window.dispatchEvent(new Event('focus'))

    await waitFor(() => expect(mockedGetAvailability).toHaveBeenCalledTimes(2))
    expect(
      await screen.findByRole('button', { name: '10:00–10:30' }),
    ).toHaveAttribute('aria-pressed', 'true')
  })

  it('сбрасывает выбранный слот, если его нет в новом ответе', async () => {
    const user = userEvent.setup()
    mockedGetAvailability.mockResolvedValue(availabilityResponse(daySlots))

    render(<BookingPage />)
    await selectMeetingType(user)

    await user.click(
      await screen.findByRole('button', { name: '10:00–10:30' }),
    )

    mockedGetAvailability.mockResolvedValue(
      availabilityResponse([daySlots[1]]),
    )
    window.dispatchEvent(new Event('focus'))

    await waitFor(() => expect(mockedGetAvailability).toHaveBeenCalledTimes(2))
    await waitFor(() =>
      expect(
        screen.queryByRole('button', { name: '10:00–10:30' }),
      ).not.toBeInTheDocument(),
    )
    expect(
      screen.getByRole('button', { name: '10:30–11:00' }),
    ).toHaveAttribute('aria-pressed', 'false')
  })

  it('перечитывает каталог и сбрасывает выбор, когда тип перестал быть доступен', async () => {
    const user = userEvent.setup()
    mockedListMeetingTypes
      .mockResolvedValueOnce(catalogResponse([consultation, interview]))
      .mockResolvedValueOnce(catalogResponse([interview]))
    mockedGetAvailability.mockResolvedValue(availabilityNotFoundResponse())

    render(<BookingPage />)
    await selectMeetingType(user)

    expect(
      await screen.findByText(
        'Тип встречи больше не доступен. Выберите другой.',
      ),
    ).toBeInTheDocument()
    await waitFor(() => expect(mockedListMeetingTypes).toHaveBeenCalledTimes(2))
    expect(
      screen.queryByRole('heading', { name: 'Календарь гостя' }),
    ).not.toBeInTheDocument()
    expect(
      await screen.findByRole('button', { name: /Собеседование/ }),
    ).toHaveAttribute('aria-pressed', 'false')
  })
})
