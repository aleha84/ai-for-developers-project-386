import { Link } from 'react-router-dom'
import { ROUTES } from '../routes'

const steps = [
  {
    title: 'Выберите тип встречи',
    text: 'Подберите формат и длительность звонка.',
  },
  {
    title: 'Выберите время',
    text: 'Посмотрите свободные слоты в ближайшие две недели.',
  },
  {
    title: 'Оставьте контакты',
    text: 'Укажите имя и email — запись готова.',
  },
]

export function HomePage() {
  return (
    <main className="page">
      <section className="hero">
        <h1>Календарь звонков</h1>
        <p className="hero__lead">
          Выберите удобное время и запишитесь на встречу — без переписки и лишних шагов.
        </p>
        <Link className="button" to={ROUTES.booking}>
          Записаться на звонок
        </Link>
      </section>

      <section className="steps" aria-labelledby="how-it-works">
        <h2 id="how-it-works">Как это работает</h2>
        <ol className="steps__list">
          {steps.map((step, index) => (
            <li className="steps__item" key={step.title}>
              <span className="steps__number" aria-hidden="true">
                {index + 1}
              </span>
              <h3>{step.title}</h3>
              <p>{step.text}</p>
            </li>
          ))}
        </ol>
      </section>
    </main>
  )
}
