# ASSETS.md — графические ассеты «Дуб и Клён»

## Иконка приложения
- `Assets/app.ico` — иконка приложения: белый круг с красным крестом (плюс) по центру; прозрачный фон, тонкая светло-серая обводка круга (`#BDC4CC`) для видимости на белом фоне; крест — красный (`#D32F2F`), толщина перекладин 22% кадра, длина 60% кадра. Размеры в ICO: 16/32/48/256 (PNG внутри ICO). Используется в `.csproj` (`ApplicationIcon`) и окнах.

## Иконки интерфейса (SVG + XAML-геометрии в `Styles/Icons.xaml`)

| Ключ в Icons.xaml | Файл | Назначение |
|---|---|---|
| `Icon.Search` | `Assets/Icons/search.svg` | Поиск |
| `Icon.Add` | `Assets/Icons/add.svg` | Добавить пациента / запись |
| `Icon.Edit` | `Assets/Icons/edit.svg` | Редактировать |
| `Icon.Delete` | `Assets/Icons/delete.svg` | Удалить справку |
| `Icon.History` | `Assets/Icons/history.svg` | История изменений |
| `Icon.Record` | `Assets/Icons/record.svg` | Запись / запись истории |
| `Icon.Certificate` | `Assets/Icons/certificate.svg` | Справка |
| `Icon.Update` | `Assets/Icons/update.svg` | Обновление |
| `Icon.Save` | `Assets/Icons/save.svg` | Сохранить |
| `Icon.Cancel` | `Assets/Icons/cancel.svg` | Отмена |
| `Icon.Close` | `Assets/Icons/close.svg` | Закрыть |
| `Icon.Patient` | `Assets/Icons/patient.svg` | Пациент |

Единый стиль: контурные иконки 24×24, `stroke-width` 1.6, скруглённые концы и соединения; цвет — акцентный/нейтральный (`#2F6B4F`, `#B42318` для удаления, `#6B7280` для отмены/закрытия). Тема интерфейса перекрашивает XAML-иконки через `Stroke="{DynamicResource Brush.*}"`.
