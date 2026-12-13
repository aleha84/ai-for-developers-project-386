/** Минимальная длительность состояния отправки: быстрый ответ не должен давать визуального дёрганья. */
const MINIMUM_SUBMIT_MS = 500

export function waitForMinimumSubmit(startedAt: number) {
  const remaining = MINIMUM_SUBMIT_MS - (Date.now() - startedAt)

  return remaining > 0
    ? new Promise((resolve) => setTimeout(resolve, remaining))
    : Promise.resolve()
}
