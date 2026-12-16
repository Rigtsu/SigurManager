# SigurManager

## Ветка feature/api-integration

Цель ветки — подготовить сетевую основу WPF-приложения для работы с Sigur API.

## Изменения

- Добавлен `ApiService` для HTTP-запросов через `HttpClient`, чтения JSON и обработки ошибок.
- Настроены Generic Host, регистрация сервисов и базовый адрес API.
- Модели сотрудников и связанные типы размещены в `Models/Employees`.

В сообщении коммита `a7302ea` упомянут PUT. В просмотренной версии `ApiService` доступны GET и POST.

## Сборка

```powershell
dotnet restore SigurManager.sln
dotnet build SigurManager.sln
```

Адрес сервера задаётся через `ApiSettings:BaseUrl`. Для запуска на Windows используйте `dotnet run --project SigurManager/SigurManager.csproj`.
