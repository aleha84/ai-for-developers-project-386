import { Link } from 'react-router-dom'

export function NotFoundPage() {
  return (
    <main className="page page--centered">
      <h1>Страница не найдена</h1>
      <p>К сожалению, тут ничего нет, но, может быть, вы хотели записаться?</p>
      <Link className="button" to="/">
        На главную
      </Link>
    </main>
  )
}
