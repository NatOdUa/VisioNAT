<div align="center">

<img src="app_icon.png" alt="VisioNAT Logo" width="96" height="96" />

# VisioNAT

**Керування відображенням і кольором для ігор та щоденної роботи на Windows 10 / Windows 11**

[![Release](https://img.shields.io/github/v/release/NatOdUa/VisioNAT?label=Release)](https://github.com/NatOdUa/VisioNAT/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?logo=windows11&logoColor=white)](#встановлення)

*Легка утиліта в треї для SDR-гами, програмної яскравості, контрасту, Dark Boost, Night Shield, профілів додатків і безпечного відновлення калібрування — безкоштовно та open source від **NAT**.*

[🌐 Сайт](https://visionat.nat.od.ua/uk/) •
[Можливості](#можливості) •
[Скриншоти](#скриншоти) •
[Встановлення](#встановлення) •
[Посібник](docs/USER_GUIDE.uk.md) •
[🇬🇧 English](README.md) •
[🇷🇺 Русский](README.ru.md)

</div>

---

## Скриншоти

| **Простий режим** | **Повний режим** |
| :---: | :---: |
| ![Простий режим (демо-профілі)](docs/images/compact.png) | ![Повний режим (демо-профілі)](docs/images/full.png) |

> Показано демо-профілі. 7 тем (вкл. Liquid Glass Win11), 12 мов інтерфейсу та перемикання між простим і повним режимами без втрати налаштувань.

---

## Можливості

- Глобальні гарячі клавіші, окремі профілі ігор, швидка панель у треї, середній клік Майстер Увімк/Вимк, пауза на 1 годину.
- Налаштування гами, програмної яскравості й контрасту (лінійна або S-крива), Dark Boost, розклад Night Shield (автопауза в іграх), автопауза у фото/відео редакторах (Photoshop, Lightroom, Resolve, Blender...), Smooth Apply та Calibration Aware.
- Тимчасове апаратне A/B-порівняння, зчитування реальних апаратних LUT та CSV-діагностика.
- Захист SDR-режиму (блокування HDR), лінивий зовнішній Watchdog (`0%` CPU, відкат навіть при примусовому завершенні), CLI-прапорці (`--restore`, `--try <sec>`) і тихе WAL-відновлення.
- Безпечне 1-клік оновлення з перевіркою `SHA-256` за `SHA256SUMS`, бекапом `.prev` та автовідкатом при збої старту.
- 12 мов інтерфейсу, 7 тем (вкл. **Liquid Glass Win11 Mica**), звуковий відгук, OSD-індикатор, бекап і імпорт пресетів (`GCC:P:...` прямо з сайту).

## Реальні заміри ресурсів (v2.3.0)

Замір на Windows 11 x64 (`rc_build/VisioNAT.exe`, чистий ізольований профіль, вікно 5 с):

| Метрика | Значення |
| :--- | :--- |
| Розмір єдиного EXE | `1 047 040 Б` (`~1.0 МБ` / `1022.5 КБ`) |
| Холодний старт | `329 мс` (медіана з 3 запусків: `641 / 329 / 293`) |
| RAM у треї (простій) | `28.6 МБ` Private / `41.8 МБ` Working Set |
| RAM з відкритим вікном | `29.4 МБ` Private / `46.0 МБ` Working Set |
| Навантаження CPU у простої | **`0.0%`** (`0.0 мс` за 5 с) |

## Встановлення

### Варіант 1 — Інсталятор Windows *(рекомендовано)*
Завантажте **`VisioNAT-2.3.0-windows-setup.exe`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest) (Inno Setup на користувача, без прав адміністратора).

### Варіант 2 — Portable ZIP *(без встановлення)*
Завантажте **`VisioNAT-2.3.0-windows-portable.zip`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest), розпакуйте в папку з правом запису та запустіть **`VisioNAT.exe`**.

### Варіант 3 — Пакетні менеджери *(маніфести в репозиторії)*
Маніфести WinGet (`NatOdUa.VisioNAT`) і Scoop містяться в [`packaging/winget/NatOdUa.VisioNAT.yaml`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/winget/NatOdUa.VisioNAT.yaml) та [`packaging/scoop/visionat.json`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/scoop/visionat.json).

Перевірка хешів за `SHA256SUMS_v2.3.0.txt` на сторінці релізу:
```powershell
Get-FileHash .\VisioNAT-2.3.0-windows-setup.exe -Algorithm SHA256
```

Потрібен .NET Framework 4.8 або 4.8.1 (вбудовано у Windows 10/11). Див. [встановлення (EN)](docs/INSTALL.md), [сумісність (EN)](docs/COMPATIBILITY.md), [усунення несправностей (EN)](docs/TROUBLESHOOTING.md) і [збірку (EN)](docs/BUILD.md).

## Безпека та приватність

Програма не впроваджується в сторонні процеси та не перехоплює графічні API. Зміна гами виконується через Win32 GDI на рівні монітора. Без облікового запису та телеметрії; див. [PRIVACY.md](PRIVACY.md).

## Контакти та підтримка

Розробник: **NAT (`nertyog`)** • Пошта: `info@nat.od.ua` • [GitHub Issues](https://github.com/NatOdUa/VisioNAT/issues) • [SECURITY.md](SECURITY.md) • [CONTRIBUTING.md](CONTRIBUTING.md).  
Реквізити добровільної підтримки (14 каналів: Binance Pay + 13 криптомереж) доступні офлайн усередині програми (**Інфо → Підтримка офлайн**) та у [SUPPORT.md](SUPPORT.md).

## Ліцензія

[MIT License](LICENSE). Copyright (c) 2026 NAT (nertyog). Подробиці про сторонні компоненти — у [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
