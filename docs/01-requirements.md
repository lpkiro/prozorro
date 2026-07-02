# Вимоги з тестового завдання Prozorro Data Mining

## Мета

Розробити сервіс для збору та аналітики даних Prozorro з акцентом на продуктивність бази даних і роботу з великими JSON-обсягами.

## Технологічні вимоги

- Backend: .NET 8+
- Database: PostgreSQL
- ORM: Entity Framework Core або Dapper
- Frontend: React, опціонально, але буде плюсом
- Docker / Docker Compose, опціонально, але буде плюсом

## Джерела даних

- Список тендерів: `https://public-api.prozorro.gov.ua/api/2.5/tenders?descending=1`
- Повні дані тендера: `https://public-api.prozorro.gov.ua/api/2.5/tenders/{id}`
- Приклад тендера: `https://public-api.prozorro.gov.ua/api/2.5/tenders/c674c3ea480a4eb1a089976ec840c6d9`
- Опис полів: `https://prozorro-api-docs.readthedocs.io/uk/latest/standard/tender.html`

## Ключові поля для аналітики

- `data.id`: унікальний ідентифікатор
- `data.items[].classification.id`: CPV-код, потрібний код `09310000-5`
- `data.status`: статус тендера
- `data.value.amount`: початковий бюджет тендера
- `data.procuringEntity.name`: замовник
- `data.contracts[].value.amount`: фінальна сума контракту, контрактів може бути декілька
- `data.awards[].suppliers[].name`: постачальник-переможець

## ETL

Потрібно реалізувати сервіс, який:

- опитує список тендерів через `/tenders?descending=1`;
- фільтрує тендери:
  - CPV-код `09310000-5`;
  - статус `complete`;
  - дата створення у грудні 2025 року;
- для кожного відібраного тендера отримує повні дані через `/tenders/{id}`;
- зберігає необхідні дані в PostgreSQL;
- проектує схему БД з урахуванням подальшої аналітики та потенційних мільйонів записів.

## Analytics API

Потрібно надати ендпоінти для:

- загальної економії бюджету: `sum(data.value.amount - data.contracts[i].value.amount)`;
- Top 5 закупівельників: групування за `procuringEntity.name` за сумою контрактів;
- Top 5 постачальників: групування за `awards.suppliers.name` за сумою контрактів.

## Frontend Dashboard

Потрібно створити сторінку, яка показує:

- загальну суму економії;
- таблицю або діаграму Top 5 закупівельників;
- таблицю або діаграму Top 5 постачальників;
- опціонально кнопку оновлення даних, яка запускає імпорт.

## Критерії оцінювання Middle level

- ефективна структура БД, типи даних, індекси, SQL-агрегації;
- чистота коду, зрозумілі назви, `README.md` з інструкцією запуску;
- Docker Compose як великий плюс;
- коректна concurrency-модель для API-запитів, rate limiting, `HttpClientFactory`;
- розподіл на шари Data / Domain / API, Repository / Service;
- обробка мережевих помилок і відсутніх JSON-полів.
