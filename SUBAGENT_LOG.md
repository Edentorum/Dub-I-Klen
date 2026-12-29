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
