# Разработка, сборка и тестирование

## Сборка и запуск

Все проекты нацелены на `.NET Framework 4.8` (`net48`) с `LangVersion=latest` и централизованным управлением версиями пакетов (`src/Directory.Packages.props`). Общие свойства сборки заданы в `src/Directory.Build.props`.

### Команды (Windows)

```powershell
# Сборка всего решения
dotnet build src/HDDStopper.slnx

# Запуск приложения (требуется консоль с правами администратора для работы с ATA/WMI)
dotnet run --project src/HDDStopper/HDDStopper.csproj

# Запуск свёрнутым в трей
dotnet run --project src/HDDStopper/HDDStopper.csproj -- --tray
```

> [!IMPORTANT]
> Для полноценной работы с физическими дисками (`CreateFile` на `\\.\PhysicalDriveN`) приложение запрашивает права администратора через `app.manifest` (`requireAdministrator`). При запуске через `dotnet run` консоль также должна быть запущена от имени администратора.

### Упаковка (Fody / Costura)

В `src/Directory.Packages.props` объявлены пакеты `Fody` и `Costura.Fody`, а в `src/HDDStopper/HDDStopper.csproj` закомментированы ссылки на них и цель очистки выходного каталога — при необходимости сборки в единый `.exe` их можно раскомментировать.

## Тестирование

Модульные тесты находятся в проекте `src/HDDStopper.Tests` (фреймворк `xUnit`, целевая платформа `net48`):
- `DiskItemTests.cs` — проверка форматирования заголовка (`Title`), размера (`SizeText` в ГБ/ТБ) и текстового статуса (`StatusText`) модели `DiskItem`.
- `DisksViewModelTests.cs` — проверка команд `StopDiskCommand`, `StopAllDisksCommand`, подтверждения остановки системных дисков (`ConfirmRequestMessage`) и состояния `IsStoppingAny`.

Запуск тестов:

```powershell
dotnet test src/HDDStopper.slnx
```
*(или `dotnet test src/HDDStopper.Tests`)*

## Соглашения по коду

- **Пространства имён:** file-scoped (`namespace HDDStopper.Services;`).
- **DI и конструкторы:** первичные конструкторы (`class DiskService(ILogger<DiskService> logger, ...)`), регистрация зависимостей цепочкой в `Extensions/ServiceCollectionExtension.cs` каждого проекта (все типы — синглтоны).
- **Ограничения `net48`:** тип `record` не используется (отсутствует `IsExternalInit` на `.NET Framework 4.8`).
- **Форматирование:**
  - отступы: табы в `.csproj`/`.props`, 4 пробела в `.cs` и `.xaml`;
  - в XAML атрибуты элементов располагаются по одному на строку;
  - цвета в XAML-стилях задаются только через `DynamicResource Theme.*`.
- **Язык:** комментарии, логи и пользовательские сообщения — на русском языке.
