import { useCallback, useEffect, useState } from 'react'
import {
  listMeetingTypes,
  type MeetingType,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'

type CatalogState =
  | { status: 'loading' }
  | { status: 'ready'; items: MeetingType[] }
  | { status: 'error' }

function formatDuration(minutes: number) {
  return `${minutes} минут`
}

function toCatalogState(response: listMeetingTypesResponse): CatalogState {
  return response.status === 200
    ? { status: 'ready', items: response.data }
    : { status: 'error' }
}

async function loadCatalogState(): Promise<CatalogState> {
  try {
    return toCatalogState(await listMeetingTypes())
  } catch {
    return { status: 'error' }
  }
}

export function BookingPage() {
  const [state, setState] = useState<CatalogState>({ status: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    let cancelled = false

    void loadCatalogState().then((nextState) => {
      if (!cancelled) {
        setState(nextState)
      }
    })

    return () => {
      cancelled = true
    }
  }, [reloadKey])

  const retry = useCallback(() => {
    setState({ status: 'loading' })
    setReloadKey((key) => key + 1)
  }, [])

  return (
    <main className="page">
      <h1>Запись на звонок</h1>

      {state.status === 'loading' && (
        <p className="catalog-state" role="status">
          Загружаем типы встреч…
        </p>
      )}

      {state.status === 'error' && (
        <div className="catalog-state catalog-state--error" role="alert">
          <p>Не удалось загрузить типы встреч.</p>
          <button className="button button--ghost" type="button" onClick={retry}>
            Повторить
          </button>
        </div>
      )}

      {state.status === 'ready' && state.items.length === 0 && (
        <div className="catalog-state">
          <p className="stub__badge">Пока нет доступных типов встреч.</p>
          <p>Владелец ещё не создал ни одного типа.</p>
        </div>
      )}

      {state.status === 'ready' && state.items.length > 0 && (
        <section aria-labelledby="meeting-types-heading">
          <h2 id="meeting-types-heading">Выберите тип встречи</h2>
          <ul className="meeting-types">
            {state.items.map((meetingType) => (
              <li className="meeting-type" key={meetingType.id}>
                <h3>{meetingType.title}</h3>
                <p className="meeting-type__duration">
                  {formatDuration(meetingType.durationMinutes)}
                </p>
                {meetingType.description && (
                  <p className="meeting-type__description">
                    {meetingType.description}
                  </p>
                )}
              </li>
            ))}
          </ul>
        </section>
      )}
    </main>
  )
}
