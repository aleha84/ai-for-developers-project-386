import { useEffect, useState } from 'react'
import { getHealth } from './api/generated/call-calendar'
import './App.css'

type BackendStatus = 'checking' | 'ok' | 'unavailable'

const statusLabels: Record<BackendStatus, string> = {
  checking: 'проверка…',
  ok: 'доступен',
  unavailable: 'недоступен',
}

function App() {
  const [status, setStatus] = useState<BackendStatus>('checking')

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    getHealth({ signal: controller.signal })
      .then(({ data }) => {
        if (active) {
          setStatus(data.status === 'ok' ? 'ok' : 'unavailable')
        }
      })
      .catch(() => {
        if (active) {
          setStatus('unavailable')
        }
      })

    return () => {
      active = false
      controller.abort()
    }
  }, [])

  return (
    <main className="app">
      <h1>Календарь звонков</h1>
      <p className="subtitle">Каркас приложения</p>
      <p className={`status status--${status}`}>Backend: {statusLabels[status]}</p>
    </main>
  )
}

export default App
