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

> Показано демо-профілі. 6 тем, 12 мов інтерфейсу та перемикання між простим і повним режимами без втрати налаштувань.

---

## Можливості

- Глобальні гарячі клавіші, окремі профілі для ігор та робочого столу, робота в треї.
- Налаштування гами, програмної яскравості й контрасту (лінійна або S-крива), Dark Boost, Night Shield, Smooth Apply та врахування калібрування (Calibration Aware).
- Тимчасове апаратне A/B-порівняння, зчитування реальних апаратних LUT та CSV-діагностика.
- Захист SDR-режиму (блокування HDR), тихе автоматичне відновлення після збоїв за журналом (WAL).
- 12 мов інтерфейсу, 6 тем оформлення, звуковий відгук, OSD-індикатор, резервне копіювання та експорт пресетів.

## Встановлення

### Варіант 1 — Інсталятор Windows *(рекомендовано)*
Завантажте **`VisioNAT-2.2.1-windows-setup.exe`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest) (Inno Setup на користувача, без прав адміністратора).

### Варіант 2 — Portable ZIP *(без встановлення)*
Завантажте **`VisioNAT-2.2.1-windows-portable.zip`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest), розпакуйте в папку з правом запису та запустіть **`VisioNAT.exe`**.

### Варіант 3 — Пакетні менеджери *(маніфести в репозиторії)*
Маніфести WinGet (`NatOdUa.VisioNAT`) і Scoop містяться в [`packaging/winget/NatOdUa.VisioNAT.yaml`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/winget/NatOdUa.VisioNAT.yaml) та [`packaging/scoop/visionat.json`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/scoop/visionat.json).

Перевірка хешів за `SHA256SUMS_v2.2.1.txt` на сторінці релізу:
```powershell
Get-FileHash .\VisioNAT-2.2.1-windows-setup.exe -Algorithm SHA256
```

Потрібен .NET Framework 4.8 або 4.8.1 (вбудовано у Windows 10/11). Див. [встановлення (EN)](docs/INSTALL.md), [сумісність (EN)](docs/COMPATIBILITY.md), [усунення несправностей (EN)](docs/TROUBLESHOOTING.md) і [збірку (EN)](docs/BUILD.md).

## Безпека та приватність

Програма не впроваджується в сторонні процеси та не перехоплює графічні API. Зміна гами виконується через Win32 GDI на рівні монітора. Без облікового запису та телеметрії; див. [PRIVACY.md](PRIVACY.md).

## Контакти та підтримка

Розробник: **NAT (`nertyog`)** • Пошта: `info@nat.od.ua` • [GitHub Issues](https://github.com/NatOdUa/VisioNAT/issues) • [SECURITY.md](SECURITY.md) • [CONTRIBUTING.md](CONTRIBUTING.md).  
Реквізити добровільної підтримки (14 каналів: Binance Pay + 13 криптомереж) доступні офлайн усередині програми (**Інфо → Підтримка офлайн**) та у [SUPPORT.md](SUPPORT.md).

## Ліцензія

[MIT License](LICENSE). Copyright (c) 2026 NAT (nertyog). Подробиці про сторонні компоненти — у [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
