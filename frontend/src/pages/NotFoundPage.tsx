import { Link } from 'react-router-dom'
import { ROUTES } from '../routes'

export function NotFoundPage() {
  return (
    <main className="page page--centered">
      <h1>Страница не найдена</h1>
      <p>К сожалению, тут ничего нет, но, может быть, вы хотели записаться?</p>
      <Link className="button" to={ROUTES.home}>
        На главную
      </Link>
    </main>
  )
}
