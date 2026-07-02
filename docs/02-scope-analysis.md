# Аналіз обсягу: мінімум і платна доробка

## Висновок

Для тестового завдання достатньо зробити backend MVP, який демонструє правильну модель даних, імпорт з Prozorro API, збереження в PostgreSQL і аналітичні SQL-запити. Це закриває головні критерії оцінювання: база, ETL, API, архітектура, README і Docker Compose.

Frontend, production-ready імпорт мільйонів записів, observability, фонова черга та оптимізація під реальне навантаження є окремою комерційною доробкою. Вони важливі для продукту, але не обов'язкові для мінімальної перевірки кандидата.

## Безкоштовний етап 1: мінімум для здачі

Ціль: показати робочий backend і зрозумілу архітектуру без надмірного production scope.

Склад:

- .NET 8 Web API;
- PostgreSQL через Docker Compose;
- EF Core + Npgsql;
- нормалізована схема:
  - `tenders`;
  - `tender_items`;
  - `contracts`;
  - `suppliers`;
  - `tender_suppliers`;
  - `import_runs`;
- індекси для CPV, статусу, дати створення, замовника, сум контрактів;
- Prozorro API client через `HttpClientFactory`;
- ETL-сервіс:
  - читає список тендерів;
  - отримує деталі;
  - фільтрує `complete`, `09310000-5`, грудень 2025;
  - upsert-логіка для повторного запуску;
  - ліміт імпорту через параметр API, щоб тестовий запуск був контрольованим;
- analytics endpoints:
  - total savings;
  - top procuring entities;
  - top suppliers;
- Swagger;
- README з інструкцією запуску.

Обмеження етапу 1:

- без React dashboard;
- без background job queue;
- без складного rate limiting з адаптацією до відповідей API;
- без метрик Prometheus/Grafana;
- без пагінації всього історичного архіву Prozorro на мільйони записів у першому запуску;
- без окремих інтеграційних тестів з реальною БД, якщо це суттєво збільшує час.

## Платний етап 2: доробка до production-рівня

Ціль: перетворити MVP на сервіс, який стабільно імпортує великі обсяги даних, має зручний UI і контроль операцій.

Склад:

- React dashboard з віджетами, таблицями, refresh action і станами завантаження;
- background worker для імпорту;
- черга або scheduler для регулярного оновлення;
- повноцінний rate limiting, retry policy, backoff, circuit breaker;
- cursor-based імпорт усього потрібного періоду;
- батчеве збереження і bulk insert/update;
- materialized views або pre-aggregated tables для важких звітів;
- міграції БД і seed/demo сценарії;
- інтеграційні тести з Testcontainers;
- observability: structured logs, metrics, health checks;
- production Dockerfile, CI, security review;
- додаткові фільтри dashboard: дата, CPV, замовник, постачальник.

## Межа між етапами

Безкоштовний етап має довести компетентність і закрити вимоги тестового завдання на рівні працюючого MVP. Оплачуваний етап має покривати продуктову експлуатацію: швидкість на мільйонах записів, зручний UI, стабільний фоновий імпорт, моніторинг і якісну підтримку.
