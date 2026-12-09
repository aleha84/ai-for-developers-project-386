# 0004. Backend вынесен в `backend/`

- Статус: принято
- Дата: 2026-12-09

## Контекст

Frontend уже жил в `frontend/`, а backend был размазан по корню: solution и `Directory.Build.props` в корне, приложение в `src/`, тесты в `tests/`. Для одного web-проекта это лишняя вложенность и несимметричная структура.

## Решение

Backend целиком живёт в `backend/`: `CallCalendar.slnx`, `Directory.Build.props`, `CallCalendar.Api/` и `CallCalendar.Api.Tests/`. Папки `src/` и `tests/` внутри backend не используем: проект один, а имена `CallCalendar.Api` и `CallCalendar.Api.Tests` уже разделяют приложение и тесты.

`global.json` и `.editorconfig` остаются в корне: SDK-пин читается от текущего каталога, а editorconfig общий для C# и TS.

## Последствия

- Команды используют `backend/CallCalendar.slnx` и `backend/CallCalendar.Api`.
- `Directory.Build.props` в `backend/` накрывает оба проекта.
- Путь `src/CallCalendar.Api` в ADR-0001 считается историческим; актуальная раскладка — эта.
- Если появится второй production-проект, структуру можно пересмотреть и вернуть `src/`/`tests/`.
