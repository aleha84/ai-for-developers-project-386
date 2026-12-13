import { act, fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  createMeetingType,
  listMeetingTypes,
  type MeetingType,
  type createMeetingTypeResponse,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'
import { AdminPage } from './AdminPage'

vi.mock('../api/generated/call-calendar', () => ({
  listMeetingTypes: vi.fn(),
  createMeetingType: vi.fn(),
}))

const mockedListMeetingTypes = vi.mocked(listMeetingTypes)
const mockedCreateMeetingType = vi.mocked(createMeetingType)

const consultation: MeetingType = {
  id: '0b2c5f1e-1a2b-4c3d-8e9f-0123456789ab',
  title: 'Консультация',
  durationMinutes: 30,
  description:
    'Разберём задачу и наметим шаги. Описание достаточно длинное, чтобы не поместиться в две строки карточки и проверить обрезку.',
}

const interview: MeetingType = {
  id: '7d8e9f00-1a2b-4c3d-8e9f-0123456789ab',
  title: 'Собеседование',
  durationMinutes: 60,
}

const TITLE_LENGTH_ERROR = 'Название: от 3 до 100 символов.'
const DURATION_ALLOWED_ERROR = 'Длительность: 15, 30, 45, 60 или 90 минут.'
const FALLBACK_CREATE_ERROR = 'Не удалось создать тип встречи. Попробуйте ещё раз.'

function catalogResponse(items: MeetingType[]): listMeetingTypesResponse {
  return { data: items, status: 200, headers: new Headers() }
}

function createdResponse(meetingType: MeetingType): createMeetingTypeResponse {
  return { data: meetingType, status: 201, headers: new Headers() }
}

function conflictResponse(): createMeetingTypeResponse {
  return {
    data: {
      type: '/problems/meeting_type_title_taken',
      title: 'Название уже занято',
      status: 409,
      detail: 'Тип встречи с таким названием уже существует.',
      instance: '/api/admin/meeting-types',
      traceId: '0123456789abcdef0123456789abcdef',
      code: 'meeting_type_title_taken',
    },
    status: 409,
    headers: new Headers(),
  }
}

function validationResponse(
  errors: { field?: string; message: string }[],
): createMeetingTypeResponse {
  return {
    data: {
      type: '/problems/validation_failed',
      title: 'Проверка данных не пройдена',
      status: 400,
      detail: 'Проверьте заполнение полей запроса.',
      instance: '/api/admin/meeting-types',
      traceId: '0123456789abcdef0123456789abcdef',
      code: 'validation_failed',
      errors,
    },
    status: 400,
    headers: new Headers(),
  }
}

function unsupportedMediaTypeResponse(): createMeetingTypeResponse {
  return {
    data: {
      type: '/problems/unsupported_media_type',
      title: 'Неподдерживаемый тип содержимого',
      status: 415,
      detail: 'Сервер не поддерживает указанный тип содержимого.',
      instance: '/api/admin/meeting-types',
      traceId: '0123456789abcdef0123456789abcdef',
      code: 'unsupported_media_type',
    },
    status: 415,
    headers: new Headers(),
  }
}

function serverErrorResponse(): createMeetingTypeResponse {
  return {
    data: {
      type: '/problems/internal_error',
      title: 'Внутренняя ошибка сервера',
      status: 500,
      detail: 'Произошла непредвиденная ошибка. Попробуйте позже.',
      instance: '/api/admin/meeting-types',
      traceId: '0123456789abcdef0123456789abcdef',
      code: 'internal_error',
    },
    status: 500,
    headers: new Headers(),
  }
}

async function openForm() {
  const user = userEvent.setup()
  render(<AdminPage />)
  await user.click(await screen.findByRole('button', { name: 'Создать тип' }))
  return user
}

async function fillValidForm(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText('Название'), 'Консультация')
  await user.selectOptions(screen.getByLabelText('Длительность'), '30')
}

beforeEach(() => {
  mockedListMeetingTypes.mockResolvedValue(catalogResponse([]))
  mockedCreateMeetingType.mockResolvedValue(createdResponse(consultation))
})

afterEach(() => {
  vi.clearAllMocks()
  vi.useRealTimers()
})

describe('кабинет владельца: список типов встреч', () => {
  it('показывает загрузку, пока список не получен', () => {
    mockedListMeetingTypes.mockImplementation(
      () => new Promise<listMeetingTypesResponse>(() => {}),
    )

    render(<AdminPage />)

    expect(screen.getByRole('status')).toHaveTextContent(
      'Загружаем типы встреч…',
    )
  })

  it('показывает типы в серверном порядке и обрезает описание до двух строк', async () => {
    mockedListMeetingTypes.mockResolvedValue(
      catalogResponse([consultation, interview]),
    )

    render(<AdminPage />)

    expect(
      await screen.findByRole('heading', { level: 2, name: 'Типы встреч' }),
    ).toBeInTheDocument()

    const items = screen.getAllByRole('listitem')
    expect(items).toHaveLength(2)
    expect(items[0]).toHaveTextContent('Консультация')
    expect(items[0]).toHaveTextContent('30 минут')
    expect(items[1]).toHaveTextContent('Собеседование')

    const description = screen.getByText(consultation.description ?? '')
    expect(description).toHaveClass('meeting-type__description--clamped')
    expect(description).toHaveAttribute('title', consultation.description)
  })

  it('показывает пустое состояние с приглашением создать первый тип', async () => {
    render(<AdminPage />)

    expect(
      await screen.findByText('Типов пока нет. Создайте первый.'),
    ).toBeInTheDocument()
  })

  it('показывает ошибку списка и повторяет загрузку', async () => {
    const user = userEvent.setup()
    mockedListMeetingTypes
      .mockRejectedValueOnce(new Error('network'))
      .mockResolvedValueOnce(catalogResponse([consultation]))

    render(<AdminPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Не удалось загрузить типы встреч.',
    )

    await user.click(screen.getByRole('button', { name: 'Повторить' }))

    expect(
      await screen.findByRole('heading', { name: 'Консультация' }),
    ).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })
})

describe('кабинет владельца: форма создания типа', () => {
  it('скрыта по умолчанию и раскрывается на месте кнопки с фокусом в названии', async () => {
    const user = userEvent.setup()
    render(<AdminPage />)

    expect(
      await screen.findByRole('button', { name: 'Создать тип' }),
    ).toBeInTheDocument()
    expect(screen.queryByLabelText('Название')).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Создать тип' }))

    expect(screen.queryByRole('button', { name: 'Создать тип' })).not.toBeInTheDocument()
    expect(screen.getByLabelText('Название')).toHaveFocus()
  })

  it('отмена закрывает форму, отбрасывает ввод и возвращает фокус на кнопку', async () => {
    const user = await openForm()
    await user.type(screen.getByLabelText('Название'), 'Черновик')

    await user.click(screen.getByRole('button', { name: 'Отмена' }))

    const createButton = screen.getByRole('button', { name: 'Создать тип' })
    expect(createButton).toHaveFocus()
    expect(screen.queryByLabelText('Название')).not.toBeInTheDocument()

    await user.click(createButton)

    expect(screen.getByLabelText('Название')).toHaveValue('')
  })

  it('Escape закрывает форму, отбрасывает ввод и возвращает фокус на кнопку', async () => {
    const user = await openForm()
    await user.type(screen.getByLabelText('Название'), 'Черновик')

    await user.keyboard('{Escape}')

    const createButton = screen.getByRole('button', { name: 'Создать тип' })
    expect(createButton).toHaveFocus()
    expect(screen.queryByLabelText('Название')).not.toBeInTheDocument()

    await user.click(createButton)

    expect(screen.getByLabelText('Название')).toHaveValue('')
  })

  it('валидирует поля на отправке и убирает ошибку при изменении поля', async () => {
    const user = await openForm()

    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(screen.getByText(TITLE_LENGTH_ERROR)).toBeInTheDocument()
    expect(screen.getByText(DURATION_ALLOWED_ERROR)).toBeInTheDocument()
    expect(mockedCreateMeetingType).not.toHaveBeenCalled()

    await user.type(screen.getByLabelText('Название'), 'Консультация')

    expect(screen.queryByText(TITLE_LENGTH_ERROR)).not.toBeInTheDocument()
    expect(screen.getByText(DURATION_ALLOWED_ERROR)).toBeInTheDocument()
  })

  it('валидирует длину описания после trim', async () => {
    const user = await openForm()

    fireEvent.change(screen.getByLabelText('Описание'), {
      target: { value: ` ${'о'.repeat(501)} ` },
    })
    fireEvent.change(screen.getByLabelText('Название'), {
      target: { value: 'Консультация' },
    })
    fireEvent.change(screen.getByLabelText('Длительность'), {
      target: { value: '30' },
    })

    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(
      screen.getByText('Описание: не длиннее 500 символов.'),
    ).toBeInTheDocument()
    expect(mockedCreateMeetingType).not.toHaveBeenCalled()
  })

  it('показывает занятость названия под полем названия', async () => {
    mockedCreateMeetingType.mockResolvedValue(conflictResponse())
    const user = await openForm()
    await fillValidForm(user)

    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(
      await screen.findByText('Тип встречи с таким названием уже существует.'),
    ).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('раскладывает ошибки валидации по полям, а незнакомые — в общий блок', async () => {
    mockedCreateMeetingType.mockResolvedValue(
      validationResponse([
        { field: 'description', message: 'Описание: не длиннее 500 символов.' },
        { field: 'unknown', message: 'Что-то пошло не так на сервере.' },
      ]),
    )
    const user = await openForm()
    await fillValidForm(user)

    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(
      await screen.findByText('Описание: не длиннее 500 символов.'),
    ).toBeInTheDocument()
    expect(screen.getByRole('alert')).toHaveTextContent(
      'Что-то пошло не так на сервере.',
    )
  })

  it('показывает 415 в общем блоке и не ломает страницу', async () => {
    mockedCreateMeetingType.mockResolvedValue(unsupportedMediaTypeResponse())
    const user = await openForm()
    await fillValidForm(user)

    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Сервер не поддерживает указанный тип содержимого.',
    )
    expect(screen.getByLabelText('Название')).toHaveValue('Консультация')
  })

  it('показывает 500 в общем блоке и не ломает страницу', async () => {
    mockedCreateMeetingType.mockResolvedValue(serverErrorResponse())
    const user = await openForm()
    await fillValidForm(user)

    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Произошла непредвиденная ошибка. Попробуйте позже.',
    )
  })

  it('показывает ошибку сети в общем блоке', async () => {
    mockedCreateMeetingType.mockRejectedValue(new Error('network'))
    const user = await openForm()
    await fillValidForm(user)

    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      FALLBACK_CREATE_ERROR,
    )
  })

  it('после успеха скрывает форму, показывает баннер и перечитывает список', async () => {
    mockedListMeetingTypes
      .mockResolvedValueOnce(catalogResponse([]))
      .mockResolvedValueOnce(catalogResponse([consultation]))
    const user = await openForm()
    await fillValidForm(user)

    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(
      await screen.findByText('Тип встречи создан: Консультация'),
    ).toBeInTheDocument()
    expect(screen.queryByLabelText('Название')).not.toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: 'Создать тип' }),
    ).toBeInTheDocument()
    expect(
      await screen.findByRole('heading', { name: 'Консультация' }),
    ).toBeInTheDocument()
    expect(mockedListMeetingTypes).toHaveBeenCalledTimes(2)
    expect(mockedCreateMeetingType).toHaveBeenCalledWith({
      title: 'Консультация',
      description: undefined,
      durationMinutes: 30,
    })
  })

  it('остаётся доступной при ошибке загрузки списка', async () => {
    mockedListMeetingTypes.mockRejectedValue(new Error('network'))
    const user = userEvent.setup()
    render(<AdminPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Не удалось загрузить типы встреч.',
    )

    await user.click(screen.getByRole('button', { name: 'Создать тип' }))
    await fillValidForm(user)
    await user.click(screen.getByRole('button', { name: 'Создать' }))

    expect(
      await screen.findByText('Тип встречи создан: Консультация'),
    ).toBeInTheDocument()
  })

  it('держит состояние отправки минимум 500 мс', async () => {
    vi.useFakeTimers()

    render(<AdminPage />)
    await act(async () => {
      await Promise.resolve()
    })

    fireEvent.click(screen.getByRole('button', { name: 'Создать тип' }))
    fireEvent.change(screen.getByLabelText('Название'), {
      target: { value: 'Консультация' },
    })
    fireEvent.change(screen.getByLabelText('Длительность'), {
      target: { value: '30' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Создать' }))

    await act(async () => {
      await Promise.resolve()
    })

    const submittingButton = screen.getByRole('button', { name: 'Создаём…' })
    expect(submittingButton).toBeDisabled()
    expect(screen.getByLabelText('Название')).toBeDisabled()
    expect(screen.getByLabelText('Длительность')).toBeDisabled()
    expect(
      screen.queryByText('Тип встречи создан: Консультация'),
    ).not.toBeInTheDocument()

    await act(async () => {
      await vi.advanceTimersByTimeAsync(499)
    })

    expect(
      screen.queryByText('Тип встречи создан: Консультация'),
    ).not.toBeInTheDocument()

    await act(async () => {
      await vi.advanceTimersByTimeAsync(1)
    })

    expect(
      screen.getByText('Тип встречи создан: Консультация'),
    ).toBeInTheDocument()
  })
})
