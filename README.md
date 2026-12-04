# BetterSearchBar

CLI-утилита на C# (.NET 10) для очистки поиска и меню «Пуск» Windows 10/11 от рекламы, веб-поиска Bing, хайлайтов и рекомендаций.

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![Windows](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6)](https://microsoft.com/windows)
[![Release](https://img.shields.io/github/v/release/wesiks/better-search-bar)](https://github.com/wesiks/better-search-bar/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![Author](https://img.shields.io/badge/Author-wesiks-blue)](https://github.com/wesiks)
[![Telegram](https://img.shields.io/badge/Telegram-%40wesiks-2CA5E0)](https://t.me/wesiks)

## Возможности

- Отключение рекламы и промо-блоков («Игры для вас», карточки, автоустановка приложений)
- Отключение Search Highlights (дудлы и изображение дня Bing)
- Отключение веб-поиска Bing (быстрый локальный поиск по файлам и программам)
- Отключение синхронизации облачного поиска Microsoft Account и AAD
- Отключение и очистка блока «Главные приложения» и истории запусков
- Отключение подсказок «Запросы для быстрого поиска»
- Отключение блока «Рекомендации» в меню «Пуск»
- Восстановление и запуск службы Windows Search (`wsearch`)
- Мгновенное применение без перезагрузки за счёт перезапуска хост-процессов поиска
- Интерактивное TUI-меню (Spectre.Console) и CLI-флаги для автоматизации

## Установка и сборка

Готовый автономный `BetterSearchBar.exe` (x64, не требует установленного .NET) доступен на странице [Releases](https://github.com/wesiks/better-search-bar/releases).

Запуск из исходников (.NET 10 SDK):

```bash
dotnet run --project src/BetterSearchBar
```

Сборка автономного `.exe`:

```bash
dotnet publish src/BetterSearchBar -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true -o ./dist
```

Также доступны готовые скрипты `publish.ps1` и `publish.bat`.

## Использование CLI

| Аргумент | Описание |
|---|---|
| `-c`, `--clean-all` | Применить все твики очистки |
| `-r`, `--restore` | Восстановить стандартные настройки Windows |
| `-a`, `--apply <ids>` | Применить выбранные твики (ID через запятую) |
| `--revert <ids>` | Откатить выбранные твики (ID через запятую) |
| `-s`, `--status` | Показать статус и ID всех компонентов |
| `--restart-search` | Перезапустить процессы поиска и меню «Пуск» |
| `-h`, `--help` | Показать справку |

Примеры:

```powershell
# Отключить всё одной командой
BetterSearchBar.exe -c

# Отключить только веб-поиск Bing и Search Highlights
BetterSearchBar.exe -a bing,highlights

# Вернуть только блок рекомендаций
BetterSearchBar.exe --revert recommendations
```

## Компоненты

| ID | Компонент | Админ-права |
|---|---|---|
| `ads` | Реклама, промо-игры и автоустановка приложений | Рекомендуются (HKLM) |
| `highlights` | Search Highlights (картинка дня и дудлы Bing) | Рекомендуются (HKLM) |
| `bing` | Веб-поиск Bing и Cortana в строке поиска | Рекомендуются (HKLM) |
| `cloud` | Облачный поиск (MSA & AAD) | Рекомендуются (HKLM) |
| `topapps` | Блок «Главные приложения» и история запусков | Рекомендуются (HKLM) |
| `quicksearches` | Блок «Запросы для быстрого поиска» | Рекомендуются (HKLM) |
| `recommendations` | Блок «Рекомендации» в меню «Пуск» | Рекомендуются (HKLM) |
| `indexing` | Запуск службы Windows Search (`wsearch`) | Обязательны |

> Без прав Администратора применяются настройки текущего пользователя (`HKCU`). Для записи системных политик (`HKLM`) и запуска службы `wsearch` запустите утилиту от имени Администратора или выберите соответствующий пункт в интерактивном меню.

## Контакты

- Автор: [wesiks](https://github.com/wesiks)
- Telegram: [@wesiks](https://t.me/wesiks)
- Лицензия: [MIT](LICENSE)
