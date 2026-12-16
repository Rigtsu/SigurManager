# SigurManager

## Ветка develop

Основная ветка разработки проекта. В ней объединяются готовые изменения из функциональных веток.

Настольное WPF-приложение на C# для работы с Sigur API.

## Возможности

- Вход в систему и передача токена при запросах к API.
- Загрузка сотрудников и структуры отделов.
- Формирование Excel-отчёта «Список персонала».
- Настройка отображения ФИО, примечаний и вложенности отделов.

## Запуск

На Windows установите .NET 8 SDK и выполните:

```powershell
dotnet restore SigurManager.sln
dotnet build SigurManager.sln
dotnet run --project SigurManager/SigurManager.csproj
```

Укажите адрес доступного сервера в `ApiSettings:BaseUrl`. Не добавляйте пароли и токены в Git.
