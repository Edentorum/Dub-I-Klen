# SUBAGENT_LOG.md — журнал контроля работы субагентов

Формат строки: `- ГГГГ-ММ-ДД ЧЧ:ММ | Роль | Что делаю / что сделано`
Правило: каждый субагент перед началом и после каждого значимого шага ДОПИСЫВАЕТ (append-only) строку в конец этого файла — «признаки жизни». Тимлид читает журнал и контролирует ход работы.
Файл общий: дозапись разрешена всем ролям; удалять и править чужие строки нельзя.

## Записи

- 2026-12-29 04:28 | Тимлид | Создан журнал контроля субагентов (по запросу заказчика); заведено правило в уставе.
- 2026-12-29 04:33 | Backend | Начало задачи: фиксация добавления/удаления справки в ChangeLogs; читаю CertificateRepository, CertificateService, RecordEditViewModel
- 2026-12-29 04:33 | Frontend | Начинаю правку MainWindow.xaml.cs: создание CertificateService через new CertificateRepository() и _changeLogs
- 2026-12-29 04:33 | Frontend | Готово: в MainWindow.xaml.cs строка создания сервиса заменена на _certificateService = new CertificateService(new CertificateRepository(), _changeLogs); больше изменений нет
- 2026-12-29 04:34 | Backend | Внесены правки: CertificateRepository.GetById, CertificateService (логирование Add/Delete в ChangeLogs, новый конструктор), RecordEditViewModel (передача patientId)
- 2026-12-29 04:34 | Backend | Сборка dotnet build DubIKlen.csproj -c Debug: успешно, 0 ошибок, 0 предупреждений. Задача завершена
- 2026-12-29 04:41 | QA | Начал повторную проверку: справки в истории изменений (изучаю проект и тесты)
- 2026-12-29 04:41 | QA | Изучил CertificateService, репозитории, RecordEditViewModel, MainWindow.xaml.cs и тесты; обновляю UiSmokeTests.cs и добавляю тест истории справок в CoreTests.cs
- 2026-12-29 04:42 | QA | Обновил UiSmokeTests.cs (new CertificateService(new CertificateRepository(), logs)), добавил тест CertificateService_Add_And_Delete_WriteChangeLog в CoreTests.cs; сборка 0 ошибок/0 предупреждений, тесты 14/14; обновил QA_REPORT.md (раздел 8, QA APPROVED)
- 2026-12-29 04:54 | Backend | Начал задачу: читаю ARCHITECTURE.md, Data/Database, существующие сервисы и csproj для BackupService
- 2026-12-29 04:54 | Графический дизайнер | Начинаю: перегенерация Assets\app.ico (белый круг с красным крестом) и обновление ASSETS.md
- 2026-12-29 04:56 | Графический дизайнер | Готово: Assets\app.ico перегенерирован (белый круг с красным крестом, прозрачный фон, светло-серая обводка; 16/32/48/256 PNG внутри ICO, 8982 байта); ASSETS.md обновлён; dotnet build DubIKlen.csproj -c Debug — успешно, 0 ошибок, 0 предупреждений
- 2026-12-29 04:56 | Backend | Создан Services/BackupService.cs (Export/Import: VACUUM, Brotli, AES-256-GCM, проверка целостности и таблиц); запускаю сборку
- 2026-12-29 04:57 | Backend | BackupService проверен сквозным сценарием (экспорт/импорт, неверный пароль, повреждённые файлы, .bak); сборка Debug: 0 ошибок, 0 предупреждений. Задача завершена
- 05:00 | Frontend | Начало: читаю навык, устав и проект
- 2026-12-29 05:02 | Frontend | Изучил навык, устав, MainWindow, Styles, BackupService; приступаю к правкам меню и окнам
- 2026-12-29 05:04 | Frontend | Готово: меню Файл/Помощь в MainWindow.xaml, обработчики в MainWindow.xaml.cs, созданы Views/InfoWindow и Views/PasswordPromptWindow; запускаю сборку
- 2026-12-29 05:05 | Frontend | Сборка dotnet build DubIKlen.csproj -c Debug: успешно, 0 ошибок, 0 предупреждений. Задача завершена
- 2026-12-29 05:08 | QA | Начал проверку: читаю BackupService, тесты, QA_REPORT; далее добавлю тесты BackupService и прогоню сборку/тесты
- 2026-12-29 05:09 | QA | Прочитал BackupService, Database, тесты и MainWindow; добавляю тесты BackupService в CoreTests и InfoWindow в UiSmokeTests
- 2026-12-29 05:10 | QA | Тесты BackupService (4 шт.) и InfoWindow добавлены; запускаю dotnet build
- 2026-12-29 05:11 | QA | Сборка успешна; dotnet test: 16/18 — 2 новых теста упали из-за чтения файла БД при открытом пуле SQLite (ошибка в самих тестах, не в BackupService); исправляю тесты (ClearAllPools перед чтением байт БД)
- 2026-12-29 05:12 | QA | Повторный прогон: build 0 ошибок/0 предупреждений, dotnet test 18/18; обновлён QA_REPORT.md (раздел 9), вердикт QA APPROVED, BUGS.md без изменений
- 2026-12-29 20:59 | Тимлид | Веду задачу: шифрование бэкапа без пароля (Backend+Frontend), сжатый single-file exe, релизы GitHub/GitFlic
- 2026-12-29 20:59 | Тимлид | Готово: BackupService — DKBAK2 (SHA-256 фиксированной фразы, AES-256-GCM), MainWindow без запроса пароля, PasswordPromptWindow удалён, тесты 18/18, release-exe 72 725 819 байт (было 163 839 987), smoke-тест OK
- 2026-12-29 21:39 | Тимлид | Релиз v1.0.0: GitHub — релиз с dub-i-klen.exe (72 725 819 байт); GitFlic — релиз создан, загрузка exe через API — HTTP 504 Gateway Timeout (2 попытки), в описании ссылка на GitHub; exe на Рабочем столе обновлён (SHA-256 совпадает)
- 2026-12-29 22:22 | DevOps | Добавлен GitHub Actions workflow .github/workflows/release.yml: сборка single-file exe на windows-latest и прикрепление к релизу v1.0.0 (локальная загрузка 69 МБ невозможна — отдача ~14 КБ/с)
- 2026-12-30 20:54 | Тимлид | Задача (замечания доктора): жёсткий список подразделений в карточке пациента; поле подразделения и даты перевода в записи; версия 1.1.0
- 2026-12-30 20:54 | Тимлид | Готово: Lookups.PatientUnits/RecordUnits, MedicalRecord.Unit/TransferDate, миграция БД, ComboBox в PatientEditWindow и RecordEditWindow, активация даты перевода, колонки в MainWindow, 6 новых тестов (24/24), ТЗ/архитектура/CHANGELOG/QA обновлены
- 2026-12-30 21:07 | DevOps | Релиз v1.1.0: GitHub Releases — exe загружен workflow (72 706 419 байт); тег v1.1.0 и main отправлены в GitHub; GitFlic временно недоступен (SSH timeout, HTTPS reset, API closed) — повторить позже
