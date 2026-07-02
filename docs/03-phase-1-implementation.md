# Реалізація етапу 1: безкоштовний MVP

## Ціль

Створити backend MVP, який можна запустити локально, імпортувати обмежену кількість релевантних тендерів Prozorro у PostgreSQL і отримати аналітику через API.

## Архітектура

Проект: `src/Prozorro.Analytics.Api`

Шари в межах одного Web API проекту:

- `Domain`: сутності БД та DTO;
- `Data`: `DbContext`, конфігурації EF Core, репозиторні операції;
- `Services`: Prozorro API client, import service, analytics service;
- `Api`: minimal API endpoints.

## Схема БД

Таблиці:

- `tenders`
  - `id`
  - `prozorro_id`
  - `date_created`
  - `status`
  - `procuring_entity_name`
  - `value_amount`
  - `raw_json`
  - `imported_at`
- `tender_items`
  - `id`
  - `tender_id`
  - `classification_id`
- `contracts`
  - `id`
  - `tender_id`
  - `amount`
- `suppliers`
  - `id`
  - `name`
- `tender_suppliers`
  - `tender_id`
  - `supplier_id`
- `import_runs`
  - `id`
  - `started_at`
  - `finished_at`
  - `scanned_count`
  - `matched_count`
  - `imported_count`
  - `error`

Індекси:

- unique index на `tenders.prozorro_id`;
- index на `tenders.status`;
- index на `tenders.date_created`;
- index на `tenders.procuring_entity_name`;
- index на `tender_items.classification_id`;
- index на `suppliers.name`;
- index на `contracts.tender_id`.

## API етапу 1

- `POST /api/import?maxPages=1&maxDetails=50`
  - запускає контрольований імпорт;
  - параметри обмежують обсяг запитів до Prozorro API;
  - повертає статистику import run.
- `GET /api/analytics/savings`
  - повертає загальну економію.
- `GET /api/analytics/top-procurers?limit=5`
  - повертає Top N замовників за сумою контрактів.
- `GET /api/analytics/top-suppliers?limit=5`
  - повертає Top N постачальників за сумою контрактів.
- `GET /health`
  - health endpoint.

## Правила імпорту

- CPV: `09310000-5`.
- Status: `complete`.
- Date created: від `2025-12-01T00:00:00` до `2026-01-01T00:00:00`.
- Якщо у тендера немає контрактів або постачальників, запис тендера все одно може бути збережений, але аналітика враховує лише наявні суми.
- Повторний імпорт одного `prozorro_id` оновлює існуючі дані.

## Definition of Done

- проект збирається через `dotnet build`;
- БД піднімається через Docker Compose;
- API стартує локально;
- Swagger доступний у dev режимі;
- README описує запуск, імпорт і analytics endpoints;
- код не залежить від React або production-only інфраструктури.
