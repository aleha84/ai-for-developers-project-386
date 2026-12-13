import { expect, test } from '@playwright/test'

import { ROUTES } from '../src/routes'
import {
  bookFirstFreeSlot,
  findMeetingTypeByTitle,
  uniqueSuffix,
} from './support/api'
import { moscowTimeRangeText } from './support/format'

test('владелец создаёт тип встречи и видит запись гостя', async ({
  page,
  request,
}) => {
  const suffix = uniqueSuffix()
  const typeTitle = `Тип владельца ${suffix}`
  const guestName = `Гость владельца ${suffix}`
  const guestEmail = `owner-${suffix}@example.com`

  await page.goto(ROUTES.admin)

  await page.getByRole('button', { name: 'Создать тип' }).click()
  await page.getByLabel('Название').fill(typeTitle)
  await page
    .getByLabel('Описание')
    .fill('Тип встречи, созданный в кабинете владельца')
  await page.getByLabel('Длительность').selectOption('45')
  await page.getByRole('button', { name: 'Создать', exact: true }).click()

  await expect(
    page.getByRole('status').filter({ hasText: 'Тип встречи создан' }),
  ).toHaveText(`Тип встречи создан: ${typeTitle}`)
  await expect(page.getByRole('heading', { name: typeTitle })).toBeVisible()

  const meetingType = await findMeetingTypeByTitle(request, typeTitle)
  const { slot } = await bookFirstFreeSlot(request, {
    meetingTypeId: meetingType.id,
    name: guestName,
    email: guestEmail,
  })

  await page.getByRole('button', { name: 'Обновить' }).click()

  await expect(
    page.getByRole('button', { name: /^Предстоящие · \d+$/ }),
  ).toHaveAttribute('aria-pressed', 'true')

  const bookingRow = page.getByRole('listitem').filter({ hasText: guestName })
  await expect(bookingRow).toBeVisible()
  await expect(bookingRow).toContainText(typeTitle)
  await expect(bookingRow).toContainText(guestName)
  await expect(bookingRow).toContainText(moscowTimeRangeText(slot))
  await expect(bookingRow.getByRole('link', { name: guestEmail })).toHaveAttribute(
    'href',
    `mailto:${guestEmail}`,
  )
})
