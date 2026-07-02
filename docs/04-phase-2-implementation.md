# Реалізація етапу 2: платна доробка

## Ціль

Доробити MVP до сервісу, придатного для регулярного імпорту великих обсягів даних, з dashboard, операційним контролем і production-якістю.

## Frontend

- React + Vite або Next.js, залежно від вимог деплою.
- Dashboard:
  - велике число загальної економії;
  - Top 5 закупівельників;
  - Top 5 постачальників;
  - кнопка запуску імпорту;
  - відображення останнього import run;
  - loading, empty, error states.
- Фільтри:
  - період;
  - CPV;
  - статус;
  - замовник;
  - постачальник.

## Production ETL

- Фоновий worker замість синхронного HTTP-запуску.
- Scheduler для регулярного імпорту.
- Cursor-based або date-window based pagination.
- Retry policy з exponential backoff.
- Rate limiting під фактичні обмеження Prozorro API.
- Batch persistence або bulk insert/update.
- Захист від дублювання при паралельних імпортах.

## База даних та аналітика

- Перевірка query plans на реальних обсягах.
- Додаткові composite indexes під фільтри dashboard.
- Materialized views або pre-aggregated tables для важких звітів.
- Міграції EF Core як частина CI/CD.
- Архівація raw JSON або винесення його в окреме сховище, якщо обсяг стане критичним.

## Observability

- Structured logging.
- Correlation ids для import run.
- Health checks PostgreSQL і зовнішнього API.
- Metrics:
  - кількість запитів до Prozorro;
  - швидкість імпорту;
  - помилки;
  - retry count;
  - тривалість analytics-запитів.
- Grafana/Prometheus або сумісна платформа моніторингу.

## Тести

- Unit tests для фільтрів і мапінгу JSON.
- Integration tests з PostgreSQL через Testcontainers.
- Contract-like tests для прикладів JSON Prozorro.
- UI tests для dashboard flow.

## Deployment

- Production Dockerfile.
- Docker Compose для повного локального стенду.
- CI pipeline:
  - restore;
  - build;
  - test;
  - docker image build;
  - migration validation.
- Конфігурація через environment variables і secrets.

## Definition of Done

- dashboard працює з реальним API;
- імпорт виконується у фоні та не блокує HTTP-запити;
- сервіс витримує великий імпорт без втрати прогресу;
- analytics endpoints мають прийнятний час відповіді на великій БД;
- є тести, моніторинг і production-документація.
