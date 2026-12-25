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

> Показаны демо-профили. 6 тем, 12 языков интерфейса и переключение между простым и полным режимами без потери настроек.

---

## Возможности

- Глобальные горячие клавиши, раздельные профили для игр и рабочего стола, работа в трее.
- Настройка гаммы, программной яркости и контраста (линейная или S-кривая), Dark Boost, Night Shield, Smooth Apply и учёт калибровки (Calibration Aware).
- Временное аппаратное A/B-сравнение, считывание реальных аппаратных LUT и CSV-диагностика.
- Защита SDR-режима (блокировка HDR), тихое автоматическое восстановление после сбоев по журналу (WAL).
- 12 языков интерфейса, 6 тем оформления, звуковой отклик, OSD-индикатор, резервное копирование и экспорт пресетов.

## Установка

### Вариант 1 — Установщик Windows *(рекомендуется)*
Скачайте **`VisioNAT-2.2.1-windows-setup.exe`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest) (Inno Setup на пользователя, без прав администратора).

### Вариант 2 — Portable ZIP *(без установки)*
Скачайте **`VisioNAT-2.2.1-windows-portable.zip`** на [GitHub Releases](https://github.com/NatOdUa/VisioNAT/releases/latest), распакуйте в папку с правом записи и запустите **`VisioNAT.exe`**.

### Вариант 3 — Пакетные менеджеры *(манифесты в репозитории)*
Манифесты WinGet (`NatOdUa.VisioNAT`) и Scoop лежат в [`packaging/winget/NatOdUa.VisioNAT.yaml`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/winget/NatOdUa.VisioNAT.yaml) и [`packaging/scoop/visionat.json`](https://github.com/NatOdUa/VisioNAT/blob/main/packaging/scoop/visionat.json).

Проверка хешей по `SHA256SUMS_v2.2.1.txt` на странице релиза:
```powershell
Get-FileHash .\VisioNAT-2.2.1-windows-setup.exe -Algorithm SHA256
```

Требуется .NET Framework 4.8 или 4.8.1 (встроен в Windows 10/11). См. [установку (EN)](docs/INSTALL.md), [совместимость (EN)](docs/COMPATIBILITY.md), [неисправности (EN)](docs/TROUBLESHOOTING.md) и [сборку (EN)](docs/BUILD.md).

## Безопасность и приватность

Программа не внедряется в чужие процессы и не перехватывает графические API. Изменение гаммы выполняется через Win32 GDI на уровне монитора. Без аккаунта и телеметрии; см. [PRIVACY.md](PRIVACY.md).

## Контакты и поддержка

Разработчик: **NAT (`nertyog`)** • Почта: `info@nat.od.ua` • [GitHub Issues](https://github.com/NatOdUa/VisioNAT/issues) • [SECURITY.md](SECURITY.md) • [CONTRIBUTING.md](CONTRIBUTING.md).  
Реквизиты добровольной поддержки (14 каналов: Binance Pay + 13 криптосетей) доступны офлайн внутри программы (**Инфо → Поддержка офлайн**) и в [SUPPORT.md](SUPPORT.md).

## Лицензия

[MIT License](LICENSE). Copyright (c) 2026 NAT (nertyog). Подробности о сторонних компонентах — в [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
