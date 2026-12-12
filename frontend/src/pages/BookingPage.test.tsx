import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  listMeetingTypes,
  type MeetingType,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'
import { BookingPage } from './BookingPage'

vi.mock('../api/generated/call-calendar', () => ({
  listMeetingTypes: vi.fn(),
}))

const mockedListMeetingTypes = vi.mocked(listMeetingTypes)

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

function catalogResponse(items: MeetingType[]): listMeetingTypesResponse {
  return {
    data: items,
    status: 200,
    headers: new Headers(),
  }
}

function internalErrorResponse(): listMeetingTypesResponse {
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

beforeEach(() => {
  mockedListMeetingTypes.mockResolvedValue(catalogResponse([]))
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
  })

  it('показывает названия, длительность и описания типов', async () => {
    mockedListMeetingTypes.mockResolvedValue(
      catalogResponse([consultation, interview]),
    )

    render(<BookingPage />)

    expect(await screen.findByText('Консультация')).toBeInTheDocument()
    expect(screen.getByText('30 минут')).toBeInTheDocument()
    expect(
      screen.getByText('Разберём задачу и наметим шаги.'),
    ).toBeInTheDocument()
    expect(screen.getByText('Собеседование')).toBeInTheDocument()
    expect(screen.getByText('60 минут')).toBeInTheDocument()
  })

  it('показывает заглушку, когда каталог пуст', async () => {
    render(<BookingPage />)

    expect(
      await screen.findByText('Пока нет доступных типов встреч.'),
    ).toBeInTheDocument()
  })

  it('показывает ошибку и повторяет загрузку по кнопке', async () => {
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
    mockedListMeetingTypes.mockResolvedValue(internalErrorResponse())

    render(<BookingPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Не удалось загрузить типы встреч.',
    )
    expect(screen.getByRole('button', { name: 'Повторить' })).toBeInTheDocument()
  })
})
