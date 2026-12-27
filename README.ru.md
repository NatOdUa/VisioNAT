<div align="center">

<img src="app_icon.png" alt="VisioNAT Logo" width="96" height="96" />

# VisioNAT

**Управление отображением и цветом для игр и повседневной работы на Windows 10 / Windows 11**

[![Release](https://img.shields.io/github/v/release/NatOdUa/VisioNAT?label=Release)](https://github.com/NatOdUa/VisioNAT/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?logo=windows11&logoColor=white)](#установка)

*Лёгкая утилита в трее для SDR-гаммы, программной яркости, контраста, Dark Boost, Night Shield, профилей приложений и безопасного восстановления калибровки — бесплатно и open source от **NAT**.*

[🌐 Сайт](https://visionat.nat.od.ua/ru/) •
[Возможности](#возможности) •
[Скриншоты](#скриншоты) •
[Установка](#установка) •
[Руководство](docs/USER_GUIDE.ru.md) •
[🇬🇧 English](README.md) •
[🇺🇦 Українська](README.uk.md)

</div>

---

## Скриншоты

| **Простой режим** | **Полный режим** |
| :---: | :---: |
| ![Простой режим (демо-профили)](docs/images/compact.png) | ![Полный режим (демо-профили)](docs/images/full.png) |

> Показаны демо-профили. 7 тем (вкл. Liquid Glass Win11), 12 языков интерфейса и переключение между простым и полным режимами без потери настроек.

---

## Возможности

- Глобальные горячие клавиши, раздельные профили игр, быстрая панель в трее, средний клик Мастер Вкл/Выкл, пауза на 1 час.
- Настройка гаммы, программной яркости и контраста (линейная или S-кривая), Dark Boost, расписание Night Shield (автопауза в играх), автопауза в фото/видео редакторах (Photoshop, Lightroom, Resolve, Blender...), Smooth Apply и Calibration Aware.
- **Опциональная аппаратная яркость и контраст монитора (DDC/CI + WMI):** выключено по умолчанию для 0% конфликтов с Twinkle Tray; при включении в «Настройки → Экран» быстрая панель в трее показывает яркость и контраст (шаг `±5%` колесом мыши, работает даже при HDR / Win11 ACM, `0%` CPU, без глобальных хуков).
- **Для тёмных игр и проекторов:** автопрофили по `.exe` для тёмных шутеров, выживалок и хорроров (*Escape from Tarkov*, *DayZ*, *Rust*, *Hunt: Showdown 1896*, *S.T.A.L.K.E.R. 2*, *ARC Raiders*, *Bodycam*, *Phasmophobia*), а также быстрый подъём теней на проекторах с просевшими лампами и старых мониторах.
- Временное аппаратное A/B-сравнение, считывание реальных аппаратных LUT, CSV-диагностика и кнопка **Экран (HDR)**.
- Защита SDR-режима (блокировка HDR), автовосстановление после **Сна** и **`Win+L`**, ленивый внешний Watchdog (`0%` CPU, откат даже при принудительном завершении), CLI-флаги (`--restore`, `--try <sec>`) и тихое WAL-восстановление.
- Безопасное 1-клик обновление на чистом C# (`--apply-update`, без PowerShell) с проверкой `SHA-256`, бэкапом `.prev`, автооткатом при любом раннем выходе и `TLS 1.2` + fallback на GitHub Releases.
- 12 языков интерфейса, 7 тем (вкл. **Liquid Glass Win11 Mica**), звуковой отклик, OSD-индикатор, бэкап и импорт пресетов (`GCC:P:...` прямо с сайта).

## Реальные замеры ресурсов (v2.5.0)

Замер на Windows 11 x64 (`rc_build/VisioNAT.exe`, чистый изолированный профиль, окно 5 с):

| Метрика | Значение |
| :--- | :--- |
| Размер единого EXE | `~660 КБ` *(сжатая PNG-иконка)* |
| Холодный старт | `~330 мс` (медиана) |
| RAM в трее (простой) | `~29 МБ` Private |
| Нагрузка CPU в простое | **`0.0%`** (`0.0 мс` за 5 с) |

## Установка

### Вариант 1 — Установщик Windows *(рекомендуется)*
Скачайте **`VisioNAT-2.5.0-windows-setup.exe`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest) (Inno Setup на пользователя, без прав администратора).

### Вариант 2 — Portable ZIP *(без установки)*
Скачайте **`VisioNAT-2.5.0-windows-portable.zip`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest), распакуйте в папку с правом записи и запустите **`VisioNAT.exe`**.

### Вариант 3 — Scoop *(официальный живой бакет)*
```powershell
scoop bucket add natodua https://github.com/NatOdUa/scoop-bucket
scoop install natodua/visionat
```
*(Манифест WinGet готов в [`packaging/winget/NatOdUa.VisioNAT.yaml`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/winget/NatOdUa.VisioNAT.yaml); отправка в `microsoft/winget-pkgs` ожидает публикации.)*

Проверка хешей по `SHA256SUMS_v2.5.0.txt` на странице релиза:
```powershell
Get-FileHash .\VisioNAT-2.5.0-windows-setup.exe -Algorithm SHA256
```

Требуется .NET Framework 4.8 или 4.8.1 (встроен в Windows 10/11). См. [установку (EN)](docs/INSTALL.md), [совместимость (EN)](docs/COMPATIBILITY.md), [неисправности (EN)](docs/TROUBLESHOOTING.md) и [сборку (EN)](https://github.com/NatOdUa/VisioNAT/blob/main/docs/BUILD.md).

## Безопасность и приватность

Программа не внедряется в чужие процессы и не перехватывает графические API. Изменение гаммы выполняется через Win32 GDI на уровне монитора. Без аккаунта и телеметрии; см. [PRIVACY.md](PRIVACY.md).

## Контакты и поддержка

Разработчик: **NAT (`nertyog`)** • [nat.od.ua](https://nat.od.ua/) • Почта: `info@nat.od.ua` • [GitHub Issues](https://github.com/NatOdUa/VisioNAT/issues) • [SECURITY.md](https://github.com/NatOdUa/VisioNAT/blob/main/SECURITY.md) • [CONTRIBUTING.md](https://github.com/NatOdUa/VisioNAT/blob/main/CONTRIBUTING.md).  
Реквизиты добровольной поддержки (14 каналов: Binance Pay + 13 криптосетей) доступны офлайн внутри программы (**Инфо → Поддержка офлайн**) и в [SUPPORT.md](SUPPORT.md).

## Лицензия

[MIT License](LICENSE). Copyright (c) 2026 NAT (nertyog). Подробности о сторонних компонентах — в [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
