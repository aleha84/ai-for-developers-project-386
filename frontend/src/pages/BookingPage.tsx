import { Link } from 'react-router-dom'
import { ROUTES } from '../routes'

export function BookingPage() {
  return (
    <main className="page page--centered">
      <h1>Запись на звонок</h1>
      <p className="stub__badge">🚧 Under construction</p>
      <p>Скоро здесь можно будет выбрать время.</p>
      <Link className="button button--ghost" to={ROUTES.home}>
        На главную
      </Link>
    </main>
  )
}
