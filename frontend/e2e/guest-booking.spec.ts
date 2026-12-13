import { expect, test, type Page } from '@playwright/test'

import { ROUTES } from '../src/routes'
import { createMeetingType, findFirstFreeSlot, uniqueSuffix } from './support/api'
import {
  calendarDayLabel,
  calendarMonthTitle,
  escapeRegExp,
  moscowDateText,
  moscowTimeRangeText,
} from './support/format'

async function selectCalendarDate(page: Page, isoDate: string) {
  const monthTitle = calendarMonthTitle(isoDate)
  const calendarTitle = page.getByRole('heading', { level: 3 })

  if ((await calendarTitle.innerText()) !== monthTitle) {
    await page.getByRole('button', { name: 'Следующий месяц' }).click()
  }

  await expect(calendarTitle).toHaveText(monthTitle)
  await page
    .getByRole('button', { name: calendarDayLabel(isoDate), exact: true })
    .click()
}

function confirmationRow(page: Page, term: string) {
  // У роли `term` Playwright не вычисляет доступное имя, поэтому уточняем по тексту.
  return page
    .getByRole('term')
    .filter({ hasText: term })
    .locator('xpath=following-sibling::dd[1]')
}

test('гость бронирует свободный слот и видит подтверждение', async ({
  page,
  request,
}) => {
  const suffix = uniqueSuffix()
  const typeTitle = `Гостевой тип ${suffix}`
  const guestName = `Гость ${suffix}`
  const guestEmail = `guest-${suffix}@example.com`

  const meetingType = await createMeetingType(request, {
    title: typeTitle,
    durationMinutes: 30,
    description: 'Тип встречи для гостевого сценария',
  })
  const { date, slot } = await findFirstFreeSlot(request, meetingType.id)

  await page.goto(ROUTES.booking)
  await page
    .getByRole('button', { name: new RegExp(`^${escapeRegExp(typeTitle)}`) })
    .click()
  await selectCalendarDate(page, date)

  await page.getByRole('button', { name: moscowTimeRangeText(slot) }).click()
  await page.getByLabel('Имя').fill(guestName)
  await page.getByLabel('Email').fill(guestEmail)
  await page.getByRole('button', { name: 'Записаться', exact: true }).click()

  const confirmation = page.getByRole('region', { name: 'Вы записаны' })
  await expect(confirmation).toBeVisible()
  await expect(confirmationRow(page, 'Тип встречи')).toHaveText(typeTitle)
  await expect(confirmationRow(page, 'Дата и время')).toContainText(
    `${moscowDateText(slot.start)}, по Москве ${moscowTimeRangeText(slot)}`,
  )
  await expect(confirmationRow(page, 'Имя')).toHaveText(guestName)
  await expect(confirmationRow(page, 'Email')).toHaveText(guestEmail)
})
