import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { getHealth, listMeetingTypes } from './api/generated/call-calendar'
import App from './App'

vi.mock('./api/generated/call-calendar', () => ({
  getHealth: vi.fn(),
  listMeetingTypes: vi.fn(),
  createMeetingType: vi.fn(),
}))

const mockedGetHealth = vi.mocked(getHealth)
const mockedListMeetingTypes = vi.mocked(listMeetingTypes)

const emptyCatalog = {
  data: [],
  status: 200 as const,
  headers: new Headers(),
}

const healthResponse = {
  data: { status: 'ok' },
  status: 200 as const,
  headers: new Headers(),
}

function renderApp(initialPath = '/') {
  return render(
    <MemoryRouter initialEntries={[initialPath]}>
      <App />
    </MemoryRouter>,
  )
}

beforeEach(() => {
  mockedGetHealth.mockResolvedValue(healthResponse)
  mockedListMeetingTypes.mockResolvedValue(emptyCatalog)
})

afterEach(() => {
  vi.clearAllMocks()
  vi.useRealTimers()
})

describe('главная страница', () => {
  it('рассказывает о сервисе и ведёт на страницу записи', async () => {
    renderApp()

    expect(
      screen.getByRole('heading', { level: 1, name: 'Календарь звонков' }),
    ).toBeInTheDocument()
    expect(screen.getByText(/без переписки и лишних шагов/i)).toBeInTheDocument()

    const cta = screen.getByRole('link', { name: 'Записаться на звонок' })
    expect(cta).toHaveAttribute('href', '/booking')

    expect(await screen.findByText('Сервис: доступен')).toBeInTheDocument()
  })

  it('открывает страницу записи с каталогом типов встреч', async () => {
    const user = userEvent.setup()
    renderApp()

    await user.click(screen.getByRole('link', { name: 'Записаться на звонок' }))

    expect(
      screen.getByRole('heading', { level: 1, name: 'Запись на звонок' }),
    ).toBeInTheDocument()
    expect(
      await screen.findByText('Пока нет доступных типов встреч.'),
    ).toBeInTheDocument()
  })
})

describe('индикатор доступности сервиса', () => {
  it('показывает, что сервис доступен', async () => {
    renderApp()

    expect(await screen.findByText('Сервис: доступен')).toBeInTheDocument()
  })

  it('показывает, что сервис недоступен', async () => {
    mockedGetHealth.mockRejectedValueOnce(new Error('network'))

    renderApp()

    expect(await screen.findByText('Сервис: недоступен')).toBeInTheDocument()
  })

  it('не возвращает серое состояние при повторном опросе', async () => {
    vi.useFakeTimers()
    mockedGetHealth
      .mockResolvedValueOnce(healthResponse)
      .mockRejectedValueOnce(new Error('network'))

    renderApp()

    await act(async () => {
      await Promise.resolve()
    })
    expect(screen.getByText('Сервис: доступен')).toBeInTheDocument()

    await act(async () => {
      await vi.advanceTimersByTimeAsync(30_000)
    })

    expect(screen.getByText('Сервис: недоступен')).toBeInTheDocument()
    expect(screen.queryByText('Сервис: проверка…')).not.toBeInTheDocument()
  })
})

describe('страница 404', () => {
  it('объясняет, что страницы нет, и ведёт на главную', async () => {
    const user = userEvent.setup()
    renderApp('/unknown')

    expect(
      screen.getByRole('heading', { level: 1, name: 'Страница не найдена' }),
    ).toBeInTheDocument()
    expect(screen.getByText(/К сожалению, тут ничего нет/)).toBeInTheDocument()

    await user.click(screen.getByRole('link', { name: 'На главную' }))

    expect(
      screen.getByRole('heading', { level: 1, name: 'Календарь звонков' }),
    ).toBeInTheDocument()
  })
})

describe('общая шапка', () => {
  it.each(['/', '/admin', '/unknown'])(
    'есть на странице %s и ведёт на главную и в кабинет',
    (path) => {
      renderApp(path)

      expect(
        screen.getByRole('link', { name: 'Календарь звонков' }),
      ).toHaveAttribute('href', '/')
      expect(
        screen.getByRole('link', { name: 'Кабинет владельца' }),
      ).toHaveAttribute('href', '/admin')
    },
  )

  it('отмечает ссылку кабинета активной на /admin', async () => {
    renderApp('/admin')

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Кабинет владельца' }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: 'Кабинет владельца' }),
    ).toHaveAttribute('aria-current', 'page')
    expect(
      screen.getByRole('link', { name: 'Календарь звонков' }),
    ).not.toHaveAttribute('aria-current')
  })

  it('ведёт из кабинета на главную по бренду', async () => {
    const user = userEvent.setup()
    renderApp('/admin')

    await user.click(screen.getByRole('link', { name: 'Календарь звонков' }))

    expect(
      screen.getByRole('heading', { level: 1, name: 'Календарь звонков' }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: 'Кабинет владельца' }),
    ).not.toHaveAttribute('aria-current')
  })

  it('открывает кабинет владельца по ссылке', async () => {
    const user = userEvent.setup()
    renderApp()

    await user.click(screen.getByRole('link', { name: 'Кабинет владельца' }))

    expect(
      screen.getByRole('heading', { level: 1, name: 'Кабинет владельца' }),
    ).toBeInTheDocument()
    expect(
      await screen.findByRole('heading', { level: 2, name: 'Типы встреч' }),
    ).toBeInTheDocument()
  })
})
