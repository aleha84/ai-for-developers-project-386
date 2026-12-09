import { useEffect, useState } from 'react'
import { getHealth } from '../api/generated/call-calendar'

type ServiceState = 'checking' | 'ok' | 'unavailable'

const labels: Record<ServiceState, string> = {
  checking: 'Сервис: проверка…',
  ok: 'Сервис: доступен',
  unavailable: 'Сервис: недоступен',
}

const POLL_INTERVAL_MS = 30_000

export function ServiceStatus() {
  const [status, setStatus] = useState<ServiceState>('checking')

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    const check = async () => {
      try {
        const { data } = await getHealth({ signal: controller.signal })
        if (active) {
          setStatus(data.status === 'ok' ? 'ok' : 'unavailable')
        }
      } catch {
        if (active) {
          setStatus('unavailable')
        }
      }
    }

    void check()
    const timer = window.setInterval(() => {
      void check()
    }, POLL_INTERVAL_MS)

    return () => {
      active = false
      controller.abort()
      window.clearInterval(timer)
    }
  }, [])

  const label = labels[status]

  return (
    <span className={`service-status service-status--${status}`} role="status" title={label}>
      <span className="service-status__dot" aria-hidden="true" />
      <span className="visually-hidden">{label}</span>
    </span>
  )
}
