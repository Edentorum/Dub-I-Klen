# QA_REPORT.md — «Дуб и Клён»

Дата: 29.12.2026
Вердикт: **QA APPROVED**

## 1. Сборка
- `dotnet build DubIKlen.csproj -c Debug` — успешно: 0 ошибок, 0 предупреждений.
- `dotnet test Tests\DubIKlen.Tests\DubIKlen.Tests.csproj` — 12/12 тестов пройдено.

## 2. Автотесты (Tests/DubIKlen.Tests/CoreTests.cs)
- Создание пациента, изменение полей, запись `ChangeLogs` с форматом «Поле: 'старое' -> 'новое'».
- Валидация личного номера: латиница, неверное число цифр, отсутствие тире, буква в цифровой части — отклоняются.
- Уникальность личного номера — дубликат отклоняется.
- Обязательные поля (подразделение, должность) и дата рождения в будущем — отклоняются.
- Записи: «Болеет до даты» без даты — отклоняется; создание записи и смена статуса/состояния пишутся в журнал.
- Справки: вставка/чтение BLOB/удаление в репозитории.
- `ImageService.CompressToJpeg` — сжатие PNG в JPEG (проверены сигнатура JPEG).
- `UpdateService.CurrentVersionText` = `1.0.0`.

## 3. Smoke-тест приложения
- Запуск `dub-i-klen.exe` (Debug): окно «Дуб и Клён» создаётся, процесс работает.
- Рядом с exe автоматически создана `dub_klen.db` (53 248 байт) — схема БД инициализирована.

## 4. Аудит по чек-листу критических требований
- **Маска личного номера.** `PatientEditWindow`: перехват `PreviewTextInput`, вставки (`DataObject.Pasting`) и `TextChanged`; нормализация оставляет только 2 русские заглавные буквы, тире и 6 цифр; латиница и цифры в буквенной части отбрасываются. Серверная валидация — regex `^[А-ЯЁ]{2}-[0-9]{6}$`. Покрыто тестами.
- **Справки без временных файлов.** Импорт: чтение файла → сжатие WPF-кодеком → BLOB в SQLite. Просмотр: `BitmapImage` из `MemoryStream` с `BitmapCacheOption.OnLoad`; временные файлы не создаются. (Временная папка `%TEMP%\DubIKlenUpdate` используется только для загрузки обновления — не для справок.)
- **Отсутствие интернета при проверке обновлений.** `CheckForUpdatesAsync` вызывается в `try/catch` в фоновом `async`-методе, таймаут 15 с; ошибки в фоне не показываются. Ручная проверка показывает сообщение «Не удалось проверить обновления…».
- **История изменений.** `ChangeLogs` пополняется при создании карточки, изменении данных пациента, добавлении и изменении записи; проверено тестами.
- **Поиск и статус.** Поиск по ФИО/личному номеру (без учёта регистра), статус — из последней записи.
- **Тема и окно.** Тема определяется по `AppsUseLightTheme`; при первом запуске окно Maximized; состояние/размеры сохраняются в `Settings`.

## 5. Ограничения проверки
- Полный ручной UI-прогон (клики по всем формам) не выполнялся; проверены успешная сборка, создание главного окна, сервисы — автотестами.

## 6. Решение
Открытых дефектов нет. Проект передан DevOps-инженеру для релизной сборки.

## 7. Повторная проверка после правок интерфейса (тёмная тема)
- Стили ComboBox / ComboBoxItem: выпадающий список и выбранное значение используют кисти темы (читаемый текст на тёмном фоне).
- DatePicker: собственный шаблон поля (тема приложения); календарь — светлый попап с чёрным текстом (читаемые месяц, год и числа).
- Окно «История изменений»: применён стиль `AppWindowStyle` (фон окна = тема), отступ уменьшен до 12.
- Меню «Помощь»: стиль Menu/MenuItem в теме приложения.
- Добавлен `Tests/DubIKlen.Tests/UiSmokeTests.cs`: создание окон PatientEditWindow, RecordEditWindow, HistoryWindow с новыми шаблонами, открытие выпадающего календаря и списка.
- `dotnet test` — 13/13 пройдено; `dotnet build` — 0 ошибок, 0 предупреждений.

## 8. Повторная проверка: справки в истории изменений
- `CertificateService` принимает `(CertificateRepository, ChangeLogRepository)`; `MainWindow.xaml.cs` создаёт сервис с `_changeLogs`; `RecordEditViewModel` передаёт `patientId` в `Add`/`Delete`.
- `Add(patientId, recordId, title, sourceFilePath)` пишет в `ChangeLogs` «Добавлена справка «<название>»».
- `Delete(patientId, certificateId)` получает справку до удаления и пишет «Удалена справка «<название>»»; при отсутствии справки запись не создаётся.
- `Tests/DubIKlen.Tests/UiSmokeTests.cs`: создание `CertificateService` обновлено на `new CertificateService(new CertificateRepository(), logs)`.
- `Tests/DubIKlen.Tests/CoreTests.cs`: добавлен тест `CertificateService_Add_And_Delete_WriteChangeLog` — PNG генерируется в STA-потоке через `PngBitmapEncoder`; проверены возврат id, запись «Добавлена справка «Справка №1»», запись «Удалена справка «Справка №1»» и удаление справки из репозитория.
- `dotnet build DubIKlen.csproj -c Debug` — успешно: 0 ошибок, 0 предупреждений.
- `dotnet test Tests\DubIKlen.Tests\DubIKlen.Tests.csproj -c Debug` — 14/14 пройдено.
- Открытых дефектов нет. Вердикт: **QA APPROVED**.

## 9. Повторная проверка: сохранение/открытие базы (.dkbak), меню, иконка
- **Аудит BackupService.cs.** `Export`: проверка пароля/пути, `VACUUM`, чтение файла БД, сжатие Brotli (`SmallestSize`), AES-256-GCM с ключом PBKDF2-SHA256 (100 000 итераций, соль 16), запись `"DKBAK1\0"` + salt16 + nonce12 + tag16 + шифротекст; ключ обнуляется в `finally`. `Import`: проверка пароля/пути/существования файла, проверка magic и минимальной длины заголовка, расшифровка (при `CryptographicException` → `ValidationException`), распаковка Brotli, проверка заголовка SQLite, проверка `PRAGMA integrity_check` и наличия обязательных таблиц во временном файле во `%TEMP%` (удаляется в `finally`); замена БД только после успешной проверки, прежняя БД копируется в `.bak`.
- **Меню.** В `MainWindow.xaml`: «Файл» → «Сохранить базу…» (`SaveDatabaseMenuItem_Click`), «Открыть базу…» (`OpenDatabaseMenuItem_Click`); «Помощь» → «Функционал» (`FeaturesMenuItem_Click`, `InfoWindow`), «О программе» (`AboutMenuItem_Click`, `InfoWindow`), «Проверить обновления» (`CheckUpdatesMenuItem_Click`, ручная проверка с обработкой ошибок без интернета). Диалоги выбора файла, запрос пароля (`PasswordPromptWindow.Ask`), подтверждение замены текущей БД, сообщения об ошибках `ValidationException` и прочих исключениях присутствуют.
- **Иконка.** `Assets\app.ico` существует (8 982 байт); в `DubIKlen.csproj` задано `<ApplicationIcon>Assets\app.ico</ApplicationIcon>`.
- **Новые автотесты `CoreTests.cs` (4 шт.):**
  - `BackupService_Export_CreatesEncryptedFile_WithMagicHeader` — файл создан, первые 7 байт = ASCII `DKBAK1\0`, файл не начинается с `SQLite format 3` (данные зашифрованы).
  - `BackupService_ExportImport_RestoresDatabase` — создан пациент, `Export(dest, "test1234")`, добавлен второй пациент (2 в БД), `Import(dest, "test1234")` → в БД снова 1 пациент («АБ-123456», «Иванов»).
  - `BackupService_Import_WrongPassword_ThrowsAndKeepsCurrentDatabase` — неверный пароль → `ValidationException`; число пациентов (2) и байты файла БД не изменились.
  - `BackupService_Import_CorruptedOrTruncatedFile_ThrowsAndKeepsCurrentDatabase` — испорчен байт в середине → `ValidationException`; обрезанный файл → `ValidationException`; данные БД и байты файла БД не изменились.
  - Временные файлы создаются в `%TEMP%\DubIKlen_Tests\` и удаляются в `Dispose` (включая `.bak`).
- **Smoke-тест `UiSmokeTests`:** добавлено создание `InfoWindow("Функционал", "тестовый текст")`, показ, проверка `Title == "Функционал"` и закрытие. `PasswordPromptWindow.Ask` (модальный) не вызывался.
- Первый прогон: 16/18 — упали 2 новых теста из-за чтения файла БД при открытом пуле SQLite (ошибка тестовой обвязки, не BackupService); в тестах добавлен `SqliteConnection.ClearAllPools()` перед чтением байт БД, предупреждение xUnit2013 устранено.
- Итог: `dotnet build DubIKlen.csproj -c Debug` — 0 ошибок, 0 предупреждений; `dotnet test Tests\DubIKlen.Tests\DubIKlen.Tests.csproj -c Debug` — 18/18 пройдено.
- Открытых дефектов нет. `BUGS.md` без изменений. Вердикт: **QA APPROVED**.

## 10. Повторная проверка: шифрование бэкапа без пароля, сжатие дистрибутива
- **BackupService.cs.** `Export(string destinationPath)`: `VACUUM`; чтение файла БД; сжатие Brotli (`SmallestSize`); ключ — SHA-256 от фиксированной фразы приложения (`SecretPhrase`), шифрование AES-256-GCM (nonce 12, tag 16); формат файла: ASCII `DKBAK2\0` (7 байт) + nonce(12) + tag(16) + шифротекст. `Import(string sourcePath)`: проверка магии `DKBAK2\0` и минимальной длины; расшифровка (ошибка → `ValidationException`); распаковка Brotli; проверка заголовка `SQLite format 3\0`, `PRAGMA integrity_check` = `ok`, наличие таблиц `Patients`, `MedicalRecords`, `ChangeLogs`, `Certificates`, `Settings`; замена БД только после успешной проверки, прежняя БД — в `.bak`. Пароль нигде не запрашивается.
- **Frontend.** `Views/PasswordPromptWindow.xaml(.cs)` удалены; `MainWindow.xaml.cs`: «Сохранить базу…» и «Открыть базу…» вызывают `Export(dlg.FileName)` / `Import(dlg.FileName)` без пароля; текст «Функционал» — «архив .dkbak (сжат и зашифрован программно)».
- **Автотесты `CoreTests.cs` (обновлены):**
  - `BackupService_Export_CreatesEncryptedFile_WithMagicHeader` — первые 7 байт = ASCII `DKBAK2\0`, файл не начинается с `SQLite format 3`.
  - `BackupService_ExportImport_RestoresDatabase` — экспорт/импорт без пароля восстанавливает БД.
  - `BackupService_Import_ForeignFile_ThrowsAndKeepsCurrentDatabase` — текстовый файл → `ValidationException`, байты БД не изменились.
  - `BackupService_Import_CorruptedOrTruncatedFile_ThrowsAndKeepsCurrentDatabase` — испорченный байт и обрезанный файл → `ValidationException`, байты БД не изменились.
- **Сборка/тесты:** `dotnet build DubIKlen.csproj -c Debug` — 0 ошибок, 0 предупреждений; `dotnet test Tests\DubIKlen.Tests\DubIKlen.Tests.csproj -c Debug` — 18/18 пройдено.
- **Сжатый релизный exe:** `dotnet publish DubIKlen.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true` — успешно; `dub-i-klen.exe` = 72 725 819 байт (~69,4 МБ; было 163 839 987 байт / ~156 МБ).
- **Smoke-тест:** запуск сжатого exe — процесс запущен, окно открыто (HWND 394376), принудительно завершён после проверки.
- Открытых дефектов нет. `BUGS.md` без изменений. Вердикт: **QA APPROVED**.

## 11. Повторная проверка: подразделения (замечания доктора), v1.1.0
- **Справочники.** `Lookups.PatientUnits` — 6 подразделений («ГАДн - Управление», «ГАДн - 1ГАБ», «ГАДн - 2ГАБ», «ГАДн - 3ГАБ», «ГАДн - ВУД», «ГАДн - ВОД»); `Lookups.RecordUnits` — те же 6 + «Рез.Бат.» в конце. Проверено тестом `Lookups_Units_Lists_Are_Correct`.
- **Модель/БД.** `MedicalRecord.Unit`, `MedicalRecord.TransferDate`; в `Database.cs` колонки `MedicalRecords.Unit` и `TransferDate` + миграция `Migrate` (ALTER TABLE при отсутствии, заполнение `Unit` старых записей из карточки пациента); тест `Database_Initialize_MigratesOldRecords_WithoutUnitColumns` — старая БД без колонок открывается, запись получает подразделение карточки и пустую дату перевода.
- **Сервисы.** `PatientService`: `Unit` только из `PatientUnits` (`Patient_Unit_MustBeFromFixedList`). `MedicalRecordService` (конструктор с `PatientRepository`): `Unit` из `RecordUnits` (`Record_Unit_MustBeFromRecordList`), при отличии от подразделения карточки требуется `TransferDate` (`Record_UnitChange_RequiresTransferDate_AndLogsChanges`); при совпадении дата перевода очищается; изменения пишутся в историю («Подразделение: '…' -> '…'», «Дата перевода: '…' -> '…'»).
- **Интерфейс.** `PatientEditWindow` — «Подразделение * (до заболевания)» как `ComboBox`; `RecordEditWindow` — «Подразделение * (после заболевания)» (`ComboBox`) и «Дата перевода в новое подразделение» (`DatePicker`, `IsEnabled="{Binding IsTransferDateEnabled}"`), активируется при отличии от подразделения карточки и очищается при возврате (`RecordEditViewModel_TransferDate_Enabled_Only_WhenUnitDiffers`). В таблице записей MainWindow — колонки «Подразделение» и «Дата перевода».
- **Сборка/тесты:** `dotnet build DubIKlen.csproj -c Debug` — 0 ошибок, 0 предупреждений; `dotnet test Tests\DubIKlen.Tests\DubIKlen.Tests.csproj -c Debug` — 24/24 пройдено.
- Открытых дефектов нет. `BUGS.md` без изменений. Вердикт: **QA APPROVED**.
