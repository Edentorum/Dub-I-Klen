# TASKS.md — план работ по проекту «Дуб и Клён»

## Этап 0. Подготовка (Тимлид) — выполнено
- [x] .NET 8 SDK установлен (8.0.428), dotnet добавлен в PATH.
- [x] Клонирован GitHub-репозиторий в `E:\Dis\AI\Dub-i-Klen` (ветка `master`, 1 коммит).
- [x] Устав, `TZ.md`, `ARCHITECTURE.md`, `TASKS.md` подготовлены.

## Этап 1. Дизайн (UX/UI + Графический дизайнер) — выполнено
- [x] UX/UI: `UI_SPEC.md`, `Styles/Styles.xaml`, `Styles/Icons.xaml`, `Resources/Themes/Light.xaml`, `Resources/Themes/Dark.xaml`.
- [x] Графический дизайнер: `Assets/app.ico`, `Assets/Icons/*.svg`, `ASSETS.md`.
- [x] Тимлид: проверка соответствия ТЗ и `ARCHITECTURE.md`.

## Этап 2. Разработка (Backend + Frontend) — выполнено
- [x] Backend: `Models/`, `Data/`, `Services/`, `ViewModels/`; NuGet `Microsoft.Data.Sqlite` в csproj.
- [x] Frontend: `App.xaml(.cs)`, `MainWindow.xaml(.cs)`, `Views/*`, `Converters/*`.
- [x] Тимлид: проверка контрактов и границ владения; сборка — 0 ошибок.

## Этап 3. QA — выполнено
- [x] `dotnet build` — 0 ошибок, 0 предупреждений; автотесты — 12/12.
- [x] Чек-лист: маска PersonalNumber, BLOB без временных файлов, офлайн-проверка обновлений, журнал изменений, поиск, тема, состояние окна.
- [x] `BUGS.md` — открытых багов нет; `QA_REPORT.md` — `QA APPROVED`.

## Этап 4. DevOps и релиз — выполнено (кроме публикации релиза)
- [x] `.gitignore`, `CHANGELOG.md`, csproj (версия 1.0.0 / сборка), публикация single-file exe.
- [x] `dub-i-klen.exe` — в `bin\Release\net8.0-windows\win-x64\publish\` и на Рабочем столе.
- [x] Smoke-тест релизного exe: окно открывается, `dub_klen.db` создаётся рядом с exe.
- [x] Git: ветка `main`, коммит, push в GitHub и GitFlic.
- [ ] Публикация GitHub Release (`v1.0.0`, ассет `dub-i-klen.exe`) — ожидает подтверждения заказчика.

## Definition of Done
- `dotnet build` — 0 ошибок; приложение запускается; БД создаётся рядом с exe.
- Все функции ТЗ реализованы; лишних функций нет.
- QA: `QA APPROVED`; багов нет.
- Exe собран и проверен; код в обоих репозиториях.
