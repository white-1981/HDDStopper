# Работа с дисками и WinAPI

Вся низкоуровневая логика обнаружения, опроса состояния и остановки жёстких дисков инкапсулирована в `HDDStopper.Models.Disks` (`DiskProvider` и вспомогательные статические детекторы), а фоновым циклом и автоостановкой управляет `HDDStopper.Services.DiskService`.

## Обнаружение физических HDD

При старте `DiskService` асинхронно (через `Task.Run`, чтобы не блокировать UI) вызывает `DiskProvider.GetHddList()`:

1. **Запрос WMI:** выполняется запрос `SELECT DeviceId, FriendlyName, Size, MediaType, BusType FROM MSFT_PhysicalDisk` в пространстве имён `root\Microsoft\Windows\Storage`.
2. **Фильтрация только HDD (`IsHdd`):**
   - Если `MediaType == 3` (`HDD`), диск включается в список.
   - Если `MediaType == 0` (`Unspecified`, что часто бывает у драйверов контроллеров), проверяется шина `BusType`: допускаются только внутренние шины **SCSI (1)**, **ATA (3)**, **RAID (8)**, **SAS (10)**, **SATA (11)**. USB, SD, виртуальные диски и NVMe отсеиваются.
   - Для таких дисков вызывается `SeekPenaltyDetector.IncursSeekPenalty(number)` — `DeviceIoControl` с кодом `IOCTL_STORAGE_QUERY_PROPERTY` (`0x002D1400`, `StorageDeviceSeekPenaltyProperty = 7`). Если драйвер возвращает `IncursSeekPenalty != 0` или не поддерживает запрос (`null`), диск считается HDD.
3. **Буквы томов (`GetDriveLetters`):** перебираются фиксированные диски `DriveInfo.GetDrives()`, и для каждого тома `VolumeDiskDetector.GetDiskNumbers(letter)` через `IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS` (`0x00560000`) получает номера физических дисков, на которых расположен том.
4. **Определение системных дисков (`GetSystemDiskNumbers`):** собираются буквы томов, содержащих `Environment.SystemDirectory` (Windows) и файлы подкачки (WMI-запрос `SELECT Name FROM Win32_PageFileUsage`). Через `VolumeDiskDetector` они преобразуются в номера физических дисков и помечаются флагом `DiskInfo.IsSystem = true`.

## Опрос состояния и остановка (ATA Pass-Through)

`PowerModeDetector` общается напрямую с устройством `\\.\PhysicalDriveN` через `CreateFile` (`GENERIC_READ | GENERIC_WRITE`) и `DeviceIoControl` с кодом `IOCTL_ATA_PASS_THROUGH` (`0x0004D02C`), заполняя структуру `ATA_PASS_THROUGH_EX` (`AtaFlags = 0x01`, `TimeOutValue = 5`).

| Операция | ATA-команда | Код | Поведение |
| --- | --- | --- | --- |
| Проверка состояния (`IsStandby`) | `CHECK POWER MODE` | `0xE5` | Читает регистр `CurrentTaskFile[1]`. Значение `0x00` означает `SpinState.Stopped`, иное (без бита ошибки `0x01`) — `SpinState.Spinning`. **Не будит остановленный диск.** |
| Остановка шпинделя (`Standby`) | `STANDBY IMMEDIATE` | `0xE0` | Переводит диск в режим ожидания (останавливает вращение). Возвращает `true`, если команда принята без ошибки. |

> [!NOTE]
> Для открытия `\\.\PhysicalDriveN` с правами записи требуются права администратора (обеспечиваются манифестом `requireAdministrator`) и поддержка ATA-команд драйвером/диском. Если команда не поддерживается или нет прав, `GetSpinState` возвращает `SpinState.Unknown`, а `Stop` — `false`.

## Подтверждение для системных дисков

Остановка диска с Windows или файлом подкачки может привести к зависанию системы. Поэтому в `DisksViewModel` команды `StopDiskCommand` и `StopAllDisksCommand` перед отправкой `StopDiskMessage` проверяют `DiskInfo.IsSystem`. Если среди выбранных дисков есть системные, отправляется синхронный запрос `ConfirmRequestMessage`, который `WindowService` показывает пользователю в виде предупреждающего `MessageBox` с кнопками Да/Нет.

## Мониторинг активности и автоостановка

После загрузки списка дисков `DiskService` запускает бесконечный цикл `RefreshDisksLoopAsync` с интервалом `AppConstants.DiskRefreshInterval` (**5000 мс**). На каждой итерации для каждого диска в пуле потоков запрашиваются:
- текущее состояние вращения (`DiskProvider.GetSpinState`);
- счётчик операций чтения и записи (`DiskProvider.GetActivityCount` → `DiskActivityDetector.GetOperationCount`).

`DiskActivityDetector` использует `DeviceIoControl` с кодом `IOCTL_DISK_PERFORMANCE` (`0x00070020`) и суммирует 32-битные поля `ReadCount` (смещение 40) и `WriteCount` (смещение 44).

**Почему опрос не сбрасывает таймер простоя:** `IOCTL_DISK_PERFORMANCE` читает счётчики драйвера томов/дисков, а команды `IOCTL_ATA_PASS_THROUGH` (`CHECK POWER MODE`) идут в обход этого счётчика и не пробуждают шпиндель.

### Алгоритм `AutoStopIfIdle`

Для каждого диска в словаре `lastActivity` хранится пара `(Count, Since)`:
1. Если счётчик недоступен (`null`), изменился с прошлого замера или диск не в состоянии `Spinning`, метка времени `Since` обновляется на текущее время (`DateTime.UtcNow`).
2. Диск останавливается автоматически, только если одновременно выполняются все условия:
   - счётчик операций не изменился (`!changed`);
   - `disk.State == SpinState.Spinning`;
   - `!disk.IsStopping`;
   - `!disk.Info.IsSystem` (**системные диски автоматически никогда не останавливаются**);
   - `automationViewModel.IsAutoStopEnabled == true`;
   - прошло не менее `automationViewModel.IdleSeconds` секунд с момента `Since`.
