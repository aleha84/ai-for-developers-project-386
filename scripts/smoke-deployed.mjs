const baseUrl = (process.argv[2] ?? 'http://localhost:8080').replace(/\/+$/, '')
const timeoutMilliseconds = 120_000

function check(condition, message) {
  if (!condition) {
    throw new Error(message)
  }
}

async function request(path, options = {}) {
  const response = await fetch(`${baseUrl}${path}`, {
    ...options,
    signal: AbortSignal.timeout(timeoutMilliseconds),
  })
  const text = await response.text()
  let body = null

  try {
    body = text ? JSON.parse(text) : null
  } catch {
    body = null
  }

  return { response, text, body }
}

async function main() {
  console.log(`Smoke: ${baseUrl}`)

  const health = await request('/health')
  check(health.response.ok, `health: ${health.response.status} ${health.text}`)
  check(health.body?.status === 'ok', 'health: unexpected body')

  const index = await request('/')
  check(index.response.ok && index.text.includes('id="root"'), 'SPA index is not served')

  const admin = await request('/admin')
  check(admin.response.ok && admin.text.includes('id="root"'), 'SPA /admin is not served')

  const title = `Smoke ${Date.now()}`
  const createdType = await request('/api/admin/meeting-types', {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({
      title,
      description: 'Deployment smoke test',
      durationMinutes: 30,
    }),
  })
  check(
    createdType.response.status === 201,
    `create meeting type: ${createdType.response.status} ${createdType.text}`,
  )
  const typeId = createdType.body?.id
  check(Boolean(typeId), 'create meeting type: no id in response')

  const window = await request('/api/booking-window')
  check(
    window.response.ok && Array.isArray(window.body),
    `booking window: ${window.response.status} ${window.text}`,
  )

  let slot = null
  for (const date of window.body) {
    const availability = await request(
      `/api/availability?meetingTypeId=${encodeURIComponent(typeId)}&date=${encodeURIComponent(date)}`,
    )
    check(
      availability.response.ok && Array.isArray(availability.body),
      `availability ${date}: ${availability.response.status} ${availability.text}`,
    )

    if (availability.body.length > 0) {
      slot = availability.body[0]
      break
    }
  }
  check(Boolean(slot), 'no free slot in the booking window')

  const booking = {
    typeId,
    start: slot.start,
    name: 'Smoke Test',
    email: 'smoke@example.com',
  }

  const createdBooking = await request('/api/bookings', {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify(booking),
  })
  check(
    createdBooking.response.status === 201,
    `create booking: ${createdBooking.response.status} ${createdBooking.text}`,
  )
  const bookingId = createdBooking.body?.id
  check(Boolean(bookingId), 'create booking: no id in response')

  const adminBookings = await request('/api/admin/bookings')
  check(
    adminBookings.response.ok && Array.isArray(adminBookings.body),
    `admin bookings: ${adminBookings.response.status} ${adminBookings.text}`,
  )
  check(
    adminBookings.body.some((item) => item.id === bookingId),
    'created booking is missing from the admin list',
  )

  const duplicate = await request('/api/bookings', {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify(booking),
  })
  check(
    duplicate.response.status === 409,
    `duplicate booking: ${duplicate.response.status} ${duplicate.text}`,
  )
  check(
    duplicate.body?.code === 'slot_unavailable',
    `duplicate booking: unexpected code ${duplicate.body?.code}`,
  )

  console.log('OK: health, SPA, type, availability, booking, admin list, duplicate 409')
}

main().catch((error) => {
  console.error(`FAIL: ${error.message}`)
  process.exit(1)
})
