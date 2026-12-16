# SigurManager

## Ветка feature/authentication

Цель ветки — реализовать вход в Sigur и передачу токена последующим запросам API.

## Изменения

- Добавлены `AuthRequest`, `AuthResponse` и `AuthService` для авторизации.
- Добавлен `AuthTokenProvider` для хранения токена в приложении.
- `ApiService` передаёт Bearer-токен последующим запросам и отправляет запрос входа без старого токена.
- Добавлена форма входа с обработкой 401 и оранжевой панелью управления окном.
- Поддержана необязательная локальная конфигурация API.

## Проверка

```powershell
dotnet build SigurManager.sln
dotnet run --project SigurManager/SigurManager.csproj
```

Укажите адрес доступного API и проверьте вход с корректными и неверными данными. Пароли и токены не следует добавлять в Git.
