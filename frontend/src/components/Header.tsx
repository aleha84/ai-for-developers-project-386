import { Link, NavLink } from 'react-router-dom'
import { ROUTES } from '../routes'

export function Header() {
  return (
    <header className="header">
      <nav className="header__nav" aria-label="Основная навигация">
        <Link className="header__brand" to={ROUTES.home}>
          Календарь звонков
        </Link>
        <NavLink
          className={({ isActive }) =>
            isActive ? 'header__link header__link--active' : 'header__link'
          }
          to={ROUTES.admin}
        >
          Кабинет владельца
        </NavLink>
      </nav>
    </header>
  )
}
