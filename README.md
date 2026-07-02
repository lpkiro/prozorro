# Prozorro Analytics

Сервіс для імпорту та аналітики закупівель Prozorro за тестовим завданням.

## Що реалізовано

- .NET 8 Web API.
- PostgreSQL.
- Static dashboard, який віддається самим API.
- Фоновий імпорт через in-process queue та `BackgroundService`.
- Scheduler імпорту, який можна увімкнути конфігурацією.
- Оптимізований feed scan через `opt_fields=status,dateCreated,procuringEntity,contracts,public_modified`.
- Фільтрація тендерів:
  - CPV `09310000-5`;
  - статус `complete`;
  - `dateCreated` у грудні 2025 року.
- Analytics endpoints:
  - загальна економія;
  - Top закупівельників;
  - Top постачальників.
- Health checks.
- Docker Compose для повного локального стенду.
- Unit tests для JSON-мапінгу Prozorro.

## Структура

```text
.
├── docs/
│   ├── task/                         # PDF тестового завдання
│   ├── screenshots/                  # UI скріншоти
│   └── *.md                          # аналіз і плани етапів
├── src/
│   └── Prozorro.Analytics.Api/
│       ├── Contracts/                # API DTO
│       ├── Data/                     # EF Core DbContext
│       ├── Domain/                   # сутності БД
│       ├── Services/                 # імпорт, аналітика, workers, health checks
│       ├── wwwroot/                  # dashboard
│       ├── Dockerfile
│       └── Program.cs
├── tests/
│   └── Prozorro.Analytics.Tests/
├── docker-compose.yml
└── Prozorro.Analytics.sln
```

## Передумови

Потрібно встановити:

- Docker Desktop;
- .NET SDK 8;
- доступ до `https://public-api.prozorro.gov.ua`.

Порти:

- API/dashboard: `5240`;
- PostgreSQL з host-машини: `55432`;
- PostgreSQL всередині Docker network: `5432`.

## Запуск з нуля через Docker

Цей варіант піднімає API і PostgreSQL контейнерами.

1. Перейдіть у корінь проекту:

```powershell
cd C:\Users\Ivan\prozorro
```

2. Якщо потрібен повністю чистий старт з порожньою БД, видаліть попередній volume:

```powershell
docker compose down -v
```

3. Запустіть повний стенд:

```powershell
docker compose up -d --build
```

4. Перевірте, що контейнери запущені:

```powershell
docker compose ps
```

5. Відкрийте dashboard:

```text
http://localhost:5240
```

6. Перевірте health:

```powershell
Invoke-RestMethod http://localhost:5240/health
Invoke-WebRequest http://localhost:5240/health/ready -UseBasicParsing
```

## Локальний запуск з коду

Цей варіант зручний для розробки: PostgreSQL у Docker, API запускається через `dotnet run`.

1. Запустіть тільки PostgreSQL:

```powershell
docker compose up -d postgres
```

2. Відновіть залежності:

```powershell
dotnet restore Prozorro.Analytics.sln
```

3. Запустіть API:

```powershell
dotnet run --project src\Prozorro.Analytics.Api --urls http://localhost:5240
```

4. Відкрийте:

```text
http://localhost:5240
http://localhost:5240/swagger
```

За потреби можна явно задати connection string:

```powershell
$env:PROZORRO_POSTGRES = "Host=127.0.0.1;Port=55432;Database=prozorro_analytics;Username=prozorro;Password=prozorro"
```

## Перший імпорт

Запустіть фоновий імпорт:

```powershell
Invoke-RestMethod -Method Post "http://localhost:5240/api/import/jobs?maxPages=1&maxDetails=50"
```

Перевірте останній запуск:

```powershell
Invoke-RestMethod http://localhost:5240/api/import/runs/latest
```

Після завершення імпорту натисніть кнопку refresh на dashboard або оновіть сторінку.

## Що означають кнопки на dashboard

- Refresh: перечитує вже імпортовану аналітику з локальної PostgreSQL.
- Import: ставить у чергу фоновий імпорт з Prozorro API.

Якщо БД порожня, Refresh не створить дані. Спочатку потрібно запустити Import.

## Чому імпорт може нічого не знайти

Prozorro `/tenders` є feed endpoint, а не search endpoint. Він підтримує `offset`, `limit`, `descending`, `mode`, `opt_fields`, але не дає прямого server-side фільтра по CPV, статусу, `dateCreated` чи постачальнику.

Тому імпорт працює у два кроки:

1. Feed читається з `opt_fields`, щоб дешево відсіяти тендери не зі статусом `complete` або не з грудня 2025.
2. `/tenders/{id}` викликається тільки для потенційних збігів, бо CPV і suppliers є у повному JSON.

Дефолтний offset:

```text
1767225600
```

Це старт біля `2026-01-01`, щоб crawler рухався назад до грудня 2025, а не починав з найновіших тендерів поточної дати.

## API

Health:

```text
GET /health
GET /health/ready
```

Import:

```text
POST /api/import/jobs?maxPages=1&maxDetails=50
GET  /api/import/runs/latest
GET  /api/import/runs/{id}
POST /api/import?maxPages=1&maxDetails=50
```

Analytics:

```text
GET /api/analytics/savings
GET /api/analytics/top-procurers?limit=5
GET /api/analytics/top-suppliers?limit=5
```

## Правила розрахунку

- Економія рахується по тендеру як `tender.value.amount - sum(tender.contracts[].value.amount)`, потім сумується по всіх імпортованих тендерах.
- Top закупівельників групується за `data.procuringEntity.name`.
- Top постачальників групується через зв'язок `contract.awardID -> awards[].id -> awards[].suppliers[]`, щоб сума конкретного контракту не множилась на всіх постачальників тендера.

## Конфігурація

Основні ключі в `appsettings.json` або environment variables:

```text
PROZORRO_POSTGRES
Prozorro__BaseUrl
Prozorro__MaxConcurrency
Prozorro__MinDelayMs
ImportDefaults__Offset
ImportDefaults__PageLimit
ImportScheduler__Enabled
ImportScheduler__IntervalMinutes
ImportScheduler__MaxPages
ImportScheduler__MaxDetails
RateLimiting__PermitLimit
```

Увімкнути scheduler для регулярного імпорту:

```powershell
$env:ImportScheduler__Enabled = "true"
```

Для Docker це налаштовується в `docker-compose.yml`.

## Тести і перевірка

Зібрати solution:

```powershell
dotnet build Prozorro.Analytics.sln
```

Запустити тести:

```powershell
dotnet test Prozorro.Analytics.sln
```

Перевірити Docker Compose конфігурацію:

```powershell
docker compose config
```

## Очищення локального середовища

Зупинити контейнери:

```powershell
docker compose down
```

Зупинити і видалити БД volume:

```powershell
docker compose down -v
```

Прибрати локальні build artifacts:

```powershell
Get-ChildItem -Recurse -Directory -Include bin,obj | Remove-Item -Recurse -Force
```

## Production notes

Для тестового завдання API створює схему БД через `EnsureCreated`, щоб проект легко запускався з нуля. Для production варто замінити це на EF migrations.

Фонова черга зараз in-memory. Для multi-instance deployment її потрібно замінити на durable queue або database-backed job table.
