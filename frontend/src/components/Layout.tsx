import { Outlet } from 'react-router-dom'
import { Header } from './Header'
import { ServiceStatus } from './ServiceStatus'

export function Layout() {
  return (
    <div className="layout">
      <Header />
      <div className="layout__content">
        <Outlet />
      </div>
      <footer className="footer">
        <ServiceStatus />
      </footer>
    </div>
  )
}
