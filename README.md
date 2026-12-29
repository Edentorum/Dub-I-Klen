# Дуб и Клён

Десктопное Windows-приложение для локального медицинского учёта (WPF, .NET 8, SQLite). Работает полностью офлайн, собирается в один автономный `dub-i-klen.exe`.

## Документы проекта
- `TZ.md` — техническое задание.
- `ARCHITECTURE.md` — архитектура, схема БД, контракты.
- `TASKS.md` — план работ.
- `00_File_Interaction_Rules.md` — устав ИТ-отдела.

## Сборка
```
dotnet publish DubIKlen.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```
