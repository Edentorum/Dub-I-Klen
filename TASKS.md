# TASKS.md — план работ по проекту «Дуб и Клён»

## Этап 0. Подготовка (Тимлид) — выполнено
- [x] .NET 8 SDK установлен (8.0.428), dotnet добавлен в PATH.
- [x] Клонирован GitHub-репозиторий в `E:\Dis\AI\Dub-i-Klen` (ветка `master`, 1 коммит).
- [x] Устав, `TZ.md`, `ARCHITECTURE.md`, `TASKS.md` подготовлены.

## Этап 1. Дизайн (UX/UI + Графический дизайнер)
- [ ] UX/UI: `UI_SPEC.md`, `Styles/Styles.xaml`, `Styles/Icons.xaml`, `Resources/Themes/Light.xaml`, `Resources/Themes/Dark.xaml`.
- [ ] Графический дизайнер: `Assets/app.ico`, `Assets/Icons/*.svg`, `ASSETS.md`.
- [ ] Тимлид: проверка соответствия ТЗ и `ARCHITECTURE.md`.

## Этап 2. Разработка (Backend + Frontend)
- [ ] Backend: `Models/`, `Data/`, `Services/`, `ViewModels/`; подключение NuGet `Microsoft.Data.Sqlite` в csproj.
- [ ] Frontend: `App.xaml(.cs)`, `MainWindow.xaml(.cs)`, `Views/*`, `Converters/*`.
- [ ] Тимлид: проверка контрактов и границ владения.

## Этап 3. QA
- [ ] Сборка `dotnet build`, запуск автотестов.
- [ ] Проверка чек-листа (маска, BLOB без временных файлов, офлайн-проверка обновлений, журнал изменений, поиск, тема, состояние окна).
- [ ] `BUGS.md` → исправления → повторная проверка → `QA_REPORT.md` с `QA APPROVED`.

## Этап 4. DevOps и релиз
- [ ] `.gitignore`, `CHANGELOG.md`, csproj (версия/сборка), публикация single-file exe.
- [ ] Копия exe на Рабочий стол и в папку Release.
- [ ] Git: ветка `main`, коммит, push в GitHub и GitFlic.
- [ ] Доклад заказчику; публикация GitHub Release — только после подтверждения.

## Definition of Done
- `dotnet build` — 0 ошибок; приложение запускается; БД создаётся рядом с exe.
- Все функции ТЗ реализованы; лишних функций нет.
- QA: `QA APPROVED`; багов нет.
- Exe собран и проверен; код в обоих репозиториях.
