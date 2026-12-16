# SigurManager

Настольное приложение на C# и WPF для работы с Sigur API и формирования отчётов.

## Ветки проекта

| Ветка | Назначение |
| --- | --- |
| `develop` | Основная ветка разработки. Здесь объединяются готовые изменения функциональных веток. |
| `feature/api-integration` | Подключение к API, HTTP-запросы, обработка ответов и ошибок. |
| `feature/authentication` | Вход пользователя, получение токена и его передача API-запросам. |
| `feature/personnel-report-options` | Excel-отчёт «Список персонала», данные сотрудников, отделов и параметры отчёта. |
| `feature/user-experience` | Удобство входа, настройки приложения, история отчётов и оформление окон. |
| `feature/personnel-report-improvements` | Доработки отчёта персонала, включая точки доступа, настройки открытия и удаления отчётов и размеры окна Reports. |

## Запуск

На Windows с .NET 8 SDK выполните:

```powershell
dotnet restore SigurManager.sln
dotnet build SigurManager.sln
dotnet run --project SigurManager/SigurManager.csproj
```

Укажите адрес доступного Sigur API в настройках приложения. Не добавляйте пароли и токены в Git.
