import { expect, type APIRequestContext } from '@playwright/test'

export const API_URL = 'http://localhost:5000'

/**
 * Слот должен начинаться с запасом: сетка 15-минутная, а сценарий занимает
 * несколько секунд, поэтому ближайший слот может протухнуть прямо во время ввода.
 */
const MINIMUM_LEAD_MS = 2 * 60 * 1000

export type MeetingType = {
  id: string
  title: string
  durationMinutes: number
  description?: string
}

export type Slot = {
  start: string
  end: string
}

export type Booking = {
  id: string
  meetingTypeId: string
  start: string
  end: string
  name: string
  email: string
}

export type FreeSlot = {
  date: string
  slot: Slot
}

export type PlannedBooking = FreeSlot & {
  booking: Booking
}

export type NewMeetingType = {
  title: string
  durationMinutes: number
  description?: string
}

export type GuestBookingInput = {
  meetingTypeId: string
  name: string
  email: string
}

/** Уникальный хвост: сервер можно переиспользовать, поэтому названия не должны повторяться. */
export function uniqueSuffix(): string {
  return `${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 8)}`
}

export async function createMeetingType(
  request: APIRequestContext,
  input: NewMeetingType,
): Promise<MeetingType> {
  const response = await request.post(`${API_URL}/api/admin/meeting-types`, {
    data: input,
  })

  expect(response.status(), `создание типа встречи «${input.title}»`).toBe(201)

  return (await response.json()) as MeetingType
}

export async function findMeetingTypeByTitle(
  request: APIRequestContext,
  title: string,
): Promise<MeetingType> {
  const response = await request.get(`${API_URL}/api/meeting-types`)
  expect(response.status(), 'публичный каталог типов встреч').toBe(200)

  const meetingTypes = (await response.json()) as MeetingType[]
  const meetingType = meetingTypes.find((item) => item.title === title)

  if (meetingType === undefined) {
    throw new Error(`Тип встречи «${title}» не найден в публичном каталоге`)
  }

  return meetingType
}

export async function readBookingWindow(
  request: APIRequestContext,
): Promise<string[]> {
  const response = await request.get(`${API_URL}/api/booking-window`)
  expect(response.status(), 'окно записи').toBe(200)

  return (await response.json()) as string[]
}

export async function readAvailability(
  request: APIRequestContext,
  meetingTypeId: string,
  date: string,
): Promise<Slot[]> {
  const response = await request.get(`${API_URL}/api/availability`, {
    params: { meetingTypeId, date },
  })
  expect(response.status(), `слоты на ${date}`).toBe(200)

  return (await response.json()) as Slot[]
}

function isSoonEnough(slot: Slot): boolean {
  return new Date(slot.start).getTime() - Date.now() >= MINIMUM_LEAD_MS
}

/** Первый свободный слот в окне записи: сегодня может быть выходным или уже прошедшим. */
export async function findFirstFreeSlot(
  request: APIRequestContext,
  meetingTypeId: string,
): Promise<FreeSlot> {
  for (const date of await readBookingWindow(request)) {
    const slot = (await readAvailability(request, meetingTypeId, date)).find(
      isSoonEnough,
    )

    if (slot !== undefined) {
      return { date, slot }
    }
  }

  throw new Error(`Нет свободных слотов для типа ${meetingTypeId} в окне записи`)
}

/** Создаёт запись на первый свободный слот, переходя к следующему при `409 slot_unavailable`. */
export async function bookFirstFreeSlot(
  request: APIRequestContext,
  input: GuestBookingInput,
): Promise<PlannedBooking> {
  for (const date of await readBookingWindow(request)) {
    for (const slot of await readAvailability(
      request,
      input.meetingTypeId,
      date,
    )) {
      if (!isSoonEnough(slot)) {
        continue
      }

      const response = await request.post(`${API_URL}/api/bookings`, {
        data: {
          typeId: input.meetingTypeId,
          start: slot.start,
          name: input.name,
          email: input.email,
        },
      })

      if (response.status() === 201) {
        return {
          date,
          slot,
          booking: (await response.json()) as Booking,
        }
      }

      expect(response.status(), `запись на ${slot.start}`).toBe(409)
    }
  }

  throw new Error(
    `Не удалось забронировать слот для типа ${input.meetingTypeId}`,
  )
}
