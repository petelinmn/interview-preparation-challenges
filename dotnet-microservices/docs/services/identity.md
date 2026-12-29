# Identity: пользователи и токены

Регистрирует, проверяет пароль и выдаёт JWT. Остальные сервисы к нему не обращаются: подпись они проверяют сами по публичному ключу.

| | |
|---|---|
| Порт | 5001 (снаружи `/api/auth`) |
| Хранилище | PostgreSQL `identity`, таблица `users` (уникальный `Email`) |
| Брокеры | не использует |

## API

| Метод | Кто | Ответы |
|---|---|---|
| `POST /auth/register` `{ email, password }` | все | `201` с токеном, `400`, `409` |
| `POST /auth/login` | все | `200` с токеном, `401` |
| `GET /auth/me` | с токеном | `200` |
| `PUT /auth/users/{id}/roles/{role}` | admin | `204`, `400`, `404` |

Администратор создаётся при старте из `Admin:Email` и `Admin:Password`.

## Токен

```mermaid
flowchart LR
    idn["Identity<br/>приватный ключ"] -->|"подписывает RS256"| jwt["JWT<br/>sub, email, role[]<br/>iss=shop-identity, aud=shop<br/>15 минут"]
    jwt --> gw["Gateway<br/>публичный ключ"]
    jwt --> s["Catalog, Basket, Ordering, Search<br/>публичный ключ"]
```

Асимметричная подпись: ключ для выпуска есть только у Identity. Утечка конфигурации любого другого сервиса не позволит подделать токен. С общим секретом (HS256) позволила бы.

## Приёмы безопасности

* **PBKDF2-HMAC-SHA256**, 210 000 итераций, соль 16 байт. Число итераций лежит в самой строке хэша, его можно повысить без сброса паролей.
* Сравнение хэшей за постоянное время (`CryptographicOperations.FixedTimeEquals`).
* Неизвестный email и неверный пароль дают один ответ и тратят сопоставимое время (проверяется фиктивный хэш).
* Уникальный индекс защищает от гонки двух регистраций.
* Gateway ограничивает `/api/auth` 20 запросами в минуту с одного IP.

## Чего здесь нет

Refresh-токенов, отзыва токенов, блокировки после неудачных попыток и подтверждения email. Новая роль начинает действовать только после повторного входа. В боевом проекте берут Keycloak, Entra ID или Duende.

## Код и тесты

[AuthEndpoints](../../src/Shop.Identity/Features/AuthEndpoints.cs), [PasswordHasher](../../src/Shop.Identity/Domain/PasswordHasher.cs), [Jwt](../../src/Shop.BuildingBlocks/Security/Jwt.cs). Тесты: [PasswordHasherTests](../../tests/Shop.UnitTests/Identity/PasswordHasherTests.cs), [JwtTests](../../tests/Shop.UnitTests/BuildingBlocks/JwtTests.cs), [IdentityTests](../../tests/Shop.IntegrationTests/Identity/IdentityTests.cs).
