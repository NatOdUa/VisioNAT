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
[RU](README.ru.md)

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
- **Опційна апаратна яскравість і контраст монітора (DDC/CI + WMI):** вимкнено за замовчуванням для 0% конфліктів із Twinkle Tray; після ввімкнення в «Налаштування → Екран» швидка панель у треї показує яскравість і контраст (крок `±5%` колесом миші, працює навіть у HDR / Win11 ACM, `0%` CPU, без глобальних хуків).
- **Для темних ігор і проєкторів:** автопрофілі за `.exe` для темних шутерів, виживалок і горорів (*Escape from Tarkov*, *DayZ*, *Rust*, *Hunt: Showdown 1896*, *S.T.A.L.K.E.R. 2*, *ARC Raiders*, *Bodycam*, *Phasmophobia*), а також швидке висвітлення тіней на проєкторах із просілими лампами та старих моніторах.
- Тимчасове апаратне A/B-порівняння, зчитування реальних апаратних LUT, CSV-діагностика і кнопка **Екран (HDR)**.
- Захист SDR-режиму (блокування HDR), автовідновлення після **Сну** та **`Win+L`**, лінивий зовнішній Watchdog (`0%` CPU, відкат навіть при примусовому завершенні), CLI-прапорці (`--restore`, `--try <sec>`) і тихе WAL-відновлення.
- Безпечне 1-клік оновлення на чистому C# (`--apply-update`, без PowerShell) з перевіркою `SHA-256`, бекапом `.prev`, автовідкатом при будь-якому ранньому виході та `TLS 1.2` + fallback на GitHub Releases.
- 12 мов інтерфейсу, 7 тем (вкл. **Liquid Glass Win11 Mica**), звуковий відгук, OSD-індикатор, бекап і імпорт пресетів (`GCC:P:...` прямо з сайту).

## Реальні заміри ресурсів (v2.4.2)

Замір на Windows 11 x64 (`rc_build/VisioNAT.exe`, чистий ізольований профіль, вікно 5 с):

| Метрика | Значення |
| :--- | :--- |
| Розмір єдиного EXE | `~660 КБ` *(стиснута PNG-іконка)* |
| Холодний старт | `~330 мс` (медіана) |
| RAM у треї (простій) | `~29 МБ` Private |
| Навантаження CPU у простої | **`0.0%`** (`0.0 мс` за 5 с) |

## Встановлення

### Варіант 1 — Інсталятор Windows *(рекомендовано)*
Завантажте **`VisioNAT-2.4.2-windows-setup.exe`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest) (Inno Setup на користувача, без прав адміністратора).

### Варіант 2 — Portable ZIP *(без встановлення)*
Завантажте **`VisioNAT-2.4.2-windows-portable.zip`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest), розпакуйте в папку з правом запису та запустіть **`VisioNAT.exe`**.

### Варіант 3 — Scoop *(офіційний живий бакет)*
```powershell
scoop bucket add natodua https://github.com/NatOdUa/scoop-bucket
scoop install natodua/visionat
```
*(Маніфест WinGet готовий у [`packaging/winget/NatOdUa.VisioNAT.yaml`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/winget/NatOdUa.VisioNAT.yaml); надсилання до `microsoft/winget-pkgs` очікує публікації.)*

Перевірка хешів за `SHA256SUMS_v2.4.2.txt` на сторінці релізу:
```powershell
Get-FileHash .\VisioNAT-2.4.2-windows-setup.exe -Algorithm SHA256
```

Потрібен .NET Framework 4.8 або 4.8.1 (вбудовано у Windows 10/11). Див. [встановлення (EN)](docs/INSTALL.md), [сумісність (EN)](docs/COMPATIBILITY.md), [усунення несправностей (EN)](docs/TROUBLESHOOTING.md) і [збірку (EN)](https://github.com/NatOdUa/VisioNAT/blob/main/docs/BUILD.md).

## Безпека та приватність

Програма не впроваджується в сторонні процеси та не перехоплює графічні API. Зміна гами виконується через Win32 GDI на рівні монітора. Без облікового запису та телеметрії; див. [PRIVACY.md](PRIVACY.md).

## Контакти та підтримка

Розробник: **NAT (`nertyog`)** • [nat.od.ua](https://nat.od.ua/) • Пошта: `info@nat.od.ua` • [GitHub Issues](https://github.com/NatOdUa/VisioNAT/issues) • [SECURITY.md](https://github.com/NatOdUa/VisioNAT/blob/main/SECURITY.md) • [CONTRIBUTING.md](https://github.com/NatOdUa/VisioNAT/blob/main/CONTRIBUTING.md).  
Реквізити добровільної підтримки (14 каналів: Binance Pay + 13 криптомереж) доступні офлайн усередині програми (**Інфо → Підтримка офлайн**) та у [SUPPORT.md](SUPPORT.md).

## Ліцензія

[MIT License](LICENSE). Copyright (c) 2026 NAT (nertyog). Подробиці про сторонні компоненти — у [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
