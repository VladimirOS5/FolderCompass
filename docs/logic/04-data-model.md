# Модель данных

## SQLite-таблицы

- `settings` — настройки приложения
- `recent_folders` — история открытых папок
- `favorites` — избранное (позже)
- `ext_descriptions` — база описаний расширений
- `scan_cache` — кэш последнего сканирования

## Основные классы

- `FileSystemItem` — узел дерева (папка или файл)
- `ExtensionInfo` — описание расширения
- `AppSettings` — настройки

## Сервисы

- `ScannerService` — сканирование
- `SqliteStore` — подключение к БД
- `ExtensionService` — работа с расширениями
- `ShellService` — системные операции
- `FolderService` / `FileService` — создание
- `PathListService` — список всех путей
- `CacheService` — кэш сканирования
- `TrayService` — автозагрузка
