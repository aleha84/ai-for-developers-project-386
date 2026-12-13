import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  getBookingWindow,
  listMeetingTypes,
  type MeetingType,
  type getBookingWindowResponse,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'
import { BookingPage } from './BookingPage'

vi.mock('../api/generated/call-calendar', () => ({
  getBookingWindow: vi.fn(),
  listMeetingTypes: vi.fn(),
}))

const mockedListMeetingTypes = vi.mocked(listMeetingTypes)
const mockedGetBookingWindow = vi.mocked(getBookingWindow)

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

async function selectMeetingType(
  user: ReturnType<typeof userEvent.setup>,
  name = /Консультация/,
) {
  await user.click(await screen.findByRole('button', { name }))
}

beforeEach(() => {
  mockedListMeetingTypes.mockResolvedValue(
    catalogResponse([consultation, interview]),
  )
  mockedGetBookingWindow.mockResolvedValue(windowResponse())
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
