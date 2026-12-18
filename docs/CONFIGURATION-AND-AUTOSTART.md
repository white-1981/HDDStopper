# Конфигурация, автозапуск и логирование

## Конфигурация (`HDDStopper.xml`)

Настройки приложения хранятся в XML-файле `HDDStopper.xml` рядом с исполняемым файлом (`AppConstants.ConfigPath`). За чтение и запись отвечает `ConfigProvider` (через `XmlReader` с запрещённым DTD и `XDocument`), а за жизненный цикл — `ConfigService`.

### Параметры `Config`

| Параметр | Тип | По умолчанию | Описание |
| --- | --- | --- | --- |
| `IsDarkTheme` | `bool` | Определяется по ОС | Тёмная (`true`) или светлая (`false`) тема. При отсутствии файла берётся из `ThemeDetector.IsSystemDark()`. |
| `IsAutostart` | `bool` | `false` | Включён ли автозапуск через Планировщик задач. |
| `IsStartInTray` | `bool` | `false` | Не показывать главное окно при обычном запуске. |
| `IsAutoStop` | `bool` | `true` | Включена ли автоматическая остановка дисков по простою. |
| `IdleSeconds` | `int` | `1800` (30 мин) | Время бездействия в секундах (минимум `1`). |
| `PanelOpacity` | `int` | `70` | Непрозрачность панелей (`Theme.Surface` / `Theme.Header`) в процентах (`0`–`100`). |
| `Left`, `Top` | `double` | Центр экрана | Координаты окна. |
| `Width`, `Height` | `double` | `700` × `750` | Размеры окна (при первом запуске масштабируются пропорционально, если превышают `SystemParameters.WorkArea.Height`). |

Конфигурация сохраняется в `ConfigService.Dispose()` при выходе, а также при сворачивании/закрытии окна в трей (`WindowService.OnClosing`), чтобы изменения настроек не потерялись при длительной фоновой работе.

## Автозапуск (`AutostartService`)

Так как приложение имеет манифест с уровнем `requireAdministrator`, Windows при входе пользователя в систему **молча пропускает** обычные записи автозапуска в ветке реестра `Run`.

Поэтому `AutostartService` использует **Планировщик задач Windows** (`schtasks.exe`):
- Создаётся (или обновляется) задача с именем `HDDStopper` (`/Create /TN "HDDStopper" /XML "..." /F`).
- XML-описание задачи формируется в кодировке UTF-16 во временном файле и задаёт:
  - триггер входа текущего пользователя (`LogonTrigger`, `InteractiveToken`);
  - наивысшие доступные права (`RunLevel = HighestAvailable`) — запуск проходит без диалога UAC;
  - отсутствие ограничений при работе от батареи (`DisallowStartIfOnBatteries = false`, `StopIfGoingOnBatteries = false`) и бесконечный лимит времени выполнения (`PT0S`);
  - запуск текущего exe-файла с аргументом `--tray` (`AppConstants.TrayArgument`), чтобы окно не открывалось при входе в систему.
- При каждом старте приложения, если `Config.IsAutostart == true`, задача пересоздаётся, чтобы путь к `.exe` оставался актуальным при переносе программы.
- Вызовы `schtasks.exe` выполняются в пуле потоков (`Task.Run`) с таймаутом 15 секунд; ошибки записываются в лог.

## Логирование (Serilog)

Логирование настраивается в `App.OnStartup` через `Serilog`:
- **Путь:** `logs/HDDStopper-.log` рядом с exe (`AppConstants.LogPath`), с ежедневной ротацией (`RollingInterval.Day`).
- **Уровень:** `Debug` для приложения и `Warning` для пространства имён `Microsoft`.
- **Обогащение:** `ShortClassNameEnricher` (`HDDStopper.Logger`) добавляет короткое имя класса-источника (`SourceContext`) без длинного пространства имён.
- **Формат строки:** `{Timestamp:dd-MM-yyyy HH:mm:ss.fff} [{Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}`.
- Все логи и сообщения пользователю ведутся на русском языке; в UI логи не выводятся.
