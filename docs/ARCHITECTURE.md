# Архитектура проекта

Решение `src/HDDStopper.slnx` организовано по паттерну **MVVM + DI** и разделено на 5 проектов (4 основных сборки и 1 тестовый проект).

## Структура решения и зависимости

```mermaid
flowchart TD
    Exe["HDDStopper (Exe / Сервисы и AppHost)"] --> Models["HDDStopper.Models (WMI, WinAPI, Config)"]
    Exe --> ViewModels["HDDStopper.ViewModels (VM и сообщения)"]
    Exe --> Views["HDDStopper.Views (WPF XAML и ресурсы)"]
    Views --> ViewModels
    ViewModels --> Models
    Tests["HDDStopper.Tests (xUnit)"] --> ViewModels
    Tests --> Models
```

| Проект | Назначение |
| --- | --- |
| `HDDStopper` | Точка входа (`App.xaml.cs`), контроль единственного экземпляра (`Mutex`), настройка Serilog и DI, глобальный перехват исключений, оркестратор жизненного цикла `AppHost`, инфраструктурные и прикладные сервисы (`DiskService`, `AutoStopService`, `AutostartService`, `TrayService`, `ThemeService`, `WindowService`, `ConfigService`). |
| `HDDStopper.Models` | Работа с дисками через WMI и WinAPI (`DiskProvider` и детекторы), модель и провайдер XML-конфигурации (`Config`, `ConfigProvider`), детектор системной темы (`ThemeDetector`), константы (`AppConstants`). |
| `HDDStopper.ViewModels` | ViewModel-классы на базе `CommunityToolkit.Mvvm` (`MainWindowViewModel`, `DisksViewModel`, `AutomationViewModel`), обёртки моделей (`DiskItem`, `IdleOption`) и классы сообщений (`Messages/*`). |
| `HDDStopper.Views` | Главное окно (`MainWindow`), пользовательские контролы (`DisksControl`, `AutomationControl`, `StatusBarControl`), конвертеры (`DiskLinkConverter`), словари тем (`Light.xaml`, `Dark.xaml`, `Controls.xaml`) и поддержка DWM-акрила (`WindowBackdrop`). |
| `HDDStopper.Tests` | Модульные тесты на `xUnit` для `DiskItem` и `DisksViewModel`. |

## Внедрение зависимостей (DI)

Каждый слой регистрирует свои типы в собственном методе расширения `ServiceCollectionExtension.cs`. Все сервисы, ViewModel, модели конфигурации и главное окно регистрируются как **синглтоны**.

- Точка входа `App.OnStartup` регистрирует `IMessenger` (`WeakReferenceMessenger.Default`), логирование (`Serilog`), последовательно вызывает `AddModels()`, `AddViewModels()`, `AddViews()` и регистрирует все сервисы с `AppHost`.
- При построении контейнера включены проверки `ValidateOnBuild = true` и `ValidateScopes = true`.
- Для всех классов используется стиль с первичными конструкторами (`class X(ILogger<X> logger, ...)`).

## Жизненный цикл приложения (`AppHost`)

Запуск и остановку всех сервисов координирует `HDDStopper.Hosts.AppHost`. Порядок запуска важен, поскольку сервисы устанавливают начальные значения во ViewModel до подписки на сообщения.

1. **`ConfigService.Start()`** — загружает `HDDStopper.xml` (если файла нет, определяет тему ОС и подгоняет размеры окна под рабочую область экрана).
2. **`AutoStopService.Start()`** — записывает настройки автоостановки из `Config` в `AutomationViewModel` и подписывается на `AutoStopSettingsChangedMessage`.
3. **`DiskService.Start()`** — подписывается на `StopDiskMessage` и запускает фоновую загрузку списка HDD и цикл опроса.
4. **`ThemeService.Start()`** — выставляет тему и прозрачность в `MainWindowViewModel`, применяет словарь ресурсов и DWM-акрил, затем подписывается на сообщения темы.
5. **`AutostartService.Start()`** — выставляет `IsAutostartEnabled` в `AutomationViewModel`, подписывается на `AutostartChangedMessage` и при необходимости актуализирует задачу в Планировщике.
6. **`WindowService.Start()`** — восстанавливает позицию и размер `MainWindow`, подписывается на события окна и показывает его (если не передан аргумент `--tray` и не включён запуск в трее).
7. **`TrayService.Start()`** — создаёт `NotifyIcon` с контекстным меню и подписывается на изменения коллекции дисков.

При завершении работы (`App.OnExit` → `AppHost.Stop()`) сервисы освобождаются в обратном порядке; `ConfigService.Dispose()` сохраняет текущую конфигурацию на диск.

## Шина сообщений (`IMessenger`)

ViewModel-слой полностью изолирован от системных API и сервисов `HDDStopper`: взаимодействие идёт через `WeakReferenceMessenger` из `CommunityToolkit.Mvvm`. Сервисы реализуют `IRecipient<T>` и вызывают `messenger.RegisterAll(this)` при старте и `messenger.UnregisterAll(this)` при `Dispose()`.

| Сообщение | Отправитель | Получатель | Назначение |
| --- | --- | --- | --- |
| `StopDiskMessage` | `DisksViewModel` | `DiskService` | Команда остановки конкретного `DiskItem`. |
| `ConfirmRequestMessage` | `DisksViewModel` | `WindowService` | Запрос подтверждения (Yes/No `MessageBox`) перед остановкой системного диска. |
| `AutoStopSettingsChangedMessage` | `AutomationViewModel` | `AutoStopService` | Обновление `IsAutoStop` и `IdleSeconds` в `Config`. |
| `AutostartChangedMessage` | `AutomationViewModel` | `AutostartService` | Обновление `Config.IsAutostart` и регистрация/удаление задачи Планировщика. |
| `StartInTrayChangedMessage` | `AutomationViewModel` | `WindowService` | Обновление `Config.IsStartInTray`. |
| `ThemeChangedMessage` | `MainWindowViewModel` | `ThemeService` | Смена светлой/тёмной темы и обновление `Config.IsDarkTheme`. |
| `PanelOpacityChangedMessage` | `MainWindowViewModel` | `ThemeService` | Изменение альфа-канала панелей (`Theme.Surface` / `Theme.Header`) и `Config.PanelOpacity`. |

## Единственный экземпляр и обработка ошибок

- **Единственный экземпляр:** в самом начале `App.OnStartup` создаётся именованный мьютекс `AppConstants.MutexName` (`Global\HDDStopper`). Если мьютекс уже занят, второй экземпляр тихо вызывает `Shutdown()` и завершается. При выходе мьютекс освобождается в `OnExit`.
- **Обработка исключений:** перехватываются `DispatcherUnhandledException` (UI-поток, отображает `MessageBox` и помечает `Handled = true`), `AppDomain.CurrentDomain.UnhandledException` (критические ошибки потоков) и `TaskScheduler.UnobservedTaskException` (фоновые задачи, помечаются `SetObserved()`). Все ошибки записываются в лог через Serilog.
