import { defineConfig } from 'orval'

export default defineConfig({
  callCalendar: {
    input: '../contract/openapi/openapi.yaml',
    output: {
      target: './src/api/generated/call-calendar.ts',
      client: 'fetch',
      mode: 'single',
      clean: true,
    },
  },
})
