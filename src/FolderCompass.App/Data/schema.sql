-- FolderCompass SQLite Schema (net9.0 + Microsoft.Data.Sqlite)
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS settings (
    key   TEXT PRIMARY KEY,
    value TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS recent_folders (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    path        TEXT UNIQUE NOT NULL,
    last_opened TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS favorites (
    id   INTEGER PRIMARY KEY AUTOINCREMENT,
    path TEXT NOT NULL,
    kind TEXT NOT NULL CHECK (kind IN ('folder', 'file'))
);

CREATE TABLE IF NOT EXISTS ext_descriptions (
    ext        TEXT PRIMARY KEY,
    name       TEXT NOT NULL,
    category   TEXT NOT NULL,
    short_desc TEXT,
    long_desc  TEXT,
    programs   TEXT,
    risk       TEXT NOT NULL DEFAULT 'low' CHECK (risk IN ('low', 'medium', 'high')),
    source     TEXT NOT NULL DEFAULT 'built-in'
);

CREATE TABLE IF NOT EXISTS scan_cache (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    root_path   TEXT NOT NULL,
    parent_path TEXT,
    path        TEXT NOT NULL,
    name        TEXT NOT NULL,
    is_dir      INTEGER NOT NULL CHECK (is_dir IN (0,1)),
    ext         TEXT,
    size        INTEGER,
    mtime       TEXT,
    scanned_at  TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_cache_root   ON scan_cache(root_path);
CREATE INDEX IF NOT EXISTS idx_cache_parent ON scan_cache(parent_path);

-- Начальные настройки
INSERT OR IGNORE INTO settings (key, value) VALUES
    ('show_hidden_files',   'false'),
    ('show_system_files',   'false'),
    ('show_empty_folders',  'true'),
    ('warn_executables',    'true'),
    ('launch_with_windows', 'false'),
    ('minimize_to_tray',    'true'),
    ('theme',               'light');

-- Стартовая база расширений
INSERT OR IGNORE INTO ext_descriptions (ext,name,category,short_desc,long_desc,programs,risk) VALUES
    ('pdf','PDF-документ','Документы','Документ в формате PDF.','Формат Portable Document Format. Часто используется для договоров, счетов, инструкций и печатных материалов. Одинаково выглядит на всех устройствах.','Adobe Acrobat, Foxit Reader, браузер','low'),
    ('doc','Документ Word (старый)','Документы','Документ Word 97-2003.','Устаревший формат Microsoft Word.','Microsoft Word, LibreOffice','low'),
    ('docx','Документ Word','Документы','Текстовый документ Microsoft Word.','Современный формат Word на основе XML.','Microsoft Word, LibreOffice Writer','low'),
    ('xlsx','Таблица Excel','Таблицы','Электронная таблица Microsoft Excel.','Используется для расчётов, бюджетов, аналитики.','Microsoft Excel, LibreOffice Calc','low'),
    ('xls','Таблица Excel (старая)','Таблицы','Электронная таблица старого формата.','Устаревший формат Excel.','Microsoft Excel','low'),
    ('pptx','Презентация PowerPoint','Презентации','Слайды PowerPoint.','Используется для выступлений и отчётов.','Microsoft PowerPoint, LibreOffice Impress','low'),
    ('ppt','Презентация (старая)','Презентации','Слайды PowerPoint 97-2003.','Устаревший формат.','Microsoft PowerPoint','low'),
    ('txt','Текстовый файл','Документы','Простой текст без форматирования.','Содержит только текст, без стилей и шрифтов.','Блокнот, Notepad++','low'),
    ('md','Markdown','Документы','Текст с разметкой Markdown.','Простая разметка для заголовков, списков и ссылок.','VS Code, Typora, Obsidian','low'),
    ('rtf','Rich Text','Документы','Форматированный текст.','Поддерживает стили и шрифты, совместим со многими редакторами.','WordPad, Word','low'),
    ('csv','CSV-таблица','Таблицы','Текстовый файл со значениями через запятую.','Простой обмен данными между программами.','Excel, Блокнот','low'),
    ('jpg','Изображение JPEG','Картинки','Сжатое фото.','Фотографии и изображения с плавным сжатием.','Просмотр фото, Paint','low'),
    ('jpeg','Изображение JPEG','Картинки','Сжатое фото.','То же, что .jpg.','Просмотр фото','low'),
    ('png','Изображение PNG','Картинки','Растровое изображение без потерь.','Поддерживает прозрачность, хорош для иконок и скриншотов.','Просмотр фото, Paint','low'),
    ('gif','Анимация GIF','Картинки','Короткая анимация или картинка.','Часто используется для мемов и анимаций.','Браузер, просмотр фото','low'),
    ('webp','Изображение WebP','Картинки','Современный формат от Google.','Лучшее сжатие, чем у JPEG/PNG.','Браузер, XnView','low'),
    ('svg','Векторная графика','Картинки','Масштабируемая векторная графика.','Иконки, логотипы, схемы.','Браузер, Inkscape','low'),
    ('mp3','Аудио MP3','Аудио','Сжатая музыка.','Популярный аудиоформат.','VLC, Windows Media Player','low'),
    ('wav','Аудио WAV','Аудио','Несжатая аудиозапись.','Высокое качество, большой размер.','VLC, Audacity','low'),
    ('flac','Аудио FLAC','Аудио','Аудио без потерь.','Качество оригинала, сжатие без потерь.','VLC, Foobar2000','low'),
    ('mp4','Видео MP4','Видео','Видеоконтейнер.','Популярный формат, поддерживается везде.','VLC, Windows Media Player','low'),
    ('mkv','Видео MKV','Видео','Видеоконтейнер Matroska.','Поддерживает много дорожек и субтитров.','VLC','low'),
    ('avi','Видео AVI','Видео','Старый видеоконтейнер.','Устаревший формат.','VLC','low'),
    ('mov','Видео QuickTime','Видео','Видео QuickTime.','Используется на macOS.','VLC, QuickTime','low'),
    ('zip','ZIP-архив','Архивы','Сжатый архив.','Распаковывается встроенно в Windows.','Проводник, 7-Zip, WinRAR','low'),
    ('rar','RAR-архив','Архивы','Сжатый архив RAR.','Требует отдельного архиватора.','WinRAR, 7-Zip','low'),
    ('7z','7-Zip архив','Архивы','Архив 7-Zip.','Хорошее сжатие.','7-Zip','low'),
    ('exe','Исполняемый файл','Программы','Программа Windows.','Может запускать код на вашем компьютере. Открывайте только доверенные файлы.','Windows','high'),
    ('msi','Установщик MSI','Программы','Установщик Windows.','Пакет установки программы.','Windows','high'),
    ('bat','Скрипт BAT','Программы','Командный файл Windows.','Содержит команды, выполняющиеся системой.','Windows','high'),
    ('cmd','Скрипт CMD','Программы','Командный файл Windows.','Аналог .bat.','Windows','high'),
    ('ps1','Скрипт PowerShell','Программы','Скрипт PowerShell.','Мощный скриптовый язык Windows.','PowerShell','high'),
    ('jar','Java-архив','Программы','Программа на Java.','Требует установленной Java.','Java Runtime','high'),
    ('vbs','Скрипт VBScript','Программы','Скрипт Visual Basic.','Может выполнять действия в системе.','Windows','high'),
    ('html','HTML-страница','Веб','Веб-страница.','Основа Интернета.','Браузер','low'),
    ('css','Стили CSS','Веб','Описание стилей веб-страницы.','Внешний вид HTML.','Браузер, VS Code','low'),
    ('js','JavaScript','Код','Скрипт JavaScript.','Логика веб-приложений.','VS Code, браузер','medium'),
    ('ts','TypeScript','Код','Скрипт TypeScript.','Типизированный JavaScript.','VS Code','low'),
    ('py','Python','Код','Скрипт Python.','Язык общего назначения.','VS Code, Python','low'),
    ('java','Java','Код','Исходник Java.','Компилируется в .class/.jar.','IntelliJ, Eclipse','low'),
    ('cs','C#','Код','Исходник C#.','Используется в .NET-приложениях.','Visual Studio, VS Code','low'),
    ('cpp','C++','Код','Исходник C++.','Системное программирование.','Visual Studio, CLion','low'),
    ('c','C','Код','Исходник C.','Системное программирование.','GCC, Visual Studio','low'),
    ('h','Заголовочный файл','Код','Заголовочный файл C/C++.','Объявления функций.','Visual Studio','low'),
    ('go','Go','Код','Исходник Go.','Разработка серверов и CLI.','GoLand, VS Code','low'),
    ('rs','Rust','Код','Исходник Rust.','Безопасный системный язык.','VS Code','low'),
    ('php','PHP','Код','Скрипт PHP.','Серверная веб-разработка.','VS Code, PhpStorm','low'),
    ('rb','Ruby','Код','Скрипт Ruby.','Веб-разработка (Rails).','VS Code, RubyMine','low'),
    ('swift','Swift','Код','Исходник Swift.','iOS/macOS разработка.','Xcode','low'),
    ('json','JSON','Данные','Данные в формате JSON.','Обмен данными между программами.','VS Code, браузер','low'),
    ('xml','XML','Данные','Размеченные данные XML.','Конфигурации и обмен.','VS Code, браузер','low'),
    ('yaml','YAML','Данные','Данные в YAML.','Конфиги, Docker Compose.','VS Code','low'),
    ('yml','YAML','Данные','Данные в YAML.','То же, что .yaml.','VS Code','low'),
    ('toml','TOML','Данные','Конфиг TOML.','Используется в Rust и других.','VS Code','low'),
    ('ini','INI-конфиг','Данные','Файл настроек.','Простые конфигурации.','Блокнот','low'),
    ('env','Переменные окружения','Данные','Конфигурация окружения.','Секреты приложений.','VS Code','medium'),
    ('conf','Конфиг','Данные','Файл конфигурации.','Общий формат.','Блокнот','low'),
    ('db','База SQLite','БД','База данных SQLite.','Локальная БД.','DB Browser for SQLite','low'),
    ('sqlite','База SQLite','БД','База данных SQLite.','Локальная БД.','DB Browser for SQLite','low'),
    ('sqlite3','База SQLite','БД','База данных SQLite 3.','Локальная БД.','DB Browser for SQLite','low'),
    ('sql','SQL-скрипт','БД','Скрипт SQL.','Команды к БД.','DBeaver, VS Code','low'),
    ('log','Лог','Служебные','Журнал событий.','Содержит сообщения программы.','Блокнот, VS Code','low'),
    ('bak','Резервная копия','Служебные','Резервная копия файла.','Создаётся программами автоматически.','Зависит от исходного файла','low'),
    ('tmp','Временный','Служебные','Временный файл.','Создаётся программой временно.','Можно удалять','low'),
    ('iso','Образ диска','Образы','Образ CD/DVD.','Копия диска.','WinCDEmu, 7-Zip','low'),
    ('img','Образ диска','Образы','Образ диска или изображения.','Зависит от контекста.','Разное','medium'),
    ('ttf','Шрифт TrueType','Шрифты','Файл шрифта.','Устанавливается в Windows.','Windows','low'),
    ('otf','Шрифт OpenType','Шрифты','Файл шрифта.','Современный формат шрифтов.','Windows','low'),
    ('psd','Photoshop','Дизайн','Файл Adobe Photoshop.','Многослойное изображение.','Photoshop, GIMP','low'),
    ('ai','Illustrator','Дизайн','Файл Adobe Illustrator.','Векторная графика.','Illustrator, Inkscape','low'),
    ('fig','Figma','Дизайн','Файл Figma.','Макеты интерфейсов.','Figma','low'),
    ('sketch','Sketch','Дизайн','Файл Sketch.','Макеты macOS.','Sketch','low');

    -- Настройки Obsidian
INSERT OR IGNORE INTO settings (key, value) VALUES
    ('obsidian_vault_path', ''),
    ('obsidian_templates_folder', ''),
    ('obsidian_notes_folder', '');