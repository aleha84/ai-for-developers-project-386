# 0005. Конверт ошибок API на RFC 9457 Problem Details

- Статус: принято
- Дата: 2026-12-10

## Контекст

Ошибки нужны на всех эндпоинтах, а клиент — сгенерированный Orval SDK — должен различать «гость прислал невалидное» и «сервер не смог». README фиксировал RFC 9457 и набор статусов, но не форму конверта, не словарь `code` и не границу между ошибками BLL и ошибками фреймворка (битый JSON, `415`).

## Решение

Тело любой ошибки — `application/problem+json` по RFC 9457; успех — сырой DTO без обёртки.

Поля присутствуют всегда: `type`, `title`, `status`, `detail`, `instance`, `traceId`, `code`. `instance` — путь запроса без query. `traceId` — W3C TraceId из `Activity.Current` (32 hex), один формат у наших и фреймворковых ошибок. `title` и `detail` — русские; `title` стабилен для кода, `detail` безопасен для показа гостю, включая 500 (без stack trace и внутренних сообщений).

`type` — относительная ссылка `/problems/<code>`. `code` — обязательный `snake_case`-токен причины; клиент его не парсит из `type`. Здесь фиксируются базовые коды: `validation_failed` (400 с `errors`), `invalid_request` (400 без разбора тела), `not_found` (404 маршрута), `method_not_allowed` (405), `unsupported_media_type` (415), `internal_error` (500). Доменные коды (`meeting_type_not_found`, `slot_unavailable`, …) назначают тикеты эндпоинтов и добавляют в общий реестр.

`errors` есть только у `validation_failed`: массив `{ field?, message }`, `field` — camelCase-имя поля запроса, порядок серверный. Словарь `field → string[]` из `ValidationProblemDetails` не используется.

Статусы: 400 — валидация, 404 — не найдено, 409 — конфликт состояния, 415 — неподдерживаемый тип, 500 — непредвиденная ошибка. `422` не используется: он говорит о содержимом запроса, а серверный сбой — про сервер.

TypeSpec: базовая `@error`-модель `ProblemDetails` с `@mediaTypeHint("application/problem+json")`; наследники через `extends` с литеральным `@statusCode`; `500` объявляется нумерованным ответом на каждой операции, потому что Orval типизирует `default` без литерального статуса.

Сервер: BLL не знает HTTP и возвращает `Result<T>`; `Exception == null` — ожидаемая ошибка, `Exception != null` ⇒ `500 internal_error` (инвариант `Success == false`). В `Api` живут `ProblemCatalog` (единственный реестр `code` → статус + `title`) и `ProblemResult : IResult`, который собирает тело; успех остаётся явным в эндпоинте.

Ошибки фреймворка (битый JSON, пустое тело, `415`, неизвестный маршрут) приводятся к конверту через `AddProblemDetails` + `UseExceptionHandler` + `UseStatusCodePages` + `CustomizeProblemDetails`. `AddProblemDetails` без `UseStatusCodePages` тело не пишет вообще. `RouteHandlerOptions.ThrowOnBadRequest = false` нужен, чтобы Development и Production совпадали: иначе в dev битый JSON даёт `500`.

## Рассмотренные варианты

- **Словарь `field → string[]` в `errors`** — совпадает с `ValidationProblemDetails` и дешевле, но массив объектов позволяет опустить `field` для ошибки формы и не привязывает контракт к типам ASP.NET.
- **`422` для семантической валидации** — точнее по RFC 9110, но добавляет клиенту вторую ветку «невалидно» и расходится с README, где `400` уже зафиксирован.
- **Кастомный `IProblemDetailsWriter`** — снимает зависимость от `Accept`, но требует `RemoveAll<IProblemDetailsWriter>()` и ручной сборки дефолтов (иначе пропадают `errors` и тело деградирует). Дефолтный писатель уже отдаёт `application/problem+json`.

## Последствия

- Каждая операция в TypeSpec объявляет свои ошибки; контрактные тесты проверяют тела ошибок и берут медиатип из контракта (сейчас хелпер жёстко ждёт `application/json`).
- Orval генерирует типы на каждый статус; SPA сужает по литеральному `status` — клиент не бросает исключение на non-2xx.
- Клиент с `Accept: text/html` получает `text/plain`-фолбэк вместо конверта — известное ограничение; SPA шлёт `Accept: */*`, навигация браузера в `/api/*` не поддерживается.
- Отсутствующие поля тела биндер не валидирует; это правило BLL и ответ `validation_failed`.
- Доменные коды и тексты добавляются в `ProblemCatalog`; тест следит, чтобы каждый код, который умеет вернуть BLL, был в реестре.
