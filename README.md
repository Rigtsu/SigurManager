# SigurManager

## Ветка develop

Интеграционная ветка для объединения изменений SigurManager. В снимке после PR #4 содержит авторизацию и Excel-отчёт по персоналу.

## Возможности

- WPF-приложение на C# и .NET 8.
- Вход в Sigur и передача Bearer-токена API-запросам.
- Загрузка сотрудников, отделов и аудита.
- Формирование Excel-отчёта по персоналу с параметрами отображения.

## Сборка и запуск

На Windows с .NET 8 SDK выполните:

```powershell
dotnet restore SigurManager.sln
dotnet build SigurManager.sln
dotnet run --project SigurManager/SigurManager.csproj
```

Адрес API задаётся через `ApiSettings:BaseUrl`. Локальные настройки и учётные данные не добавляйте в Git.
