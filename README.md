# Kpz.Lab3 — Field Service CRM API

Лабораторна №3 з КПЗ: REST API на ASP.NET Core (.NET 10) для варіанта 27 «CRM для виїзного сервісу».
Автентифікація — Keycloak (OpenID Connect), документація — OpenAPI + Scalar.

## Структура

```
Kpz.Lab3.Api/        Web API: контролери, сервісний шар, DTO, EF Core (міграції), авторизація
Kpz.Lab3.Tests/      інтеграційні тести (WebApplicationFactory, тестова схема автентифікації)
keycloak/            realm kpz (ролі, клієнти, тестові користувачі) і скрипт запуску
postman/             колекція Postman (OAuth 2.0 Authorization Code + PKCE)
loadtest/            сценарій k6, скрипти запуску та результати до/після оптимізації
docs/                openapi.json, приклади відповідей, вивід тестів
```

## Запуск

1. SQL Server у контейнері `kpz-sql` (як у лабораторній №2) і рядок підключення в user secrets:
   ```bash
   dotnet user-secrets set ConnectionStrings:KpzDb "Server=localhost,1433;Database=KpzLab3Db;User Id=sa;Password=<пароль>;TrustServerCertificate=True" --project Kpz.Lab3.Api
   ```
2. Keycloak: `./keycloak/start.sh` (http://localhost:8080, realm `kpz`).
3. API: `cd Kpz.Lab3.Api && dotnet run` → http://localhost:5080.
   У Development застосовуються міграції й наповнюється БД (20 000 заявок, `Seed:RequestCount`).
   Документація: http://localhost:5080/scalar, документ: http://localhost:5080/openapi/v1.json.
4. Тести: `dotnet test` (створює окрему БД `KpzLab3Tests`).

## Тестові облікові записи Keycloak (лише локальний realm)

Пароль усіх користувачів — `Kpz-Lab3-2026`.

| Користувач  | Роль        | Права |
|-------------|-------------|-------|
| admin1      | admin       | усе, зокрема довідники майстрів і матеріалів, видалення клієнтів |
| dispatcher1 | dispatcher  | клієнти, створення й планування заявок, перегляд усіх заявок |
| tech1       | technician  | майстер Id=1: лише власні заявки, роботи й матеріали |
| tech2       | technician  | майстер Id=2 |

Клієнти Keycloak: `kpz-docs` (Scalar), `kpz-postman` (Postman) — публічні, Authorization Code + PKCE (S256);
`kpz-test-cli` — password grant лише для автотестів і k6 у локальному середовищі.

## Навантажувальне тестування

```bash
./loadtest/run-load.sh after
```
k6 запускається в Docker (`grafana/k6:1.3.0`); результати — у `loadtest/results/<мітка>/`.
