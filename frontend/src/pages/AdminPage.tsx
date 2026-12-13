import { useCallback, useEffect, useRef, useState } from 'react'
import {
  listMeetingTypes,
  type MeetingType,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'
import { AdminBookings } from '../components/AdminBookings'
import { CreateMeetingTypeForm } from '../components/CreateMeetingTypeForm'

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

export function AdminPage() {
  const [state, setState] = useState<CatalogState>({ status: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)
  const [formOpen, setFormOpen] = useState(false)
  const [banner, setBanner] = useState<string>()
  const createButtonRef = useRef<HTMLButtonElement>(null)
  const restoreFocus = useRef(false)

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

  useEffect(() => {
    if (!formOpen && restoreFocus.current) {
      restoreFocus.current = false
      createButtonRef.current?.focus()
    }
  }, [formOpen])

  const retry = useCallback(() => {
    setState({ status: 'loading' })
    setReloadKey((key) => key + 1)
  }, [])

  const openForm = useCallback(() => {
    restoreFocus.current = true
    setBanner(undefined)
    setFormOpen(true)
  }, [])

  const closeForm = useCallback(() => {
    setFormOpen(false)
  }, [])

  const handleCreated = useCallback((meetingType: MeetingType) => {
    setFormOpen(false)
    setBanner(`Тип встречи создан: ${meetingType.title}`)
    setState({ status: 'loading' })
    setReloadKey((key) => key + 1)
  }, [])

  return (
    <main className="page">
      <h1>Кабинет владельца</h1>

      <section className="admin-section" aria-labelledby="meeting-types-heading">
        <div className="admin-section__header">
          <h2 id="meeting-types-heading">Типы встреч</h2>
          {!formOpen && (
            <button
              ref={createButtonRef}
              className="button"
              type="button"
              onClick={openForm}
            >
              Создать тип
            </button>
          )}
        </div>

        {banner && (
          <p className="banner" role="status">
            {banner}
          </p>
        )}

        {formOpen && (
          <CreateMeetingTypeForm
            onCreated={handleCreated}
            onCancel={closeForm}
          />
        )}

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
          <p className="catalog-state">Типов пока нет. Создайте первый.</p>
        )}

        {state.status === 'ready' && state.items.length > 0 && (
          <ul className="meeting-types">
            {state.items.map((meetingType) => (
              <li className="meeting-type" key={meetingType.id}>
                <h3>{meetingType.title}</h3>
                <p className="meeting-type__duration">
                  {formatDuration(meetingType.durationMinutes)}
                </p>
                {meetingType.description && (
                  <p
                    className="meeting-type__description meeting-type__description--clamped"
                    title={meetingType.description}
                  >
                    {meetingType.description}
                  </p>
                )}
              </li>
            ))}
          </ul>
        )}
      </section>

      <AdminBookings catalog={state.status === 'ready' ? state.items : null} />
    </main>
  )
}
