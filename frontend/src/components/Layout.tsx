import { Outlet } from 'react-router-dom'
import { ServiceStatus } from './ServiceStatus'

export function Layout() {
  return (
    <div className="layout">
      <div className="layout__content">
        <Outlet />
      </div>
      <footer className="footer">
        <ServiceStatus />
      </footer>
    </div>
  )
}
