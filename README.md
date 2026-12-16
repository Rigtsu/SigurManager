# SigurManager 1.0.0

Настольное приложение для Windows на C# и WPF. Подключается к Sigur API и формирует Excel-отчёт «Список персонала».

## Запуск для пользователей

1. Скачайте `SigurManager-1.0.0-win-x64.zip` из GitHub Releases.
2. Распакуйте архив целиком в любую папку.
3. Запустите `SigurManager.exe` из распакованной папки.
4. В настройках окна входа укажите адрес доступного сервера Sigur и нажмите «Сохранить и перезагрузить».
5. Войдите под своей учётной записью, выберите персонал и папку для отчёта, затем нажмите «Получить отчёт».

Сборка предназначена для 64-разрядной Windows. .NET отдельно устанавливать не требуется. Для открытия и автоматического удаления отчёта после закрытия книги через функцию удаления требуется Microsoft Excel. Для создания файла Excel устанавливать не нужно.

Приложение хранит настройки в профиле пользователя Windows. Сохранённые учётные данные находятся в Диспетчере учётных данных Windows. Реальные пароли и токены не следует добавлять в файлы конфигурации.

## Запуск для разработчиков

Откройте `SigurManager.sln` в Visual Studio с поддержкой .NET 8 и нажмите F5.

Из PowerShell в корне проекта

```powershell
dotnet restore SigurManager.sln
dotnet build SigurManager.sln
dotnet run --project SigurManager/SigurManager.csproj
```

Для автономной публикации Windows x64

```powershell
dotnet publish SigurManager/SigurManager.csproj -c Release -r win-x64 --self-contained true
```

## Ветки

| Ветка | Назначение |
| --- | --- |
| `master` | Стабильные версии проекта. |
| `develop` | Основная ветка разработки. |
| `release/1.0.0` | Подготовка версии 1.0.0. |
| `feature/api-integration` | Подключение к API и обработка HTTP. |
| `feature/authentication` | Вход и передача токена API. |
| `feature/personnel-report-options` | Excel-отчёт по персоналу и его параметры. |
| `feature/user-experience` | Настройки, история отчётов и оформление окон. |
| `feature/personnel-report-improvements` | Точки доступа, выбор персонала и загрузка карт. |
