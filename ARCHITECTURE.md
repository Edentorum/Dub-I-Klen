# ARCHITECTURE.md — приложение «Дуб и Клён»

## 1. Общие сведения

- Тип: десктопное WPF-приложение, .NET 8 (`net8.0-windows`), C#.
- Namespace по умолчанию: `DubIKlen`.
- Корень проекта: `E:\Dis\AI\Dub-i-Klen`; `DubIKlen.csproj` лежит в корне.
- `AssemblyName` = `dub-i-klen` → на выходе `dub-i-klen.exe`.
- `Version` = `1.0.0`.
- БД: SQLite-файл `dub_klen.db` в `AppContext.BaseDirectory` (рядом с exe).
- NuGet-зависимость: `Microsoft.Data.Sqlite` 8.0.x. Без ORM, только параметризованные SQL-запросы.
- JSON — `System.Text.Json`. Изображения — WPF `BitmapDecoder` / `JpegBitmapEncoder` (без `System.Drawing`).
- Целевая сборка:
  `dotnet publish DubIKlen.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`

## 2. Структура проекта и владельцы

| Путь | Владелец (запись) |
|---|---|
| `ARCHITECTURE.md`, `TASKS.md`, `TZ.md`, `HELP.md`, `README.md` | Тимлид |
| `UI_SPEC.md`, `Styles/*`, `Resources/Themes/*` | UX/UI дизайнер |
| `Assets/*`, `ASSETS.md` | Графический дизайнер |
| `Models/*`, `Data/*`, `Services/*`, `Repositories/*`, `ViewModels/*` | Backend |
| `*.csproj` — только подключение NuGet-пакетов | Backend |
| `Views/*`, `MainWindow.xaml`, `App.xaml`, `App.xaml.cs`, `Converters/*` | Frontend |
| `BUGS.md`, `QA_REPORT.md`, `Tests/*` | QA |
| `.gitignore`, `.github/*`, `*.csproj` (версия/сборка), `CHANGELOG.md`, релизные скрипты | DevOps |

```
DubIKlen.csproj
App.xaml, App.xaml.cs
MainWindow.xaml, MainWindow.xaml.cs
Models/        Patient.cs, MedicalRecord.cs, ChangeLog.cs, Certificate.cs, Lookups.cs, UpdateInfo.cs
Data/          Database.cs, PatientRepository.cs, MedicalRecordRepository.cs, ChangeLogRepository.cs,
               CertificateRepository.cs, SettingsRepository.cs
Services/      PatientService.cs, MedicalRecordService.cs, ChangeLogService.cs, CertificateService.cs,
               ImageService.cs, UpdateService.cs, ThemeService.cs, ValidationException.cs
ViewModels/    ObservableObject.cs, RelayCommand.cs, MainViewModel.cs, PatientEditViewModel.cs,
               RecordEditViewModel.cs, HistoryViewModel.cs, UpdateViewModel.cs, CertificateItemViewModel.cs,
               PatientRow.cs
Views/         PatientEditWindow.xaml(.cs), RecordEditWindow.xaml(.cs), HistoryWindow.xaml(.cs),
               CertificateViewerWindow.xaml(.cs), UpdateWindow.xaml(.cs)
Converters/    BoolToVisibilityConverter.cs, InverseBoolConverter.cs, NullToVisibilityConverter.cs
Styles/        Styles.xaml, Icons.xaml
Resources/Themes/ Light.xaml, Dark.xaml
Assets/        app.ico, Icons/*.svg
Tests/         (QA)
```

## 3. База данных

`Database.Initialize(path)` создаёт файл и схему (idempotent — `CREATE TABLE IF NOT EXISTS`). На каждом соединении выполняется `PRAGMA foreign_keys = ON`. Даты в БД — TEXT: даты `yyyy-MM-dd`, дата-время `yyyy-MM-dd HH:mm:ss` (локальное время, `CultureInfo.InvariantCulture`).

```sql
CREATE TABLE IF NOT EXISTS Patients (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    LastName TEXT NOT NULL,
    FirstName TEXT NOT NULL,
    MiddleName TEXT NOT NULL DEFAULT '',
    BirthDate TEXT NOT NULL,
    PersonalNumber TEXT NOT NULL UNIQUE,
    Unit TEXT NOT NULL,
    Rank TEXT NOT NULL,
    Position TEXT NOT NULL,
    Phone TEXT NOT NULL DEFAULT '',
    Telegram TEXT NOT NULL DEFAULT '',
    MaxAccount TEXT NOT NULL DEFAULT '',
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS MedicalRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PatientId INTEGER NOT NULL REFERENCES Patients(Id) ON DELETE RESTRICT,
    IncidentDate TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    Status TEXT NOT NULL,
    Condition TEXT NOT NULL,
    SickUntilDate TEXT NULL,
    CreatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS ChangeLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PatientId INTEGER NOT NULL REFERENCES Patients(Id) ON DELETE RESTRICT,
    ChangedAt TEXT NOT NULL,
    ChangeDescription TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Certificates (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RecordId INTEGER NOT NULL REFERENCES MedicalRecords(Id) ON DELETE RESTRICT,
    Title TEXT NOT NULL,
    ImageData BLOB NOT NULL,
    ImportedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Settings (
    Key TEXT PRIMARY KEY,
    Value TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS IX_Patients_LastName ON Patients(LastName);
CREATE INDEX IF NOT EXISTS IX_MedicalRecords_PatientId ON MedicalRecords(PatientId);
CREATE INDEX IF NOT EXISTS IX_ChangeLogs_PatientId ON ChangeLogs(PatientId);
CREATE INDEX IF NOT EXISTS IX_Certificates_RecordId ON Certificates(RecordId);
```

КлючиSettings: `WindowState` (Maximized/Normal), `WindowLeft`, `WindowTop`, `WindowWidth`, `WindowHeight`.

## 4. Models

`Lookups` (константы и списки):
- Статусы: `"Дуб"`, `"Клён"`, `"Списан"`.
- Состояния: `"Болеет до даты"`, `"Длительно"`, `"Ожидает медицинской комиссии"`.
- Метод `Lookups.Conditions` / `Lookups.Statuses` — массивы строк для выпадающих списков.

Классы (свойства):

`Patient`: `int Id`; `string LastName`, `FirstName`, `MiddleName`; `DateTime BirthDate`; `string PersonalNumber`; `string Unit`, `Rank`, `Position`; `string Phone`, `Telegram`, `MaxAccount`; `DateTime CreatedAt`, `UpdatedAt`.

`MedicalRecord`: `int Id`; `int PatientId`; `DateTime IncidentDate`; `string Description`; `string Status`; `string Condition`; `DateTime? SickUntilDate`; `DateTime CreatedAt`.

`ChangeLog`: `int Id`; `int PatientId`; `DateTime ChangedAt`; `string ChangeDescription`.

`Certificate`: `int Id`; `int RecordId`; `string Title`; `byte[] ImageData`; `DateTime ImportedAt`.

`UpdateInfo`: `Version Version`; `string VersionText` (например `1.2.0`); `string ReleaseNotes`; `string DownloadUrl`; `string AssetName`.

## 5. Data (репозитории)

`Database`:
- `static string DbPath { get; }`
- `static void Initialize(string dbPath)` — сохраняет путь, создаёт БД/таблицы/индексы.
- `static SqliteConnection OpenConnection()` — открытое соединение с `PRAGMA foreign_keys = ON`.

`PatientRepository`: `List<Patient> GetAll()` (сортировка по LastName, FirstName, MiddleName); `Patient? GetById(int id)`; `int Insert(Patient p)`; `void Update(Patient p)`; `bool PersonalNumberExists(string personalNumber, int? excludeId)`.

`MedicalRecordRepository`: `List<MedicalRecord> GetByPatient(int patientId)` (сортировка IncidentDate DESC, Id DESC); `MedicalRecord? GetById(int id)`; `int Insert(MedicalRecord r)`; `void Update(MedicalRecord r)`.

`ChangeLogRepository`: `List<ChangeLog> GetByPatient(int patientId)` (ChangedAt DESC, Id DESC); `int Insert(ChangeLog entry)`.

`CertificateRepository`: `List<Certificate> GetByRecord(int recordId)` (метаданные: Id, RecordId, Title, ImportedAt; ImageData пустой); `Certificate? GetById(int id)`; `byte[]? GetImageData(int id)`; `int Insert(Certificate c)`; `void Delete(int id)`.

`SettingsRepository`: `string? Get(string key)`; `void Set(string key, string value)`.

## 6. Services

`ValidationException : Exception` — сообщение для пользователя на русском.

`PatientService`:
- `List<Patient> GetAll()`
- `int Create(Patient p)`: валидация; `CreatedAt = UpdatedAt = now`; вставка; запись в ChangeLogs: `"Создана карточка пациента: <ФИО>, личный номер <номер>"`.
- `void Update(Patient original, Patient edited)`: валидация; если изменений нет — выход; `UpdatedAt = now`; обновление; запись в ChangeLogs с перечнем изменений.
- `void Validate(Patient p)`: обязательные поля (Фамилия, Имя, Дата рождения, Личный номер, Подразделение, Звание, Должность); дата рождения не в будущем; `PersonalNumber` соответствует `^[А-ЯЁ]{2}-\d{6}$`; уникальность через репозиторий. Сообщения — понятные, на русском.
- `string GetLatestStatus(int patientId)` — статус последней записи или `"—"`.

`MedicalRecordService`:
- `List<MedicalRecord> GetByPatient(int patientId)`
- `int Create(MedicalRecord r)`: валидация; `CreatedAt = now`; вставка; ChangeLog: `"Добавлена запись от <дд.ММ.гггг>: Статус '<...>', Состояние '<...>'"`.
- `void Update(MedicalRecord original, MedicalRecord edited)`: валидация; изменения; обновление; ChangeLog: `"Изменена запись от <дд.ММ.гггг>: <перечень изменений>"`.
- `void Validate(MedicalRecord r)`: `IncidentDate` задана; `Status` и `Condition` — только из `Lookups`; при `Condition == "Болеет до даты"` — `SickUntilDate` обязательна и не раньше `IncidentDate`; иначе `SickUntilDate = null`.

`ChangeLogService`:
- `string BuildPatientChanges(Patient oldP, Patient newP)` — части вида `Фамилия: 'Иванов' -> 'Петров'`, объединённые `"; "`. Подписи полей: Фамилия, Имя, Отчество, Дата рождения, Личный номер, Подразделение, Звание, Должность, Телефон, Telegram, Макс.
- `string BuildRecordChanges(MedicalRecord oldR, MedicalRecord newR)` — подписи: Дата происшествия, Описание, Статус, Состояние, Болеет до.
- Даты в описании — `dd.MM.yyyy`.

`CertificateService`:
- `List<Certificate> GetByRecord(int recordId)`
- `int Add(int recordId, string title, string sourceFilePath)` — проверка расширения `.jpg/.jpeg/.png`; чтение файла; `ImageService.CompressToJpeg(...)`; `Title` (если пусто — имя файла без расширения); `ImportedAt = now`; вставка.
- `byte[] GetImageData(int id)`
- `void Delete(int id)`

`ImageService`:
- `static byte[] CompressToJpeg(byte[] sourceBytes, int maxDimension = 2000, int quality = 85)` — декодирование через WPF; уменьшение до maxDimension по большей стороне; белый фон для прозрачности; кодирование JPEG с качеством 85.

`UpdateService`:
- `string CurrentVersion` — `1.0.0` из сборки (три компонента).
- `Task<UpdateInfo?> CheckForUpdatesAsync(CancellationToken ct = default)` — GET `https://api.github.com/repos/Edentorum/Dub-I-Klen/releases?per_page=30`, заголовок `User-Agent: DubIKlen`. Учитывать только не-draft релизы; версия из `tag_name` (снимать ведущий `v`); сравнение SemVer с `CurrentVersion`; собрать Release Notes из всех релизов новее текущей версии (сверху новые, разделитель — пустая строка/`---`); ассет с именем `dub-i-klen.exe` → `browser_download_url`. Если новее нет или нет ассета — `null`. Исключения не пробрасывать наружу в фоновом режиме — обрабатывает вызывающий.
- `Task<string> DownloadUpdateAsync(UpdateInfo info, IProgress<int>? progress = null, CancellationToken ct = default)` — скачивает в `%TEMP%\DubIKlenUpdate\` (файл `dub-i-klen.exe`), возвращает путь.
- `void StartUpdater(string newExePath, bool restartNow)` — создаёт в `%TEMP%\DubIKlenUpdate\` скрипт PowerShell + cmd-лаунчер: ждёт завершения текущего процесса (PID), копирует новый exe поверх текущего (`Environment.ProcessPath`), при `restartNow=true` запускает его, удаляет скрипты. Запуск скрытый.
- При `restartNow=true` вызывающий код после `StartUpdater` завершает приложение (`Application.Current.Shutdown()`).

`ThemeService`:
- `static bool IsSystemDark()` — чтение `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` (0 → тёмная).
- `static void ApplyTheme(bool dark)` — замена словаря темы (`Resources/Themes/Dark.xaml` / `Light.xaml`) в `Application.Current.Resources.MergedDictionaries`.

## 7. ViewModels

`ObservableObject` (INotifyPropertyChanged, `SetProperty`), `RelayCommand` (ICommand), `RelayCommand<T>`.

`PatientRow`: `Patient Patient`; `string FullName`; `string LatestStatus`; прокси-свойства для DataGrid: `Id`, `LastName`, `FirstName`, `MiddleName`, `PersonalNumber`, `Unit`, `Rank`, `BirthDate`, `UpdatedAt`.

`MainViewModel`:
- `ObservableCollection<PatientRow> Patients` (отфильтрованный список); `PatientRow? SelectedPatient`; `string SearchText` (при изменении — фильтрация по ФИО и PersonalNumber, без учёта регистра); `UpdateInfo? AvailableUpdate`; `bool HasUpdate`.
- `void Refresh()` — перечитать пациентов, сохранить выбранного по Id, применить фильтр и статусы.
- `string GetLatestStatus(int patientId)` → через `PatientService`.
- `Task CheckForUpdatesSilentlyAsync()` — фоновая проверка, ошибки глушит, обновляет `AvailableUpdate`/`HasUpdate`.
- `Task<UpdateInfo?> CheckForUpdatesManualAsync()` — ручная проверка (ошибки возвращает через исключение/результат — решает реализация; UI показывает сообщение).

`PatientEditViewModel`:
- свойства полей: `LastName`, `FirstName`, `MiddleName`, `DateTime? BirthDate`, `PersonalNumber`, `Unit`, `Rank`, `Position`, `Phone`, `Telegram`, `MaxAccount`; `bool IsNew`; `string Title`.
- `bool TrySave(out string error)` — создаёт/обновляет; `Patient? SavedPatient`.
- ctor: `PatientEditViewModel(Patient? existing, PatientService service)`.

`RecordEditViewModel`:
- свойства: `DateTime? IncidentDate`, `string Description`, `string Status`, `string Condition`, `DateTime? SickUntilDate`, `bool IsSickUntilEnabled` (Condition == "Болеет до даты"), `string Title`.
- `ObservableCollection<CertificateItemViewModel> Certificates`.
- `bool TrySave(out string error)`.
- `void ReloadCertificates()`, `void AddCertificate(string filePath, string title)`, `void DeleteCertificate(int certificateId)`, `byte[]? GetCertificateImage(int certificateId)`.
- ctor: `RecordEditViewModel(int patientId, MedicalRecord? existing, MedicalRecordService recordService, CertificateService certificateService)`.

`CertificateItemViewModel`: `int Id`; `string Title`; `DateTime ImportedAt`; `string ImportedAtText` (`dd.MM.yyyy HH:mm`).

`HistoryViewModel`: `string Header`; `ObservableCollection<ChangeLog> Items`; ctor `(int patientId, string patientName, ChangeLogRepository repo)`.

`UpdateViewModel`:
- `string CurrentVersion`, `string NewVersion`, `string ReleaseNotes`, `bool IsBusy`, `string StatusText`, `int Progress`.
- `Task<bool> DownloadAsync(CancellationToken ct = default)` — скачивает, обновляет `StatusText`/`Progress`; при успехе запоминает путь.
- `void Install(bool restartNow)` — запускает апдейтер; при `restartNow=true` вызывает `Application.Current.Shutdown()`.
- `string? DownloadError`.

## 8. Views (Frontend)

- `MainWindow.xaml`: Menu «Помощь» → «Проверить обновления»; строка поиска; кнопка «Добавить пациента»; DataGrid пациентов (ФИО, Личный номер, Подразделение, Статус); панель выбранного пациента (данные + кнопки «Редактировать», «История изменений», «Добавить запись»); DataGrid записей (Дата, Статус, Состояние, Болеет до, Описание) + «Изменить запись», «Справки…» (открывает редактирование записи, где и справки); внизу — баннер обновления (TextBlock + кнопка «Обновить», видим при `HasUpdate`) и версия.
- Окно `PatientEditWindow`: поля пациента, маска PersonalNumber (PreviewTextInput, вставка, TextChanged — фильтрация), валидация при сохранении, сообщение об ошибке.
- `RecordEditWindow`: поля записи; `SickUntilDate` активна только при «Болеет до даты»; блок «Справки»: список (Title, ImportedAt), кнопки «Добавить», «Открыть», «Удалить»; диалог выбора JPG/PNG; ввод названия.
- `HistoryWindow`: список журнала (дата-время, описание).
- `CertificateViewerWindow`: просмотр изображения из BLOB: зум колесиком, панорамирование перетаскиванием, кнопка закрытия; без временных файлов.
- `UpdateWindow`: текущая/новая версия, Release Notes, прогресс, выбор: «Обновить сейчас» / «После завершения работы» / «Закрыть».
- `App.xaml`: словари `Resources/Themes/Light.xaml`, `Styles/Styles.xaml`, `Styles/Icons.xaml`; `App.xaml.cs`: `Database.Initialize(Path.Combine(AppContext.BaseDirectory, "dub_klen.db"))`, `ThemeService.ApplyTheme(ThemeService.IsSystemDark())`, показ `MainWindow`.
- `MainWindow.xaml.cs`: восстановление и сохранение состояния окна (SettingsRepository), открытие диалогов, вызовы проверки обновлений при загрузке.

## 9. Оформление и темы

`Resources/Themes/Light.xaml` и `Dark.xaml` — кисти (ключи): `Brush.Window`, `Brush.Panel`, `Brush.Surface`, `Brush.Border`, `Brush.Text`, `Brush.TextSecondary`, `Brush.Accent`, `Brush.AccentHover`, `Brush.AccentPressed`, `Brush.Danger`, `Brush.Selection`, `Brush.RowHover`, `Brush.InputBackground`, `Brush.InputBorder`.
`Styles/Styles.xaml` — стили контролов (Button, TextBox, ComboBox, DatePicker, DataGrid, Menu, ScrollBar и др.), только через `DynamicResource`.
`Styles/Icons.xaml` — `Geometry` с ключами `Icon.Search`, `Icon.Add`, `Icon.Edit`, `Icon.Delete`, `Icon.History`, `Icon.Record`, `Icon.Certificate`, `Icon.Update`, `Icon.Save`, `Icon.Cancel`, `Icon.Close`, `Icon.Patient`.
`Assets/Icons/*.svg` — те же иконки; `ASSETS.md` — реестр. `Assets/app.ico` — иконка приложения (16/32/48/256).

## 10. Сборка, Git, релиз

- `DubIKlen.csproj`: `TargetFramework net8.0-windows`, `UseWPF true`, `AssemblyName dub-i-klen`, `Version 1.0.0`, `ApplicationIcon Assets\app.ico`, `RootNamespace DubIKlen`.
- `dotnet build` → 0 ошибок.
- `dotnet publish ... -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true` → `dub-i-klen.exe`.
- Копия exe: в `Release` проекта и на Рабочий стол пользователя.
- Git: `master` переименовать в `main`; remote `origin` — GitHub; `gitflic` — GitFlic; push в оба.
- `CHANGELOG.md` — ведёт DevOps.
- Публикация релиза на GitHub — только после подтверждения заказчика.

## 11. Критерии приёмки

1. `dotnet build` без ошибок; приложение запускается, создаёт `dub_klen.db` рядом с exe.
2. Все разделы ТЗ реализованы: пациенты, записи, журнал изменений, справки, поиск, статус, обновления, тема, состояние окна.
3. Маска личного номера блокирует недопустимый ввод и вставку.
4. Справки не создают временных файлов; просмотр с зумом и панорамированием.
5. Проверка обновлений не блокирует UI и не падает без интернета.
6. Сборка — один `dub-i-klen.exe`; запуск без установленного .NET.
7. Нет лишних функций сверх ТЗ.

## 12. Дополнения (29.12.2026): бэкап базы, меню, иконка

### 12.1. `Services/BackupService.cs`
```csharp
public sealed class BackupService
{
    public const string FileExtension = ".dkbak";
    public void Export(string destinationPath);      // ValidationException при ошибках
    public void Import(string sourcePath);            // ValidationException при ошибках
```
- `Export`: `VACUUM;` через `Database.OpenConnection()`; чтение `Database.DbPath`; сжатие Brotli (`CompressionLevel.SmallestSize`); шифрование AES-256-GCM: ключ — SHA-256 от фиксированной фразы приложения (`SecretPhrase`), nonce 12 байт, tag 16 байт. Формат файла: ASCII `DKBAK2\0` (7 байт) + nonce(12) + tag(16) + ciphertext.
- `Import`: проверка магии/длины; расшифровка (ошибка → `ValidationException("Файл не является архивом базы «Дуб и Клён» или повреждён.")`); распаковка Brotli; проверка заголовка `SQLite format 3\0`, `PRAGMA integrity_check` = `ok`, наличие таблиц `Patients`, `MedicalRecords`, `ChangeLogs`, `Certificates`, `Settings`; текущая БД копируется в `dub_klen.db.bak`, затем на её место пишутся расшифрованные байты.

### 12.2. Новые окна (Frontend)
- `Views/InfoWindow.xaml(.cs)` — окно с заголовком и прокручиваемым текстом: `public InfoWindow(string title, string text)`.
- Главное меню MainWindow:
  - «Файл» → «Сохранить базу…» (`SaveDatabaseMenuItem_Click`), «Открыть базу…» (`OpenDatabaseMenuItem_Click`);
  - «Помощь» → «Функционал» (`FeaturesMenuItem_Click`), «О программе» (`AboutMenuItem_Click`), «Проверить обновления».
- MainWindow создаёт `_backupService = new BackupService();`.
- «Сохранить базу…»: SaveFileDialog `*.dkbak` (имя по умолчанию `dub_klen_ГГГГ-ММ-ДД.dkbak`), `_backupService.Export`, сообщение об успехе/ошибке.
- «Открыть базу…»: OpenFileDialog `*.dkbak`, подтверждение замены текущей базы, `_backupService.Import`, `_vm.Refresh()`, сообщение.
- «О программе»: текст — название «Дуб и Клён», версия, назначение; «Автор идеи: Telegram: @Edentorum»; «Вопросы и предложения по программе: Telegram: @Edentorum»; репозитории: GitHub `https://github.com/Edentorum/Dub-I-Klen`, GitFlic `https://gitflic.ru/project/edentorum/dub-i-klen`.
- «Функционал»: список возможностей программы (пациенты, личный номер с маской и поиск, история происшествий, журнал изменений, справки, сохранение/открытие базы, автообновление, тема/окно). Обновлять при появлении нового функционала.

### 12.3. Иконка
- `Assets/app.ico` — круглая белая иконка с красным крестом (16/32/48/256, PNG внутри ICO). `ASSETS.md` обновляется.

### 12.4. Тесты (QA)
- `BackupService`: экспорт создаёт файл с магией `DKBAK2`; байты не являются открытым SQLite; импорт восстанавливает данные; чужой/повреждённый/обрезанный файл → `ValidationException` без изменения текущей БД.

## 13. Дополнения (30.12.2026): подразделения и дата перевода

### 13.1. Справочники `Models/Lookups.cs`
- `PatientUnits` (6): «ГАДн - Управление», «ГАДн - 1ГАБ», «ГАДн - 2ГАБ», «ГАДн - 3ГАБ», «ГАДн - ВУД», «ГАДн - ВОД» — подразделение карточки пациента («до заболевания»).
- `RecordUnits` = `PatientUnits` + «Рез.Бат.» (7) — подразделение записи («после заболевания»).

### 13.2. Модель и БД
- `MedicalRecord`: добавлены `string Unit` и `DateTime? TransferDate`.
- `Database.cs`: в `MedicalRecords` добавлены колонки `Unit TEXT NOT NULL DEFAULT ''`, `TransferDate TEXT NULL`; `Migrate(conn)` (вызывается из `Initialize`) через `PRAGMA table_info(MedicalRecords)` добавляет недостающие колонки `ALTER TABLE` и заполняет `Unit` старых записей из карточки пациента.
- `MedicalRecordRepository`: `SelectColumns`, `Insert`, `Update`, `AddParams`, `Map` — с `Unit` и `TransferDate`.

### 13.3. Сервисы
- `PatientService.Validate`: `Unit` должен входить в `Lookups.PatientUnits` (иначе `ValidationException("Выберите подразделение из списка.")`).
- `MedicalRecordService` принимает `PatientRepository` (конструктор `(records, logs, patients)`); `Validate`: `Unit` из `Lookups.RecordUnits`; если `Unit` != `Unit` карточки пациента → `TransferDate` обязательна (`ValidationException`), иначе `TransferDate = null`.
- `ChangeLogService.BuildRecordChanges`: добавлены строки «Подразделение» и «Дата перевода».

### 13.4. Интерфейс
- `PatientEditViewModel.Units` → `Lookups.PatientUnits`; `PatientEditWindow.xaml`: «Подразделение * (до заболевания)» — `ComboBox` с жёстким списком.
- `RecordEditViewModel` конструктор: `(patientId, patientUnit, existing, recordService, certificateService)`; свойства `Units` (`Lookups.RecordUnits`), `Unit`, `TransferDate`, `IsUnitChanged`, `IsTransferDateEnabled` (= `IsUnitChanged`); при возврате `Unit` к подразделению карточки `TransferDate` очищается; для новой записи `Unit` = подразделение карточки пациента.
- `RecordEditWindow` конструктор: `(patientId, patientUnit, existing, ...)`; в XAML добавлены поля «Подразделение * (после заболевания)» (`ComboBox`) и «Дата перевода в новое подразделение» (`DatePicker`, `IsEnabled="{Binding IsTransferDateEnabled}"`).
- `MainWindow.xaml`: в таблице записей добавлены колонки «Подразделение» и «Дата перевода»; вызовы `RecordEditWindow` передают `_vm.SelectedPatient.Unit`.

### 13.5. Тесты (QA)
- Добавлены: `Lookups_Units_Lists_Are_Correct`, `Patient_Unit_MustBeFromFixedList`, `Record_UnitChange_RequiresTransferDate_AndLogsChanges`, `Record_Unit_MustBeFromRecordList`, `RecordEditViewModel_TransferDate_Enabled_Only_WhenUnitDiffers`, `Database_Initialize_MigratesOldRecords_WithoutUnitColumns` (всего 24 теста).
