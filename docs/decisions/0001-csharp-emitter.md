# 0001. C# emitter для сервера отклонён

- Статус: принято
- Дата: 2026-12-08

## Контекст

README требует попробовать TypeSpec C# emitter, а если он не даёт пригодный код для minimal API и BLL/DAL — реализовать сервер по контракту и проверять совпадение тестами.

## Spike

Проверен `@typespec/http-server-csharp@0.58.0-alpha.34` на контракте `/health`.

Что генерируется:

- `output-type=all` — ASP.NET Core controllers (`ControllerBase`, `[ApiController]`), проект под `net9.0`, моки и `TypeSpec.Helpers`;
- `TypeSpec.Helpers` содержит `HttpServiceException` и `HttpServiceExceptionFilter` — exception-driven подход;
- DTO — изменяемые классы в неймспейсе `CallCalendar`, конфликтующем с `CallCalendar.Api`;
- `output-type=models` всё равно тянет `TypeSpec.Helpers` и не даёт minimal API.

## Решение

C# emitter не используем. Серверные DTO и minimal API-эндпоинты пишем вручную в `src/CallCalendar.Api`, совпадение с `contract/openapi/openapi.yaml` проверяем контрактными тестами.

## Последствия

- Контракт остаётся источником истины; генерация OpenAPI и Orval проверяется в CI.
- При добавлении эндпоинта добавляем контрактный тест.
- Решение пересматриваем, если emitter станет стабильным и научится minimal API без exception-based helpers.
