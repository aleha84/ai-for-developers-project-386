import { defineConfig, devices } from '@playwright/test'

const BACKEND_URL = 'http://localhost:5000'
const FRONTEND_URL = 'http://localhost:5173'
const externalBaseUrl = process.env.PLAYWRIGHT_BASE_URL

/**
 * E2E: настоящий backend и предпросмотр собранного фронтенда.
 * Оба сервера поднимает сам Playwright; проверка не входит в `mise run check`.
 *
 * С `PLAYWRIGHT_BASE_URL` сценарии идут против уже развёрнутого приложения,
 * а локальные серверы не запускаются.
 */
export default defineConfig({
  testDir: './e2e',
  outputDir: './test-results',
  // Хранилище in-memory общее на всю проверку: гоняем сценарии по одному.
  fullyParallel: false,
  workers: 1,
  forbidOnly: Boolean(process.env.CI),
  retries: 0,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: externalBaseUrl ?? FRONTEND_URL,
    locale: 'ru-RU',
    timezoneId: 'Europe/Moscow',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  expect: {
    timeout: 10_000,
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'], browserName: 'chromium' },
    },
  ],
  webServer: externalBaseUrl
    ? undefined
    : [
        {
          // `dotnet run` собирает проект, поэтому запас по времени большой.
          command:
            'dotnet run --project ../backend/CallCalendar.Api --no-launch-profile --urls http://localhost:5000',
          url: `${BACKEND_URL}/health`,
          reuseExistingServer: !process.env.CI,
          timeout: 240_000,
        },
        {
          command:
            'npm run build && npm run preview -- --port 5173 --strictPort',
          url: FRONTEND_URL,
          reuseExistingServer: !process.env.CI,
          timeout: 240_000,
        },
      ],
})
