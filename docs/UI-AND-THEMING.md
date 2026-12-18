# Интерфейс, темы и системный трей

Представление реализовано на WPF в проекте `HDDStopper.Views`, а иконка и контекстное меню системного трея — в `HDDStopper.Services.TrayService` и `TrayMenuRenderer` на базе `System.Windows.Forms.NotifyIcon`.

## Главное окно и секции

`MainWindow` имеет фиксированные пропорции и не масштабируется пользователем (`ResizeMode="CanMinimize"`). В `WindowService.OnSourceInitialized` через `SetWindowLong` удаляются флаги `WS_MINIMIZEBOX` и `WS_MAXIMIZEBOX`, поэтому в заголовке остаётся только кнопка закрытия (сворачивание и закрытие всё равно прячут окно в трей).

Содержимое окна разделено на три пользовательских контрола (`Views/Controls/`):

1. **`DisksControl`** — верхняя и основная область:
   - Заголовок «HDD в системе», подзаголовок «Состояние дисков обновляется каждые 5 секунд» и кнопка «Остановить все» (`StopAllDisksCommand`).
   - Слева отображается изображение системного блока (`Resources/computer.png`), от которого к каждой карточке диска тянутся сглаженные кривые Безье (`Path`). Геометрию кривых рассчитывает `DiskLinkConverter` (учитывая `AlternationIndex`, количество строк и высоту строки; порты на краю системного блока распределяются с шагом 24 px вокруг середины списка). При наведении на карточку линия подсвечивается (`Theme.Link`), становится толще, а строка поднимается по `Panel.ZIndex`.
   - Карточка диска (`DiskItem`) показывает иконку `disk.png`, индикатор состояния (`Theme.Running` / `Disabled` / `Unknown`), название (`Диск N (C:, D:) [— системный]`), модель, объём, текстовый статус и кнопку «Остановить» (во время остановки `IsStopping = true` кнопка блокируется и отображается спиннер `Resources/Spinner.xaml`). При пустом списке выводится сообщение «HDD не найдены».
2. **`AutomationControl`** — панель настроек автоматизации:
   - Переключатель «Автоматически останавливать неиспользуемые диски» и выпадающий список «Время бездействия» (`IdleOptions` в `AutomationViewModel`: `1 сек`, `5 сек`, `10 сек`, `30 сек`, `1 мин`, `5 мин`, `10 мин`, `15 мин`, `30 мин`, `1 час`, `2 часа`).
   - Переключатель «Запускать вместе с Windows».
   - Переключатель «Запускать свёрнутым в трей».
   - Для переключателей используется кастомный стиль `SwitchToggleStyle` из `Controls.xaml` с анимацией ползунка (`TranslateTransform`) и заливки `OnTrack`.
3. **`StatusBarControl`** — нижняя строка состояния без фона:
   - Слева: кнопка переключения темы (солнце/луна) и кнопка с `Popup` (раскрывается вверх), содержащим ползунок «Прозрачность панелей» (`PanelOpacity`, 0–100%).
   - Справа: версия приложения `v{Version}` (из `Assembly.GetEntryAssembly()`).

## Система тем и акриловый фон (DWM)

- Словари ресурсов тем лежат в `Views/Themes/Light.xaml` и `Views/Themes/Dark.xaml` (ключи `Theme.*`). Общие неявные стили контролов находятся в `Views/Themes/Controls.xaml` (подключён в `App.xaml`) и используют исключительно `DynamicResource Theme.*`.
- Анимации кнопок реализованы через полупрозрачные оверлеи (`HoverBd`, `PressBd`, `CheckedBd`) с анимацией `Opacity`, чтобы не анимировать общие кисти словаря темы.
- При первом запуске (без файла конфигурации) `ConfigService` определяет системную тему через `ThemeDetector.IsSystemDark()`.
- `ThemeService` при старте и при получении `ThemeChangedMessage` подменяет словарь темы в `Application.Current.Resources.MergedDictionaries`, пересчитывает альфа-канал полупрозрачных панелей (`ApplyPanelOpacity`: `Theme.Surface` — `PanelOpacity%`, `Theme.Header` — `PanelOpacity% * 0.85`) и вызывает `WindowBackdrop.Apply(mainWindow, isDark)`.
- `WindowBackdrop.Apply` обращается к `dwmapi.dll`:
  - устанавливает атрибут `DWMWA_USE_IMMERSIVE_DARK_MODE` (`20`);
  - пытается включить акриловый материал `DWMWA_SYSTEMBACKDROP_TYPE` (`38`) со значением `3` (`BackdropAcrylic`) и расширяет рамку через `DwmExtendFrameIntoClientArea` (`Margins = -1`).
  - На Windows 11 22H2+ фон окна становится прозрачным (`Brushes.Transparent`), пропуская системный акрил; на старых версиях Windows происходит откат к сплошной кисти `Theme.Window`.

## Системный трей (`TrayService`)

`TrayService` создаёт `NotifyIcon` со следующими правилами взаимодействия:
- **Одиночный клик ЛКМ** — запускает таймер длиной `SystemInformation.DoubleClickTime`; если второй клик не пришёл, выполняет `StopAllDisksCommand`.
- **Двойной клик ЛКМ** — отменяет таймер одиночного клика и вызывает `WindowService.Show()`.
- **Контекстное меню (ПКМ)** — пункты «Открыть», «Остановить все», разделитель, «Выход» (`WindowService.Exit()`). Меню стилизовано с помощью `TrayMenuRenderer`: при каждой отрисовке он считывает цвета `Theme.*` из `Application.Resources`, накладывает полупрозрачные кисти поверх `Theme.Window` и скругляет углы окна меню (`ApplyRoundedRegion`).
- **Динамическая иконка** — загружается из WPF-ресурсов `Resources/Tray/`:
  - `loading-0`..`loading-7` (зелёный бэйдж со спиннером `| / - \`, `DispatcherTimer` 120 мс) — если хотя бы у одного диска `IsStopping == true` (высший приоритет);
  - `noise` (красный бэйдж) — если ни один диск не останавливается, но хотя бы у одного `State == SpinState.Spinning`;
  - `idle` — все диски остановлены или их состояние неизвестно.
