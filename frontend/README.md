# Frontend

React + Vite + TypeScript.

## Команды

- `npm run dev` — dev-сервер на `http://localhost:5173`; запросы `/api` и `/health` проксируются на `http://localhost:5000`.
- `npm run build` — проверка типов (`tsc -b`) и production-сборка.
- `npm run lint` — Oxlint.
- `npm run api:generate` — перегенерировать SDK из `../contract/openapi/openapi.yaml`.

Сгенерированный клиент лежит в `src/api/generated/`. Править его руками нельзя: изменения вносятся в TypeSpec-контракт и генерацию.
