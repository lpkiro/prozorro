# Етап 2: що реалізовано

## Backend

- Фоновий імпорт через in-process queue на `Channel`.
- `QueuedImportWorker`, який виконує import job поза HTTP request.
- `ScheduledImportWorker`, який можна увімкнути через `ImportScheduler__Enabled=true`.
- Status endpoints:
  - `POST /api/import/jobs`;
  - `GET /api/import/runs/latest`;
  - `GET /api/import/runs/{id}`.
- Throttle для Prozorro API:
  - `Prozorro:MaxConcurrency`;
  - `Prozorro:MinDelayMs`.
- Retry logic для тимчасових мережевих помилок.
- API rate limiting через fixed window limiter.
- Health checks:
  - `/health`;
  - `/health/ready` з перевіркою PostgreSQL та Prozorro API.

## Dashboard

- Dashboard доступний на `/`.
- Показує:
  - загальну економію;
  - Top закупівельників;
  - Top постачальників;
  - останній import run;
  - кнопку запуску фонового імпорту;
  - loading, empty та error states.

## Deployment

- Додано production `Dockerfile`.
- `docker-compose.yml` запускає повний стенд:
  - API;
  - PostgreSQL;
  - healthcheck БД;
  - конфігурацію через environment variables.

## Обмеження

- Черга імпорту in-memory, тому для multi-instance production потрібен durable queue/job storage.
- EF `EnsureCreated` залишено для простого запуску тестового завдання; для production потрібні migrations.
- Dashboard зроблено статичним assets-first підходом у API, щоб уникнути окремого frontend build/deploy pipeline у межах цього проекту.
