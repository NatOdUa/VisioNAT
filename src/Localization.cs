using System;
using System.Collections.Generic;
using System.Globalization;

namespace VisioNAT
{
    public static class Localization
    {
        public static string CurrentLanguage = "EN"; // Default for international GitHub release

        private static readonly Dictionary<string, Dictionary<string, string>> Loc =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        internal static string DetectSystemLanguage()
        {
            try
            {
                string code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToUpperInvariant();
                if (code == "UK") code = "UA";
                if (Loc.ContainsKey(code)) return code;
            }
            catch { }
            return "EN";
        }

        static Localization()
        {
            // ================= English (Default) =================
            var en = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            en["AppTitle"] = "VisioNAT";
            en["AppSubtitle"] = "Universal Hardware Gamma & Color Enhancer";
            en["TabMain"] = "Calibration";
            en["TabGames"] = "Games & Profiles";
            en["TabHotkeys"] = "Hotkeys";
            en["TabAbout"] = "About & Support";

            en["NavControls"] = "Controls";
            en["NavSettings"] = "Settings";
            en["SecDisplay"] = "MONITOR & DISPLAY";
            en["SecAutomation"] = "AUTOMATION & HUD";
            en["SecAudio"] = "TACTILE AUDIO CLICKS";
            en["SecAppearance"] = "THEME & OPACITY";
            en["SecBackup"] = "BACKUP & CONFIG";
            en["SecHotkeys"] = "CUSTOM HOTKEYS & SHORTCUTS";

            en["ThemeLabel"] = "Theme:";
            en["OpacityLabel"] = "Window Opacity:";
            en["GameLabel"] = "Game:";
            en["PresetLabel"] = "Preset:";
            en["GammaLabel"] = "Gamma:";
            en["BrightnessLabel"] = "Brightness:";
            en["ContrastLabel"] = "Contrast:";
            en["CurveModeLabel"] = "Curve Mode:";
            en["CurveLinear"] = "Linear (Standard Display)";
            en["CurveSCurve"] = "S-Curve (Shadow Anti-Crush)";

            en["BtnReset"] = "Reset 1.0";
            en["BtnApply"] = "Apply Live";
            en["BtnSavePreset"] = "Save Preset";
            en["BtnAddPreset"] = "New";
            en["BtnDeletePreset"] = "Del";
            en["PresetPromptTitle"] = "New Preset";
            en["PresetPromptDesc"] = "Enter name for the new preset:";
            en["PresetDeleteConfirm"] = "Delete preset '{0}'?";
            en["CannotDeleteLastPreset"] = "Cannot delete the last remaining preset.";
            en["BtnSharePreset"] = "Share";
            en["BtnImportPreset"] = "Import";
            en["BtnExportConfig"] = "Backup...";
            en["BtnImportConfig"] = "Restore...";
            en["DisplayTargetLabel"] = "Monitor Target:";
            en["DisplayTargetGame"] = "Game Screen Only (Auto)";
            en["DisplayTargetAll"] = "All Displays";
            en["PresetCopied"] = "Preset code copied to clipboard!";
            en["PresetImported"] = "Preset imported successfully!";
            en["InvalidPresetCode"] = "Clipboard does not contain a valid GCC preset code.";
            en["BtnAddGame"] = "+ Active";
            en["BtnBrowseGame"] = "+ File (.exe)";
            en["BtnScanGames"] = "Auto-Scan";
            en["ScanResultMsg"] = "Scan complete: {0} installed games active!";
            en["BrowseGameTitle"] = "Select Game or Application Executable (.exe)";
            en["BtnDeleteGame"] = "";
            en["BtnSupport"] = "Support";

            en["AutoDetect"] = "Auto-switch profile when game is in focus";
            en["AutoRestore"] = "Auto-restore normal colors when switching to Desktop/Browser";
            en["AllowDesktop"] = "Allow boost on Desktop (Off by default — protects eyes)";
            en["ShowOSD"] = "Show in-game notification on hotkey press (HUD)";
            en["AudioFeedback"] = "Audio tactile click on hotkey press";
            en["AudioVolume"] = "Click Volume:";
            en["StartWithWindows"] = "Start minimized with Windows";

            en["StatusReady"] = "● Ready • Hardware GDI Gamma Active";
            en["StatusGameActive"] = "Game Active: {0} ({1})";
            en["StatusDesktop"] = "● Desktop Focus • Normal Colors Restored";
            en["StatusToggledOff"] = "● Calibration Temporarily Disabled (Ctrl+F10)";

            en["HkToggle"] = "Toggle On / Off (Fast Reset):";
            en["HkNext"] = "Cycle Next Preset:";
            en["HkGammaDec"] = "Gamma Step Down:";
            en["HkGammaInc"] = "Gamma Step Up:";
            en["HkContrastDec"] = "Contrast -1%:";
            en["HkContrastInc"] = "Contrast +1%:";
            en["HkBrightDec"] = "Brightness -1%:";
            en["HkBrightInc"] = "Brightness +1%:";
            en["HkShortToggle"] = "Toggle Boost";
            en["HkShortNext"] = "Next Preset";
            en["HkShortGammaDec"] = "Gamma –Step";
            en["HkShortGammaInc"] = "Gamma +Step";
            en["HkShortContrastDec"] = "Contrast –1%";
            en["HkShortContrastInc"] = "Contrast +1%";
            en["HkShortBrightDec"] = "Brightness –1%";
            en["HkShortBrightInc"] = "Brightness +1%";
            en["BtnResetHotkeys"] = "Reset Default Hotkeys";
            en["HkHint"] = "Click button to assign hotkey (Esc to cancel)";

            en["SupportTitle"] = "Support VisioNAT Project";
            en["SupportDesc"] = "VisioNAT adjusts SDR display colors using Windows GDI. Support is voluntary.";
            en["ProjectSupport"] = "Support the project";
            en["ProjectWebsite"] = "Website";
            en["ProjectSource"] = "Source code";
            en["ProjectIssues"] = "Report issue";
            en["ProjectDocs"] = "Documentation";
            en["ProjectEmail"] = "Contact email";
            en["ProjectUnconfigured"] = "Official contacts and payment details are not configured.";
            en["ProjectOpen"] = "Open";
            en["ProjectCopy"] = "Copy";
            en["ProjectCopied"] = "Copied";
            en["Copied"] = "Copied to clipboard!";
            en["Close"] = "Close";
            en["TelemHotkeys"] = "Hotkeys";
            en["TelemToggle"] = "Toggle";
            en["TelemNextPreset"] = "Next Preset";
            en["TelemEngine"] = "Engine";
            en["TelemDisplay"] = "Display";
            en["TelemAllDisplays"] = "All Displays";
            en["TelemGameScreenAuto"] = "Game Screen (Auto)";
            en["StatusMasterOff"] = "Master OFF • Hardware calibration restored";
            en["StatusRestorePending"] = "Hardware calibration restore pending verification";
            en["StatusEditingWillApply"] = "Editing '{0}' ({1}) • Active in-game: {2}";
            en["StatusEditingDesktop"] = "Editing '{0}' ({1}) • Will apply when game is focused";
            en["ProtectedDesktopMsg"] = "The Desktop profile is protected and cannot be deleted.";
            en["CannotDeleteLastMsg"] = "Cannot delete the last remaining profile.";


            Loc["EN"] = en;

            // ================= Ukrainian =================
            var ua = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ua["AppTitle"] = "VisioNAT";
            ua["AppSubtitle"] = "Універсальний апаратний бустер гами та кольорів";
            ua["TabMain"] = "Калібрування";
            ua["TabGames"] = "Ігри та профілі";
            ua["TabHotkeys"] = "Гарячі клавіші";
            ua["TabAbout"] = "Про програму & Донат";

            ua["NavControls"] = "Керування";
            ua["NavSettings"] = "Налаштування";
            ua["SecDisplay"] = "МОНІТОР ТА ДИСПЛЕЙ";
            ua["SecAutomation"] = "АВТОМАТИЗАЦІЯ ТА HUD";
            ua["SecAudio"] = "ТАКТИЛЬНИЙ АУДІО-КЛІК";
            ua["SecAppearance"] = "ТЕМА ТА ПРОЗОРІСТЬ";
            ua["SecBackup"] = "РЕЗЕРВНІ КОПІЇ ТА КОНФІГ";
            ua["SecHotkeys"] = "ГАРЯЧІ КЛАВІШІ (HOTKEYS)";

            ua["ThemeLabel"] = "Тема:";
            ua["OpacityLabel"] = "Прозорість вікна:";
            ua["GameLabel"] = "Гра:";
            ua["PresetLabel"] = "Пресет:";
            ua["GammaLabel"] = "Гама:";
            ua["BrightnessLabel"] = "Яскравість:";
            ua["ContrastLabel"] = "Контраст:";
            ua["CurveModeLabel"] = "Режим кривої:";
            ua["CurveLinear"] = "Лінійний (Стандартний дисплей)";
            ua["CurveSCurve"] = "S-Curve (Анти-краш тіней)";

            ua["BtnReset"] = "Скидання 1.0";
            ua["BtnApply"] = "Застосувати на льоту";
            ua["BtnSavePreset"] = "Зберегти";
            ua["BtnAddPreset"] = "Новий";
            ua["BtnDeletePreset"] = "Видалити";
            ua["PresetPromptTitle"] = "Новий пресет";
            ua["PresetPromptDesc"] = "Введіть назву для нового пресета:";
            ua["PresetDeleteConfirm"] = "Видалити пресет '{0}'?";
            ua["CannotDeleteLastPreset"] = "Неможливо видалити останній пресет.";
            ua["BtnSharePreset"] = "Поділитися";
            ua["BtnImportPreset"] = "Імпорт";
            ua["BtnExportConfig"] = "Експорт конфігу...";
            ua["BtnImportConfig"] = "Імпорт конфігу...";
            ua["DisplayTargetLabel"] = "Цільові монітори:";
            ua["DisplayTargetGame"] = "Тільки екран гри (Авто)";
            ua["DisplayTargetAll"] = "Всі монітори";
            ua["PresetCopied"] = "Код пресета скопійовано в буфер!";
            ua["PresetImported"] = "Пресет успішно імпортовано!";
            ua["InvalidPresetCode"] = "У буфері немає валідного коду GCC.";
            ua["BtnAddGame"] = "+ Активне";
            ua["BtnBrowseGame"] = "+ Файл (.exe)";
            ua["BtnScanGames"] = "Автопошук";
            ua["ScanResultMsg"] = "Сканування завершено: знайдено {0} встановлених ігор!";
            ua["BrowseGameTitle"] = "Виберіть виконуваний файл гри або програми (.exe)";
            ua["BtnDeleteGame"] = "";
            ua["BtnSupport"] = "Підтримка";

            ua["AutoDetect"] = "Автоматично перемикати профіль при фокусі гри";
            ua["AutoRestore"] = "Автоматично повертати стандартні кольори на Робочому столі";
            ua["AllowDesktop"] = "Дозволити буст на Робочому столі (По дефолту вимкнено — береже очі)";
            ua["ShowOSD"] = "Показувати OSD-сповіщення у грі при натисканні хоткея";
            ua["AudioFeedback"] = "Тактильний звуковий клік (хоткеї)";
            ua["AudioVolume"] = "Гучність кліку:";
            ua["StartWithWindows"] = "Запускати згорнутим разом з Windows";

            ua["StatusReady"] = "● Готово • Апаратна GDI-калібровка активна";
            ua["StatusGameActive"] = "Гра у фокусі: {0} ({1})";
            ua["StatusDesktop"] = "● Робочий стіл • Відновлено стандартні кольори";
            ua["StatusToggledOff"] = "● Калібрування тимчасово вимкнено (Ctrl+F10)";

            ua["HkToggle"] = "Увімк / Вимк (Швидке скидання):";
            ua["HkNext"] = "Наступний пресет по колу:";
            ua["HkGammaDec"] = "Гама –крок:";
            ua["HkGammaInc"] = "Гама +крок:";
            ua["HkContrastDec"] = "Контраст –1%:";
            ua["HkContrastInc"] = "Контраст +1%:";
            ua["HkBrightDec"] = "Яскравість –1%:";
            ua["HkBrightInc"] = "Яскравість +1%:";
            ua["HkShortToggle"] = "Увімк / Скидання";
            ua["HkShortNext"] = "Наст. пресет";
            ua["HkShortGammaDec"] = "Гама –крок";
            ua["HkShortGammaInc"] = "Гама +крок";
            ua["HkShortContrastDec"] = "Контраст –1%";
            ua["HkShortContrastInc"] = "Контраст +1%";
            ua["HkShortBrightDec"] = "Яскравість –1%";
            ua["HkShortBrightInc"] = "Яскравість +1%";
            ua["BtnResetHotkeys"] = "Скинути за замовчуванням";
            ua["HkHint"] = "Клікніть по кнопці, щоб призначити клавіші (Esc — скасування)";

            ua["SupportTitle"] = "Підтримка проекту VisioNAT";
            ua["SupportDesc"] = "VisioNAT налаштовує кольори SDR-дисплея через Windows GDI. Підтримка добровільна.";
            ua["ProjectSupport"] = "Підтримати проєкт";
            ua["ProjectWebsite"] = "Сайт";
            ua["ProjectSource"] = "Вихідний код";
            ua["ProjectIssues"] = "Повідомити про помилку";
            ua["ProjectDocs"] = "Документація";
            ua["ProjectEmail"] = "Email для зв’язку";
            ua["ProjectUnconfigured"] = "Офіційні контакти та реквізити ще не налаштовані.";
            ua["ProjectOpen"] = "Відкрити";
            ua["ProjectCopy"] = "Копіювати";
            ua["ProjectCopied"] = "Скопійовано";
            ua["Copied"] = "Скопійовано в буфер!";
            ua["Close"] = "Закрити";
            ua["TelemHotkeys"] = "Гарячі клавіші";
            ua["TelemToggle"] = "Увімк/Вимк";
            ua["TelemNextPreset"] = "Наст. пресет";
            ua["TelemEngine"] = "Рушій";
            ua["TelemDisplay"] = "Дисплей";
            ua["TelemAllDisplays"] = "Всі монітори";
            ua["TelemGameScreenAuto"] = "Екран гри (Авто)";
            ua["StatusMasterOff"] = "МАЙСТЕР: ВИМК • Калібрування відновлено";
            ua["StatusRestorePending"] = "Відновлення калібрування очікує підтвердження";
            ua["StatusEditingWillApply"] = "Редагування '{0}' ({1}) • У грі активно: {2}";
            ua["StatusEditingDesktop"] = "Редагування '{0}' ({1}) • Застосується при фокусі гри";
            ua["ProtectedDesktopMsg"] = "Профіль [ Робочий стіл ] захищений від видалення.";
            ua["CannotDeleteLastMsg"] = "Неможливо видалити єдиний профіль, що залишився.";


            Loc["UA"] = ua;

            // ================= Russian =================
            var ru = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ru["AppTitle"] = "VisioNAT";
            ru["AppSubtitle"] = "Универсальный аппаратный бустер гаммы и цветов";
            ru["TabMain"] = "Калибровка";
            ru["TabGames"] = "Игры и профили";
            ru["TabHotkeys"] = "Горячие клавиши";
            ru["TabAbout"] = "О программе & Донат";

            ru["NavControls"] = "Управление";
            ru["NavSettings"] = "Настройки";
            ru["SecDisplay"] = "МОНИТОР И ДИСПЛЕЙ";
            ru["SecAutomation"] = "АВТОМАТИЗАЦИЯ И HUD";
            ru["SecAudio"] = "ТАКТИЛЬНЫЙ АУДИО-ЩЕЛЧОК";
            ru["SecAppearance"] = "ТЕМА И ПРОЗРАЧНОСТЬ";
            ru["SecBackup"] = "РЕЗЕРВНЫЕ КОПИИ И КОНФИГ";
            ru["SecHotkeys"] = "ГОРЯЧИЕ КЛАВИШИ (HOTKEYS)";

            ru["ThemeLabel"] = "Тема:";
            ru["OpacityLabel"] = "Прозрачность окна:";
            ru["GameLabel"] = "Игра:";
            ru["PresetLabel"] = "Пресет:";
            ru["GammaLabel"] = "Гамма:";
            ru["BrightnessLabel"] = "Яркость:";
            ru["ContrastLabel"] = "Контраст:";
            ru["CurveModeLabel"] = "Режим кривой:";
            ru["CurveLinear"] = "Линейный (Обычный дисплей)";
            ru["CurveSCurve"] = "S-Curve (Анти-краш теней)";

            ru["BtnReset"] = "Сброс 1.0";
            ru["BtnApply"] = "Применить на лету";
            ru["BtnSavePreset"] = "Сохранить";
            ru["BtnAddPreset"] = "Новый";
            ru["BtnDeletePreset"] = "Удалить";
            ru["PresetPromptTitle"] = "Новый пресет";
            ru["PresetPromptDesc"] = "Введите имя для нового пресета:";
            ru["PresetDeleteConfirm"] = "Удалить пресет '{0}'?";
            ru["CannotDeleteLastPreset"] = "Невозможно удалить единственный оставшийся пресет.";
            ru["BtnSharePreset"] = "Поделиться";
            ru["BtnImportPreset"] = "Импорт";
            ru["BtnExportConfig"] = "Экспорт конфига...";
            ru["BtnImportConfig"] = "Импорт конфига...";
            ru["DisplayTargetLabel"] = "Целевые мониторы:";
            ru["DisplayTargetGame"] = "Только экран с игрой (Авто)";
            ru["DisplayTargetAll"] = "Все мониторы";
            ru["PresetCopied"] = "Код пресета скопирован в буфер!";
            ru["PresetImported"] = "Пресет успешно импортирован!";
            ru["InvalidPresetCode"] = "В буфере нет валидного кода GCC.";
            ru["BtnAddGame"] = "+ Активное";
            ru["BtnBrowseGame"] = "+ Файл (.exe)";
            ru["BtnScanGames"] = "Автопоиск";
            ru["ScanResultMsg"] = "Сканирование завершено: найдено {0} установленных игр!";
            ru["BrowseGameTitle"] = "Выберите исполняемый файл игры или программы (.exe)";
            ru["BtnDeleteGame"] = "";
            ru["BtnSupport"] = "Поддержка";

            ru["AutoDetect"] = "Автоматически переключать профиль при фокусе игры";
            ru["AutoRestore"] = "Автоматически возвращать стандартные цвета на Рабочем столе";
            ru["AllowDesktop"] = "Разрешить буст на Рабочем столе (По умолчанию выкл — бережёт глаза)";
            ru["ShowOSD"] = "Показывать OSD-уведомление в игре при нажатии хоткея";
            ru["AudioFeedback"] = "Тактильный звуковой щелчок (хоткеи)";
            ru["AudioVolume"] = "Громкость щелчка:";
            ru["StartWithWindows"] = "Запускать свернутым вместе с Windows";

            ru["StatusReady"] = "● Готово • Аппаратная GDI-калибровка активна";
            ru["StatusGameActive"] = "Игра в фокусе: {0} ({1})";
            ru["StatusDesktop"] = "● Рабочий стол • Возвращены обычные цвета";
            ru["StatusToggledOff"] = "● Калибровка временно выключена (Ctrl+F10)";

            ru["HkToggle"] = "Вкл / Выкл (Быстрый сброс):";
            ru["HkNext"] = "Следующий пресет по кругу:";
            ru["HkGammaDec"] = "Гамма –шаг:";
            ru["HkGammaInc"] = "Гамма +шаг:";
            ru["HkContrastDec"] = "Контраст –1%:";
            ru["HkContrastInc"] = "Контраст +1%:";
            ru["HkBrightDec"] = "Яркость –1%:";
            ru["HkBrightInc"] = "Яркость +1%:";
            ru["HkShortToggle"] = "Вкл / Сброс 1.0";
            ru["HkShortNext"] = "След. пресет";
            ru["HkShortGammaDec"] = "Гамма –шаг";
            ru["HkShortGammaInc"] = "Гамма +шаг";
            ru["HkShortContrastDec"] = "Контраст –1%";
            ru["HkShortContrastInc"] = "Контраст +1%";
            ru["HkShortBrightDec"] = "Яркость –1%";
            ru["HkShortBrightInc"] = "Яркость +1%";
            ru["BtnResetHotkeys"] = "Сбросить по умолчанию";
            ru["HkHint"] = "Кликните по кнопке, чтобы задать свои клавиши (Esc — отмена)";

            ru["SupportTitle"] = "Поддержка проекта VisioNAT";
            ru["SupportDesc"] = "VisioNAT настраивает цвета SDR-дисплея через Windows GDI. Поддержка добровольная.";
            ru["ProjectSupport"] = "Поддержать проект";
            ru["ProjectWebsite"] = "Сайт";
            ru["ProjectSource"] = "Исходники";
            ru["ProjectIssues"] = "Сообщить об ошибке";
            ru["ProjectDocs"] = "Документация";
            ru["ProjectEmail"] = "Email для связи";
            ru["ProjectUnconfigured"] = "Официальные контакты и реквизиты пока не настроены.";
            ru["ProjectOpen"] = "Открыть";
            ru["ProjectCopy"] = "Копировать";
            ru["ProjectCopied"] = "Скопировано";
            ru["Copied"] = "Скопировано в буфер!";
            ru["Close"] = "Закрыть";
            ru["TelemHotkeys"] = "Горячие клавиши";
            ru["TelemToggle"] = "Вкл/Выкл";
            ru["TelemNextPreset"] = "След. пресет";
            ru["TelemEngine"] = "Движок";
            ru["TelemDisplay"] = "Дисплей";
            ru["TelemAllDisplays"] = "Все мониторы";
            ru["TelemGameScreenAuto"] = "Экран игры (Авто)";
            ru["StatusMasterOff"] = "МАСТЕР: ВЫКЛ • Калибровка восстановлена";
            ru["StatusRestorePending"] = "Восстановление калибровки ожидает подтверждения";
            ru["StatusEditingWillApply"] = "Редактирование '{0}' ({1}) • В игре активно: {2}";
            ru["StatusEditingDesktop"] = "Редактирование '{0}' ({1}) • Применится при фокусе игры";
            ru["ProtectedDesktopMsg"] = "Профиль [ Рабочий стол ] защищен от удаления.";
            ru["CannotDeleteLastMsg"] = "Нельзя удалить единственный оставшийся профиль.";


            Loc["RU"] = ru;
            // ================= German =================
            var de = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            de["AppTitle"] = "VisioNAT";
            de["AppSubtitle"] = "Universeller Hardware-Gamma- und Farbverstärker";
            de["TabMain"] = "Kalibrierung";
            de["TabGames"] = "Spiele & Profile";
            de["TabHotkeys"] = "Hotkeys";
            de["TabAbout"] = "Über & Spenden";
            de["NavControls"] = "Steuerung";
            de["NavSettings"] = "Einstellungen";
            de["SecDisplay"] = "MONITOR & ANZEIGE";
            de["SecAutomation"] = "AUTOMATISIERUNG & HUD";
            de["SecAudio"] = "TAKTILER AUDIO-KLICK";
            de["SecAppearance"] = "DESIGN & TRANSPARENZ";
            de["SecBackup"] = "BACKUP & KONFIGURATION";
            de["SecHotkeys"] = "HOTKEY-ÜBERSICHT";
            de["ThemeLabel"] = "Design:";
            de["OpacityLabel"] = "Transparenz:";
            de["GameLabel"] = "Spiel:";
            de["PresetLabel"] = "Profil:";
            de["GammaLabel"] = "Gamma:";
            de["BrightnessLabel"] = "Helligkeit:";
            de["ContrastLabel"] = "Kontrast:";
            de["CurveModeLabel"] = "Kurvenmodus:";
            de["CurveLinear"] = "Linear (Standard)";
            de["CurveSCurve"] = "S-Kurve (Schatten-Boost)";
            de["BtnReset"] = "Reset 1.0";
            de["BtnApply"] = "Live anwenden";
            de["BtnSavePreset"] = "Speichern";
            de["BtnAddPreset"] = "Neu";
            de["BtnDeletePreset"] = "Löschen";
            de["PresetPromptTitle"] = "Neues Profil";
            de["PresetPromptDesc"] = "Namen für neues Profil eingeben:";
            de["PresetDeleteConfirm"] = "Profil '{0}' löschen?";
            de["CannotDeleteLastPreset"] = "Das letzte verbleibende Profil kann nicht gelöscht werden.";
            de["BtnSharePreset"] = "Teilen";
            de["BtnImportPreset"] = "Import";
            de["BtnExportConfig"] = "Backup...";
            de["BtnImportConfig"] = "Wiederherstellen...";
            de["DisplayTargetLabel"] = "Ziel-Monitor:";
            de["DisplayTargetGame"] = "Nur Spiel-Bildschirm (Auto)";
            de["DisplayTargetAll"] = "Alle Monitore";
            de["PresetCopied"] = "Profil-Code in die Zwischenablage kopiert!";
            de["PresetImported"] = "Profil erfolgreich importiert!";
            de["InvalidPresetCode"] = "Zwischenablage enthält keinen gültigen GCC-Code.";
            de["BtnAddGame"] = "+ Aktiv";
            de["BtnBrowseGame"] = "Durchsuchen...";
            de["BtnDeleteGame"] = "";
            de["BtnSupport"] = "Support";
            de["AutoDetect"] = "Profil automatisch bei Spielfokus wechseln";
            de["AutoRestore"] = "Standardfarben auf dem Desktop wiederherstellen";
            de["AllowDesktop"] = "Farb-Boost auf Desktop erlauben (Standard: Aus — schont Augen)";
            de["ShowOSD"] = "In-Game OSD-Benachrichtigung bei Hotkeys anzeigen";
            de["AudioFeedback"] = "Akustischer Klick bei Hotkey-Betätigung";
            de["AudioVolume"] = "Klick-Lautstärke:";
            de["StartWithWindows"] = "Minimiert mit Windows starten";
            de["StatusReady"] = "● Bereit • Hardware-GDI-Gamma aktiv";
            de["StatusGameActive"] = "Spiel aktiv: {0} ({1})";
            de["StatusDesktop"] = "● Desktop-Fokus • Standardfarben aktiv";
            de["StatusToggledOff"] = "● Kalibrierung vorübergehend deaktiviert (Ctrl+F10)";
            de["HkToggle"] = "Ein / Aus (Schnell-Reset):";
            de["HkNext"] = "Nächstes Profil durchschalten:";
            de["HkGammaDec"] = "Gamma verringern:";
            de["HkGammaInc"] = "Gamma erhöhen:";
            de["HkContrastDec"] = "Kontrast -1%:";
            de["HkContrastInc"] = "Kontrast +1%:";
            de["HkBrightDec"] = "Helligkeit -1%:";
            de["HkBrightInc"] = "Helligkeit +1%:";
            de["SupportTitle"] = "VisioNAT unterstützen";
            de["SupportDesc"] = "VisioNAT passt SDR-Anzeigefarben über Windows GDI an. Unterstützung ist freiwillig.";
            de["ProjectSupport"] = "Projekt unterstützen";
            de["ProjectWebsite"] = "Website";
            de["ProjectSource"] = "Quellcode";
            de["ProjectIssues"] = "Fehler melden";
            de["ProjectDocs"] = "Dokumentation";
            de["ProjectEmail"] = "Kontakt-E-Mail";
            de["ProjectUnconfigured"] = "Offizielle Kontakte und Zahlungsdaten sind nicht eingerichtet.";
            de["ProjectOpen"] = "Öffnen";
            de["ProjectCopy"] = "Kopieren";
            de["ProjectCopied"] = "Kopiert";
            de["Copied"] = "Kopiert!";
            de["Close"] = "Schließen";
            de["TelemHotkeys"] = "Tastenkürzel";
            de["TelemToggle"] = "Umschalten";
            de["TelemNextPreset"] = "Nächstes Preset";
            de["TelemEngine"] = "Engine";
            de["TelemDisplay"] = "Anzeige";
            de["TelemAllDisplays"] = "Alle Anzeigen";
            de["TelemGameScreenAuto"] = "Spielbildschirm (Auto)";
            de["StatusMasterOff"] = "Master AUS • Hardware-Kalibrierung wiederhergestellt";
            de["StatusRestorePending"] = "Hardware-Wiederherstellung wartet auf Bestätigung";
            de["StatusEditingWillApply"] = "Bearbeiten '{0}' ({1}) • Im Spiel aktiv: {2}";
            de["StatusEditingDesktop"] = "Bearbeiten '{0}' ({1}) • Wird bei Spielfokus angewendet";
            de["ProtectedDesktopMsg"] = "Das Desktop-Profil ist geschützt und kann nicht gelöscht werden.";
            de["CannotDeleteLastMsg"] = "Das letzte verbleibende Profil kann nicht gelöscht werden.";

                        de["BtnScanGames"] = "Spiele automatisch scannen";
            de["ScanResultMsg"] = "Scan abgeschlossen: {0} Spiele/Profile gefunden.";
            de["BrowseGameTitle"] = "Ausführbare Datei des Spiels (.exe) auswählen";
            de["HkShortToggle"] = "Master Umschalten";
            de["HkShortNext"] = "Nächstes Profil";
            de["HkShortGammaDec"] = "Gamma -0.02";
            de["HkShortGammaInc"] = "Gamma +0.02";
            de["HkShortContrastDec"] = "Kontrast -1%";
            de["HkShortContrastInc"] = "Kontrast +1%";
            de["HkShortBrightDec"] = "Helligkeit -1%";
            de["HkShortBrightInc"] = "Helligkeit +1%";
            de["BtnResetHotkeys"] = "Auf Standard zurücksetzen";
            de["HkHint"] = "Klicken Sie in das Feld, drücken Sie die Tastenkombination und speichern Sie.";
            Loc["DE"] = de;

            // ================= French =================
            var fr = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            fr["AppTitle"] = "VisioNAT";
            fr["AppSubtitle"] = "Améliorateur matériel de gamma et de couleurs";
            fr["TabMain"] = "Étalonnage";
            fr["TabGames"] = "Jeux & Profils";
            fr["TabHotkeys"] = "Raccourcis";
            fr["TabAbout"] = "À propos & Dons";
            fr["NavControls"] = "Contrôles";
            fr["NavSettings"] = "Paramètres";
            fr["SecDisplay"] = "ÉCRAN & AFFICHAGE";
            fr["SecAutomation"] = "AUTOMATISATION & HUD";
            fr["SecAudio"] = "CLIC AUDIO TACTILE";
            fr["SecAppearance"] = "THÈME & TRANSPARENCE";
            fr["SecBackup"] = "SAUVEGARDE & CONFIG";
            fr["SecHotkeys"] = "RÉFÉRENCE DES RACCOURCIS";
            fr["ThemeLabel"] = "Thème :";
            fr["OpacityLabel"] = "Transparence :";
            fr["GameLabel"] = "Jeu :";
            fr["PresetLabel"] = "Profil :";
            fr["GammaLabel"] = "Gamma :";
            fr["BrightnessLabel"] = "Luminosité :";
            fr["ContrastLabel"] = "Contraste :";
            fr["CurveModeLabel"] = "Mode de courbe :";
            fr["CurveLinear"] = "Linéaire (Standard)";
            fr["CurveSCurve"] = "Courbe S (Boost des ombres)";
            fr["BtnReset"] = "Reset 1.0";
            fr["BtnApply"] = "Appliquer en direct";
            fr["BtnSavePreset"] = "Enregistrer";
            fr["BtnAddPreset"] = "Nouveau";
            fr["BtnDeletePreset"] = "Supprimer";
            fr["PresetPromptTitle"] = "Nouveau profil";
            fr["PresetPromptDesc"] = "Nom du nouveau profil :";
            fr["PresetDeleteConfirm"] = "Supprimer le profil '{0}' ?";
            fr["CannotDeleteLastPreset"] = "Impossible de supprimer le dernier profil restant.";
            fr["BtnSharePreset"] = "Partager";
            fr["BtnImportPreset"] = "Importer";
            fr["BtnExportConfig"] = "Sauvegarde...";
            fr["BtnImportConfig"] = "Restaurer...";
            fr["DisplayTargetLabel"] = "Écran cible :";
            fr["DisplayTargetGame"] = "Écran de jeu uniquement (Auto)";
            fr["DisplayTargetAll"] = "Tous les écrans";
            fr["PresetCopied"] = "Code du profil copié dans le presse-papiers !";
            fr["PresetImported"] = "Profil importé avec succès !";
            fr["InvalidPresetCode"] = "Le presse-papiers ne contient pas de code GCC valide.";
            fr["BtnAddGame"] = "+ Actif";
            fr["BtnBrowseGame"] = "Parcourir...";
            fr["BtnDeleteGame"] = "";
            fr["BtnSupport"] = "Soutien";
            fr["AutoDetect"] = "Basculer de profil automatiquement quand le jeu est actif";
            fr["AutoRestore"] = "Restaurer les couleurs normales sur le Bureau";
            fr["AllowDesktop"] = "Autoriser le boost sur le Bureau (Par défaut Désactivé — protège les yeux)";
            fr["ShowOSD"] = "Afficher notification HUD en jeu sur raccourci";
            fr["AudioFeedback"] = "Clic audio tactile lors des raccourcis";
            fr["AudioVolume"] = "Volume du clic :";
            fr["StartWithWindows"] = "Démarrer réduit avec Windows";
            fr["StatusReady"] = "● Prêt • Gamma matériel GDI actif";
            fr["StatusGameActive"] = "Jeu actif : {0} ({1})";
            fr["StatusDesktop"] = "● Bureau • Couleurs normales restaurées";
            fr["StatusToggledOff"] = "● Étalonnage désactivé temporairement (Ctrl+F10)";
            fr["HkToggle"] = "Activer / Désactiver :";
            fr["HkNext"] = "Profil suivant :";
            fr["HkGammaDec"] = "Gamma - :";
            fr["HkGammaInc"] = "Gamma + :";
            fr["HkContrastDec"] = "Contraste -1% :";
            fr["HkContrastInc"] = "Contraste +1% :";
            fr["HkBrightDec"] = "Luminosité -1% :";
            fr["HkBrightInc"] = "Luminosité +1% :";
            fr["SupportTitle"] = "Soutenir VisioNAT";
            fr["SupportDesc"] = "VisioNAT ajuste les couleurs SDR via Windows GDI. Le soutien est facultatif.";
            fr["ProjectSupport"] = "Soutenir le projet";
            fr["ProjectWebsite"] = "Site";
            fr["ProjectSource"] = "Code source";
            fr["ProjectIssues"] = "Signaler un problème";
            fr["ProjectDocs"] = "Documentation";
            fr["ProjectEmail"] = "E-mail de contact";
            fr["ProjectUnconfigured"] = "Les contacts et moyens de paiement officiels ne sont pas configurés.";
            fr["ProjectOpen"] = "Ouvrir";
            fr["ProjectCopy"] = "Copier";
            fr["ProjectCopied"] = "Copié";
            fr["Copied"] = "Copié !";
            fr["Close"] = "Fermer";
            fr["TelemHotkeys"] = "Raccourcis";
            fr["TelemToggle"] = "Basculer";
            fr["TelemNextPreset"] = "Preset suivant";
            fr["TelemEngine"] = "Moteur";
            fr["TelemDisplay"] = "Affichage";
            fr["TelemAllDisplays"] = "Tous les écrans";
            fr["TelemGameScreenAuto"] = "Écran de jeu (Auto)";
            fr["StatusMasterOff"] = "Master DÉSACTIVÉ • Étalonnage restauré";
            fr["StatusRestorePending"] = "Restauration en attente de vérification";
            fr["StatusEditingWillApply"] = "Édition '{0}' ({1}) • Actif en jeu : {2}";
            fr["StatusEditingDesktop"] = "Édition '{0}' ({1}) • S'appliquera au focus du jeu";
            fr["ProtectedDesktopMsg"] = "Le profil Bureau est protégé et ne peut pas être supprimé.";
            fr["CannotDeleteLastMsg"] = "Impossible de supprimer le dernier profil restant.";

                        fr["BtnScanGames"] = "Analyser les jeux auto";
            fr["ScanResultMsg"] = "Analyse terminée : {0} jeux/profils trouvés.";
            fr["BrowseGameTitle"] = "Sélectionner le fichier exécutable (.exe)";
            fr["HkShortToggle"] = "Basculer Master";
            fr["HkShortNext"] = "Profil suivant";
            fr["HkShortGammaDec"] = "Gamma -0.02";
            fr["HkShortGammaInc"] = "Gamma +0.02";
            fr["HkShortContrastDec"] = "Contraste -1%";
            fr["HkShortContrastInc"] = "Contraste +1%";
            fr["HkShortBrightDec"] = "Luminosité -1%";
            fr["HkShortBrightInc"] = "Luminosité +1%";
            fr["BtnResetHotkeys"] = "Réinitialiser par défaut";
            fr["HkHint"] = "Cliquez sur le champ, appuyez sur votre combinaison de touches, puis enregistrez.";
            Loc["FR"] = fr;

            // ================= Spanish =================
            var es = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            es["AppTitle"] = "VisioNAT";
            es["AppSubtitle"] = "Mejorador de hardware de gamma y color para juegos";
            es["TabMain"] = "Calibración";
            es["TabGames"] = "Juegos & Perfiles";
            es["TabHotkeys"] = "Atajos";
            es["TabAbout"] = "Acerca de & Donar";
            es["NavControls"] = "Controles";
            es["NavSettings"] = "Ajustes";
            es["SecDisplay"] = "PANTALLA & MONITOR";
            es["SecAutomation"] = "AUTOMATIZACIÓN & HUD";
            es["SecAudio"] = "CLIC DE AUDIO TÁCTIL";
            es["SecAppearance"] = "TEMA & TRANSPARENCIA";
            es["SecBackup"] = "COPIA DE SEGURIDAD & CONFIG";
            es["SecHotkeys"] = "ATAJOS DE TECLADO";
            es["ThemeLabel"] = "Tema:";
            es["OpacityLabel"] = "Transparencia:";
            es["GameLabel"] = "Juego:";
            es["PresetLabel"] = "Perfil:";
            es["GammaLabel"] = "Gamma:";
            es["BrightnessLabel"] = "Brillo:";
            es["ContrastLabel"] = "Contraste:";
            es["CurveModeLabel"] = "Modo de curva:";
            es["CurveLinear"] = "Lineal (Estándar)";
            es["CurveSCurve"] = "Curva S (Realce de sombras)";
            es["BtnReset"] = "Reset 1.0";
            es["BtnApply"] = "Aplicar en vivo";
            es["BtnSavePreset"] = "Guardar";
            es["BtnAddPreset"] = "Nuevo";
            es["BtnDeletePreset"] = "Eliminar";
            es["PresetPromptTitle"] = "Nuevo perfil";
            es["PresetPromptDesc"] = "Nombre para el nuevo perfil:";
            es["PresetDeleteConfirm"] = "¿Eliminar perfil '{0}'?";
            es["CannotDeleteLastPreset"] = "No se puede eliminar el único perfil restante.";
            es["BtnSharePreset"] = "Compartir";
            es["BtnImportPreset"] = "Importar";
            es["BtnExportConfig"] = "Copia...";
            es["BtnImportConfig"] = "Restaurar...";
            es["DisplayTargetLabel"] = "Monitor objetivo:";
            es["DisplayTargetGame"] = "Solo pantalla del juego (Auto)";
            es["DisplayTargetAll"] = "Todos los monitores";
            es["PresetCopied"] = "¡Código de perfil copiado al portapapeles!";
            es["PresetImported"] = "¡Perfil importado con éxito!";
            es["InvalidPresetCode"] = "El portapapeles no contiene un código GCC válido.";
            es["BtnAddGame"] = "+ Activo";
            es["BtnBrowseGame"] = "Examinar...";
            es["BtnDeleteGame"] = "";
            es["BtnSupport"] = "Apoyar";
            es["AutoDetect"] = "Cambiar perfil automáticamente según el juego activo";
            es["AutoRestore"] = "Restaurar colores normales en el Escritorio";
            es["AllowDesktop"] = "Permitir realce en Escritorio (Por defecto Desactivado — cuida la vista)";
            es["ShowOSD"] = "Mostrar notificación HUD en juego con atajos";
            es["AudioFeedback"] = "Clic táctil sonoro al usar atajos";
            es["AudioVolume"] = "Volumen de clic:";
            es["StartWithWindows"] = "Iniciar minimizado con Windows";
            es["StatusReady"] = "● Listo • Gamma hardware GDI activo";
            es["StatusGameActive"] = "Juego activo: {0} ({1})";
            es["StatusDesktop"] = "● Escritorio • Colores estándar restaurados";
            es["StatusToggledOff"] = "● Calibración desactivada temporalmente (Ctrl+F10)";
            es["HkToggle"] = "Activar / Desactivar :";
            es["HkNext"] = "Siguiente perfil:";
            es["HkGammaDec"] = "Gamma - :";
            es["HkGammaInc"] = "Gamma + :";
            es["HkContrastDec"] = "Contraste -1% :";
            es["HkContrastInc"] = "Contraste +1% :";
            es["HkBrightDec"] = "Brillo -1% :";
            es["HkBrightInc"] = "Brillo +1% :";
            es["SupportTitle"] = "Apoyar el proyecto VisioNAT";
            es["SupportDesc"] = "VisioNAT ajusta los colores SDR mediante Windows GDI. El apoyo es voluntario.";
            es["ProjectSupport"] = "Apoyar el proyecto";
            es["ProjectWebsite"] = "Sitio web";
            es["ProjectSource"] = "Código fuente";
            es["ProjectIssues"] = "Informar de un problema";
            es["ProjectDocs"] = "Documentación";
            es["ProjectEmail"] = "Correo de contacto";
            es["ProjectUnconfigured"] = "Los contactos y datos de pago oficiales no están configurados.";
            es["ProjectOpen"] = "Abrir";
            es["ProjectCopy"] = "Copiar";
            es["ProjectCopied"] = "Copiado";
            es["Copied"] = "¡Copiado!";
            es["Close"] = "Cerrar";
            es["TelemHotkeys"] = "Atajos";
            es["TelemToggle"] = "Alternar";
            es["TelemNextPreset"] = "Siguiente preset";
            es["TelemEngine"] = "Motor";
            es["TelemDisplay"] = "Pantalla";
            es["TelemAllDisplays"] = "Todas las pantallas";
            es["TelemGameScreenAuto"] = "Pantalla del juego (Auto)";
            es["StatusMasterOff"] = "Maestro DESACTIVADO • Calibración restaurada";
            es["StatusRestorePending"] = "Restauración de hardware pendiente de verificación";
            es["StatusEditingWillApply"] = "Editando '{0}' ({1}) • Activo en juego: {2}";
            es["StatusEditingDesktop"] = "Editando '{0}' ({1}) • Se aplicará al enfocar el juego";
            es["ProtectedDesktopMsg"] = "El perfil Escritorio está protegido y no se puede eliminar.";
            es["CannotDeleteLastMsg"] = "No se puede eliminar el último perfil restante.";

                        es["BtnScanGames"] = "Escanear juegos auto";
            es["ScanResultMsg"] = "Escaneo completado: {0} juegos/perfiles encontrados.";
            es["BrowseGameTitle"] = "Seleccionar archivo ejecutable (.exe)";
            es["HkShortToggle"] = "Alternar Master";
            es["HkShortNext"] = "Siguiente perfil";
            es["HkShortGammaDec"] = "Gamma -0.02";
            es["HkShortGammaInc"] = "Gamma +0.02";
            es["HkShortContrastDec"] = "Contraste -1%";
            es["HkShortContrastInc"] = "Contraste +1%";
            es["HkShortBrightDec"] = "Brillo -1%";
            es["HkShortBrightInc"] = "Brillo +1%";
            es["BtnResetHotkeys"] = "Restablecer por defecto";
            es["HkHint"] = "Haga clic en el campo, presione la combinación de teclas y guarde.";
            Loc["ES"] = es;

            // ================= Portuguese =================
            var pt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            pt["AppTitle"] = "VisioNAT";
            pt["AppSubtitle"] = "Aprimorador de cores e gamma por hardware";
            pt["TabMain"] = "Calibração";
            pt["TabGames"] = "Jogos & Perfis";
            pt["TabHotkeys"] = "Atalhos";
            pt["TabAbout"] = "Sobre & Doações";
            pt["NavControls"] = "Controles";
            pt["NavSettings"] = "Configurações";
            pt["SecDisplay"] = "TELA & MONITOR";
            pt["SecAutomation"] = "AUTOMAÇÃO & HUD";
            pt["SecAudio"] = "CLIQUE DE ÁUDIO TÁTIL";
            pt["SecAppearance"] = "TEMA & TRANSPARÊNCIA";
            pt["SecBackup"] = "BACKUP & CONFIGURAÇÃO";
            pt["SecHotkeys"] = "LISTA DE ATALHOS";
            pt["ThemeLabel"] = "Tema:";
            pt["OpacityLabel"] = "Transparência:";
            pt["GameLabel"] = "Jogo:";
            pt["PresetLabel"] = "Perfil:";
            pt["GammaLabel"] = "Gamma:";
            pt["BrightnessLabel"] = "Brilho:";
            pt["ContrastLabel"] = "Contraste:";
            pt["CurveModeLabel"] = "Curva de Tom:";
            pt["CurveLinear"] = "Linear (Padrão)";
            pt["CurveSCurve"] = "Curva S (Realce de Sombras)";
            pt["BtnReset"] = "Reset 1.0";
            pt["BtnApply"] = "Aplicar ao vivo";
            pt["BtnSavePreset"] = "Salvar";
            pt["BtnAddPreset"] = "Novo";
            pt["BtnDeletePreset"] = "Excluir";
            pt["PresetPromptTitle"] = "Novo Perfil";
            pt["PresetPromptDesc"] = "Digite o nome para o novo perfil:";
            pt["PresetDeleteConfirm"] = "Excluir o perfil '{0}'?";
            pt["CannotDeleteLastPreset"] = "Não é possível excluir o último perfil restante.";
            pt["BtnSharePreset"] = "Compartilhar";
            pt["BtnImportPreset"] = "Importar";
            pt["BtnExportConfig"] = "Backup...";
            pt["BtnImportConfig"] = "Restaurar...";
            pt["DisplayTargetLabel"] = "Monitor de Destino:";
            pt["DisplayTargetGame"] = "Apenas tela do jogo (Auto)";
            pt["DisplayTargetAll"] = "Todos os monitores";
            pt["PresetCopied"] = "Código do perfil copiado para a área de transferência!";
            pt["PresetImported"] = "Perfil importado com sucesso!";
            pt["InvalidPresetCode"] = "A área de transferência não contém um código GCC válido.";
            pt["BtnAddGame"] = "+ Ativo";
            pt["BtnBrowseGame"] = "Procurar...";
            pt["BtnDeleteGame"] = "";
            pt["BtnSupport"] = "Apoiar";
            pt["AutoDetect"] = "Trocar perfil automaticamente ao focar o jogo";
            pt["AutoRestore"] = "Restaurar cores normais na Área de Trabalho";
            pt["AllowDesktop"] = "Permitir realce na Área de Trabalho (Desativado por padrão — protege os olhos)";
            pt["ShowOSD"] = "Exibir notificação HUD no jogo com atalhos";
            pt["AudioFeedback"] = "Clique sonoro tátil ao acionar atalhos";
            pt["AudioVolume"] = "Volume do clique:";
            pt["StartWithWindows"] = "Iniciar minimizado com o Windows";
            pt["StatusReady"] = "● Pronto • Gamma por hardware GDI ativo";
            pt["StatusGameActive"] = "Jogo ativo: {0} ({1})";
            pt["StatusDesktop"] = "● Área de Trabalho • Cores normais restauradas";
            pt["StatusToggledOff"] = "● Calibração desativada temporariamente (Ctrl+F10)";
            pt["HkToggle"] = "Ligar / Desligar:";
            pt["HkNext"] = "Próximo perfil:";
            pt["HkGammaDec"] = "Gamma - :";
            pt["HkGammaInc"] = "Gamma + :";
            pt["HkContrastDec"] = "Contraste -1% :";
            pt["HkContrastInc"] = "Contraste +1% :";
            pt["HkBrightDec"] = "Brilho -1% :";
            pt["HkBrightInc"] = "Brilho +1% :";
            pt["SupportTitle"] = "Apoie o VisioNAT";
            pt["SupportDesc"] = "VisioNAT ajusta as cores SDR via Windows GDI. O apoio é voluntário.";
            pt["ProjectSupport"] = "Apoiar o projeto";
            pt["ProjectWebsite"] = "Site";
            pt["ProjectSource"] = "Código-fonte";
            pt["ProjectIssues"] = "Reportar problema";
            pt["ProjectDocs"] = "Documentação";
            pt["ProjectEmail"] = "Email de contacto";
            pt["ProjectUnconfigured"] = "Os contactos e dados de pagamento oficiais não estão configurados.";
            pt["ProjectOpen"] = "Abrir";
            pt["ProjectCopy"] = "Copiar";
            pt["ProjectCopied"] = "Copiado";
            pt["Copied"] = "Copiado!";
            pt["Close"] = "Fechar";
            pt["TelemHotkeys"] = "Atalhos";
            pt["TelemToggle"] = "Alternar";
            pt["TelemNextPreset"] = "Próximo preset";
            pt["TelemEngine"] = "Motor";
            pt["TelemDisplay"] = "Tela";
            pt["TelemAllDisplays"] = "Todas as telas";
            pt["TelemGameScreenAuto"] = "Tela do jogo (Auto)";
            pt["StatusMasterOff"] = "Master DESLIGADO • Calibração restaurada";
            pt["StatusRestorePending"] = "Restauração de hardware aguardando verificação";
            pt["StatusEditingWillApply"] = "Editando '{0}' ({1}) • Ativo no jogo: {2}";
            pt["StatusEditingDesktop"] = "Editando '{0}' ({1}) • Aplicará ao focar o jogo";
            pt["ProtectedDesktopMsg"] = "O perfil Área de Trabalho é protegido e não pode ser excluído.";
            pt["CannotDeleteLastMsg"] = "Não é possível excluir o último perfil restante.";

                        pt["BtnScanGames"] = "Escanear jogos auto";
            pt["ScanResultMsg"] = "Escaneamento concluído: {0} jogos/perfis encontrados.";
            pt["BrowseGameTitle"] = "Selecionar arquivo executável (.exe)";
            pt["HkShortToggle"] = "Alternar Master";
            pt["HkShortNext"] = "Próximo perfil";
            pt["HkShortGammaDec"] = "Gama -0.02";
            pt["HkShortGammaInc"] = "Gama +0.02";
            pt["HkShortContrastDec"] = "Contraste -1%";
            pt["HkShortContrastInc"] = "Contraste +1%";
            pt["HkShortBrightDec"] = "Brilho -1%";
            pt["HkShortBrightInc"] = "Brilho +1%";
            pt["BtnResetHotkeys"] = "Redefinir padrões";
            pt["HkHint"] = "Clique no campo, pressione a combinação de teclas e salve.";
            Loc["PT"] = pt;

            // ================= Polish =================
            var pl = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            pl["AppTitle"] = "VisioNAT";
            pl["AppSubtitle"] = "Sprzętowy wzmacniacz gammy i kolorów w grach";
            pl["TabMain"] = "Kalibracja";
            pl["TabGames"] = "Gry i profile";
            pl["TabHotkeys"] = "Skróty klawiszowe";
            pl["TabAbout"] = "O programie i wsparcie";
            pl["NavControls"] = "Sterowanie";
            pl["NavSettings"] = "Ustawienia";
            pl["SecDisplay"] = "EKRAN I MONITOR";
            pl["SecAutomation"] = "AUTOMATYZACJA I HUD";
            pl["SecAudio"] = "DŹWIĘKOWY KLIK";
            pl["SecAppearance"] = "MOTYW I PRZEZROCZYSTOŚĆ";
            pl["SecBackup"] = "KOPIA ZAPASOWA I KONFIG";
            pl["SecHotkeys"] = "LISTA SKRÓTÓW";
            pl["ThemeLabel"] = "Motyw:";
            pl["OpacityLabel"] = "Przezroczystość:";
            pl["GameLabel"] = "Gra:";
            pl["PresetLabel"] = "Profil:";
            pl["GammaLabel"] = "Gamma:";
            pl["BrightnessLabel"] = "Jasność:";
            pl["ContrastLabel"] = "Kontrast:";
            pl["CurveModeLabel"] = "Krzywa tonalna:";
            pl["CurveLinear"] = "Liniowa (Standard)";
            pl["CurveSCurve"] = "Krzywa S (Wzmocnienie cieni)";
            pl["BtnReset"] = "Reset 1.0";
            pl["BtnApply"] = "Zastosuj na żywo";
            pl["BtnSavePreset"] = "Zapisz";
            pl["BtnAddPreset"] = "Nowy";
            pl["BtnDeletePreset"] = "Usuń";
            pl["PresetPromptTitle"] = "Nowy profil";
            pl["PresetPromptDesc"] = "Wpisz nazwę nowego profilu:";
            pl["PresetDeleteConfirm"] = "Usunąć profil '{0}'?";
            pl["CannotDeleteLastPreset"] = "Nie można usunąć ostatniego profilu.";
            pl["BtnSharePreset"] = "Udostępnij";
            pl["BtnImportPreset"] = "Importuj";
            pl["BtnExportConfig"] = "Backup...";
            pl["BtnImportConfig"] = "Przywróć...";
            pl["DisplayTargetLabel"] = "Monitor docelowy:";
            pl["DisplayTargetGame"] = "Tylko ekran z grą (Auto)";
            pl["DisplayTargetAll"] = "Wszystkie monitory";
            pl["PresetCopied"] = "Kod profilu skopiowany do schowka!";
            pl["PresetImported"] = "Pomyślnie zaimportowano profil!";
            pl["InvalidPresetCode"] = "Schowek nie zawiera prawidłowego kodu GCC.";
            pl["BtnAddGame"] = "+ Aktywna";
            pl["BtnBrowseGame"] = "Przeglądaj...";
            pl["BtnDeleteGame"] = "";
            pl["BtnSupport"] = "Wsparcie";
            pl["AutoDetect"] = "Automatycznie przełączaj profil po aktywacji okna gry";
            pl["AutoRestore"] = "Przywracaj normalne kolory na Pulpicie";
            pl["AllowDesktop"] = "Zezwól na wzmocnienie na Pulpicie (Domyślnie Wyłączone — chroni wzrok)";
            pl["ShowOSD"] = "Pokazuj powiadomienie HUD w grze po użyciu skrótu";
            pl["AudioFeedback"] = "Dźwiękowy klik przy użyciu skrótów";
            pl["AudioVolume"] = "Głośność kliku:";
            pl["StartWithWindows"] = "Uruchamiaj zminimalizowany ze startem Windows";
            pl["StatusReady"] = "● Gotowe • Sprzętowa gamma GDI aktywna";
            pl["StatusGameActive"] = "Gra aktywna: {0} ({1})";
            pl["StatusDesktop"] = "● Pulpit • Przywrócono standardowe kolory";
            pl["StatusToggledOff"] = "● Kalibracja tymczasowo wyłączona (Ctrl+F10)";
            pl["HkToggle"] = "Włącz / Wyłącz:";
            pl["HkNext"] = "Następny profil:";
            pl["HkGammaDec"] = "Gamma - :";
            pl["HkGammaInc"] = "Gamma + :";
            pl["HkContrastDec"] = "Kontrast -1% :";
            pl["HkContrastInc"] = "Kontrast +1% :";
            pl["HkBrightDec"] = "Jasność -1% :";
            pl["HkBrightInc"] = "Jasność +1% :";
            pl["SupportTitle"] = "Wesprzyj projekt VisioNAT";
            pl["SupportDesc"] = "VisioNAT reguluje kolory SDR przez Windows GDI. Wsparcie jest dobrowolne.";
            pl["ProjectSupport"] = "Wesprzyj projekt";
            pl["ProjectWebsite"] = "Strona";
            pl["ProjectSource"] = "Kod źródłowy";
            pl["ProjectIssues"] = "Zgłoś problem";
            pl["ProjectDocs"] = "Dokumentacja";
            pl["ProjectEmail"] = "E-mail kontaktowy";
            pl["ProjectUnconfigured"] = "Oficjalne kontakty i dane płatności nie są skonfigurowane.";
            pl["ProjectOpen"] = "Otwórz";
            pl["ProjectCopy"] = "Kopiuj";
            pl["ProjectCopied"] = "Skopiowano";
            pl["Copied"] = "Skopiowano!";
            pl["Close"] = "Zamknij";
            pl["TelemHotkeys"] = "Skróty";
            pl["TelemToggle"] = "Przełącz";
            pl["TelemNextPreset"] = "Następny preset";
            pl["TelemEngine"] = "Silnik";
            pl["TelemDisplay"] = "Ekran";
            pl["TelemAllDisplays"] = "Wszystkie ekrany";
            pl["TelemGameScreenAuto"] = "Ekran gry (Auto)";
            pl["StatusMasterOff"] = "Główny WYŁ • Przywrócono kalibrację";
            pl["StatusRestorePending"] = "Przywracanie kalibracji oczekuje na weryfikację";
            pl["StatusEditingWillApply"] = "Edycja '{0}' ({1}) • Aktywne w grze: {2}";
            pl["StatusEditingDesktop"] = "Edycja '{0}' ({1}) • Zastosuje się po aktywacji gry";
            pl["ProtectedDesktopMsg"] = "Profil Pulpit jest chroniony i nie można go usunąć.";
            pl["CannotDeleteLastMsg"] = "Nie można usunąć ostatniego pozostałego profilu.";

                        pl["BtnScanGames"] = "Skanuj gry automatycznie";
            pl["ScanResultMsg"] = "Skanowanie zakończone: znaleziono {0} gier/profili.";
            pl["BrowseGameTitle"] = "Wybierz plik wykonywalny (.exe)";
            pl["HkShortToggle"] = "Przełącz Master";
            pl["HkShortNext"] = "Następny profil";
            pl["HkShortGammaDec"] = "Gamma -0.02";
            pl["HkShortGammaInc"] = "Gamma +0.02";
            pl["HkShortContrastDec"] = "Kontrast -1%";
            pl["HkShortContrastInc"] = "Kontrast +1%";
            pl["HkShortBrightDec"] = "Jasność -1%";
            pl["HkShortBrightInc"] = "Jasność +1%";
            pl["BtnResetHotkeys"] = "Przywróć domyślne";
            pl["HkHint"] = "Kliknij pole, naciśnij kombinację klawiszy, a następnie zapisz.";
            Loc["PL"] = pl;

            // ================= Italian =================
            var it = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            it["AppTitle"] = "VisioNAT";
            it["AppSubtitle"] = "Ottimizzatore hardware di gamma e colore";
            it["TabMain"] = "Calibrazione";
            it["TabGames"] = "Giochi & Profili";
            it["TabHotkeys"] = "Scorciatoie";
            it["TabAbout"] = "Info & Supporto";
            it["NavControls"] = "Controlli";
            it["NavSettings"] = "Impostazioni";
            it["SecDisplay"] = "SCHERMO & MONITOR";
            it["SecAutomation"] = "AUTOMAZIONE & HUD";
            it["SecAudio"] = "CLIC AUDIO TATTILE";
            it["SecAppearance"] = "TEMA & TRASPARENZA";
            it["SecBackup"] = "BACKUP & CONFIG";
            it["SecHotkeys"] = "ELENCO SCORCIATOIE";
            it["ThemeLabel"] = "Tema:";
            it["OpacityLabel"] = "Trasparenza:";
            it["GameLabel"] = "Gioco:";
            it["PresetLabel"] = "Profilo:";
            it["GammaLabel"] = "Gamma:";
            it["BrightnessLabel"] = "Luminosità:";
            it["ContrastLabel"] = "Contrasto:";
            it["CurveModeLabel"] = "Curva di tono:";
            it["CurveLinear"] = "Lineare (Standard)";
            it["CurveSCurve"] = "Curva a S (Boost ombre)";
            it["BtnReset"] = "Reset 1.0";
            it["BtnApply"] = "Applica in tempo reale";
            it["BtnSavePreset"] = "Salva";
            it["BtnAddPreset"] = "Nuovo";
            it["BtnDeletePreset"] = "Elimina";
            it["PresetPromptTitle"] = "Nuovo Profilo";
            it["PresetPromptDesc"] = "Inserisci il nome per il nuovo profilo:";
            it["PresetDeleteConfirm"] = "Eliminare il profilo '{0}'?";
            it["CannotDeleteLastPreset"] = "Impossibile eliminare l'ultimo profilo rimanente.";
            it["BtnSharePreset"] = "Condividi";
            it["BtnImportPreset"] = "Importa";
            it["BtnExportConfig"] = "Backup...";
            it["BtnImportConfig"] = "Ripristina...";
            it["DisplayTargetLabel"] = "Monitor di destinazione:";
            it["DisplayTargetGame"] = "Solo schermo di gioco (Auto)";
            it["DisplayTargetAll"] = "Tutti i monitor";
            it["PresetCopied"] = "Codice profilo copiato negli appunti!";
            it["PresetImported"] = "Profilo importato con successo!";
            it["InvalidPresetCode"] = "Gli appunti non contengono un codice GCC valido.";
            it["BtnAddGame"] = "+ Attivo";
            it["BtnBrowseGame"] = "Sfoglia...";
            it["BtnDeleteGame"] = "";
            it["BtnSupport"] = "Supporto";
            it["AutoDetect"] = "Cambia profilo automaticamente quando il gioco è attivo";
            it["AutoRestore"] = "Ripristina colori normali sul Desktop";
            it["AllowDesktop"] = "Consenti boost sul Desktop (Disattivato di default — protegge gli occhi)";
            it["ShowOSD"] = "Mostra notifica HUD nel gioco con scorciatoie";
            it["AudioFeedback"] = "Clic audio tattile alla pressione dei tasti";
            it["AudioVolume"] = "Volume clic:";
            it["StartWithWindows"] = "Avvia ridotto a icona con Windows";
            it["StatusReady"] = "● Pronto • Gamma hardware GDI attiva";
            it["StatusGameActive"] = "Gioco attivo: {0} ({1})";
            it["StatusDesktop"] = "● Desktop • Colori normali ripristinati";
            it["StatusToggledOff"] = "● Calibrazione temporaneamente disattivata (Ctrl+F10)";
            it["HkToggle"] = "Attiva / Disattiva:";
            it["HkNext"] = "Profilo successivo:";
            it["HkGammaDec"] = "Gamma - :";
            it["HkGammaInc"] = "Gamma + :";
            it["HkContrastDec"] = "Contrasto -1% :";
            it["HkContrastInc"] = "Contrasto +1% :";
            it["HkBrightDec"] = "Luminosità -1% :";
            it["HkBrightInc"] = "Luminosità +1% :";
            it["SupportTitle"] = "Supporta VisioNAT";
            it["SupportDesc"] = "VisioNAT regola i colori SDR tramite Windows GDI. Il supporto è volontario.";
            it["ProjectSupport"] = "Sostieni il progetto";
            it["ProjectWebsite"] = "Sito";
            it["ProjectSource"] = "Codice sorgente";
            it["ProjectIssues"] = "Segnala problema";
            it["ProjectDocs"] = "Documentazione";
            it["ProjectEmail"] = "Email di contatto";
            it["ProjectUnconfigured"] = "Contatti e dati di pagamento ufficiali non configurati.";
            it["ProjectOpen"] = "Apri";
            it["ProjectCopy"] = "Copia";
            it["ProjectCopied"] = "Copiato";
            it["Copied"] = "Copiato!";
            it["Close"] = "Chiudi";
            it["TelemHotkeys"] = "Tasti rapidi";
            it["TelemToggle"] = "Attiva/Disattiva";
            it["TelemNextPreset"] = "Preset successivo";
            it["TelemEngine"] = "Motore";
            it["TelemDisplay"] = "Display";
            it["TelemAllDisplays"] = "Tutti gli schermi";
            it["TelemGameScreenAuto"] = "Schermo di gioco (Auto)";
            it["StatusMasterOff"] = "Master OFF • Calibrazione ripristinata";
            it["StatusRestorePending"] = "Ripristino in attesa di verifica";
            it["StatusEditingWillApply"] = "Modifica '{0}' ({1}) • Attivo nel gioco: {2}";
            it["StatusEditingDesktop"] = "Modifica '{0}' ({1}) • Si applicherà al focus del gioco";
            it["ProtectedDesktopMsg"] = "Il profilo Desktop è protetto e non può essere eliminato.";
            it["CannotDeleteLastMsg"] = "Impossibile eliminare l'ultimo profilo rimanente.";

                        it["BtnScanGames"] = "Scansiona giochi auto";
            it["ScanResultMsg"] = "Scansione completata: {0} giochi/profili trovati.";
            it["BrowseGameTitle"] = "Seleziona file eseguibile (.exe)";
            it["HkShortToggle"] = "On/Off Master";
            it["HkShortNext"] = "Profilo successivo";
            it["HkShortGammaDec"] = "Gamma -0.02";
            it["HkShortGammaInc"] = "Gamma +0.02";
            it["HkShortContrastDec"] = "Contrasto -1%";
            it["HkShortContrastInc"] = "Contrasto +1%";
            it["HkShortBrightDec"] = "Luminosità -1%";
            it["HkShortBrightInc"] = "Luminosità +1%";
            it["BtnResetHotkeys"] = "Ripristina predefiniti";
            it["HkHint"] = "Fai clic sul campo, premi la combinazione di tasti e salva.";
            Loc["IT"] = it;

            // ================= Chinese Simplified =================
            var zh = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            zh["AppTitle"] = "VisioNAT";
            zh["AppSubtitle"] = "通用硬件伽马与色彩增强器";
            zh["TabMain"] = "色彩校准";
            zh["TabGames"] = "游戏与配置";
            zh["TabHotkeys"] = "快捷键";
            zh["TabAbout"] = "关于与支持";
            zh["NavControls"] = "控制面板";
            zh["NavSettings"] = "系统设置";
            zh["SecDisplay"] = "显示器与屏幕";
            zh["SecAutomation"] = "自动检测与HUD";
            zh["SecAudio"] = "按键触觉音效";
            zh["SecAppearance"] = "主题风格与透明度";
            zh["SecBackup"] = "备份与配置导出";
            zh["SecHotkeys"] = "快捷键参考表";
            zh["ThemeLabel"] = "主题:";
            zh["OpacityLabel"] = "窗口透明度:";
            zh["GameLabel"] = "目标游戏:";
            zh["PresetLabel"] = "预设配置:";
            zh["GammaLabel"] = "伽马值 (Gamma):";
            zh["BrightnessLabel"] = "亮度:";
            zh["ContrastLabel"] = "对比度:";
            zh["CurveModeLabel"] = "色调曲线:";
            zh["CurveLinear"] = "线性 (标准显示)";
            zh["CurveSCurve"] = "S曲线 (暗部细节增强)";
            zh["BtnReset"] = "重置 1.0";
            zh["BtnApply"] = "实时应用";
            zh["BtnSavePreset"] = "保存预设";
            zh["BtnAddPreset"] = "新建";
            zh["BtnDeletePreset"] = "删除";
            zh["PresetPromptTitle"] = "新建预设";
            zh["PresetPromptDesc"] = "输入新预设名称:";
            zh["PresetDeleteConfirm"] = "确认删除预设 '{0}' 吗?";
            zh["CannotDeleteLastPreset"] = "无法删除最后一个剩余的预设。";
            zh["BtnSharePreset"] = "分享代码";
            zh["BtnImportPreset"] = "导入预设";
            zh["BtnExportConfig"] = "备份配置...";
            zh["BtnImportConfig"] = "恢复配置...";
            zh["DisplayTargetLabel"] = "目标显示器:";
            zh["DisplayTargetGame"] = "仅限游戏所在屏幕 (自动)";
            zh["DisplayTargetAll"] = "所有显示器";
            zh["PresetCopied"] = "预设代码已复制到剪贴板!";
            zh["PresetImported"] = "预设导入成功!";
            zh["InvalidPresetCode"] = "剪贴板中未包含有效的 GCC 预设代码。";
            zh["BtnAddGame"] = "+ 当前窗口";
            zh["BtnBrowseGame"] = "浏览文件...";
            zh["BtnDeleteGame"] = "";
            zh["BtnSupport"] = "支持";
            zh["AutoDetect"] = "游戏窗口激活时自动切换预设";
            zh["AutoRestore"] = "切回桌面或浏览器时自动恢复正常色彩";
            zh["AllowDesktop"] = "允许在桌面增强色彩 (默认关闭 — 保护眼睛)";
            zh["ShowOSD"] = "按快捷键时在游戏中显示HUD微型悬浮提示";
            zh["AudioFeedback"] = "按快捷键时播放高保真机械开关音效";
            zh["AudioVolume"] = "音效音量:";
            zh["StartWithWindows"] = "随系统启动并最小化到托盘";
            zh["StatusReady"] = "● 就绪 • 硬件GDI伽马校准生效中";
            zh["StatusGameActive"] = "游戏运行中: {0} ({1})";
            zh["StatusDesktop"] = "● 桌面状态 • 已自动恢复标准护眼色彩";
            zh["StatusToggledOff"] = "● 色彩增强已临时禁用 (Ctrl+F10)";
            zh["HkToggle"] = "启用 / 停用 (极速重置):";
            zh["HkNext"] = "循环切换下一预设:";
            zh["HkGammaDec"] = "伽马微调 -:";
            zh["HkGammaInc"] = "伽马微调 +:";
            zh["HkContrastDec"] = "对比度 -1%:";
            zh["HkContrastInc"] = "对比度 +1%:";
            zh["HkBrightDec"] = "亮度 -1%:";
            zh["HkBrightInc"] = "亮度 +1%:";
            zh["SupportTitle"] = "支持 VisioNAT 项目";
            zh["SupportDesc"] = "VisioNAT 通过 Windows GDI 调整 SDR 显示颜色。支持完全自愿。";
            zh["ProjectSupport"] = "支持项目";
            zh["ProjectWebsite"] = "网站";
            zh["ProjectSource"] = "源代码";
            zh["ProjectIssues"] = "报告问题";
            zh["ProjectDocs"] = "文档";
            zh["ProjectEmail"] = "联系邮箱";
            zh["ProjectUnconfigured"] = "官方联系方式和付款信息尚未配置。";
            zh["ProjectOpen"] = "打开";
            zh["ProjectCopy"] = "复制";
            zh["ProjectCopied"] = "已复制";
            zh["Copied"] = "已复制!";
            zh["Close"] = "关闭";
            zh["TelemHotkeys"] = "快捷键";
            zh["TelemToggle"] = "开关";
            zh["TelemNextPreset"] = "下一个预设";
            zh["TelemEngine"] = "引擎";
            zh["TelemDisplay"] = "显示器";
            zh["TelemAllDisplays"] = "所有显示器";
            zh["TelemGameScreenAuto"] = "游戏屏幕 (自动)";
            zh["StatusMasterOff"] = "主开关已关闭 • 硬件色彩已恢复";
            zh["StatusRestorePending"] = "硬件色彩恢复等待验证中";
            zh["StatusEditingWillApply"] = "正在编辑 '{0}' ({1}) • 游戏中生效: {2}";
            zh["StatusEditingDesktop"] = "正在编辑 '{0}' ({1}) • 切换到游戏窗口时生效";
            zh["ProtectedDesktopMsg"] = "桌面配置文件受保护，无法删除。";
            zh["CannotDeleteLastMsg"] = "无法删除最后一个配置文件。";

                        zh["BtnScanGames"] = "自动扫描游戏";
            zh["ScanResultMsg"] = "扫描完成：找到 {0} 个游戏/配置文件。";
            zh["BrowseGameTitle"] = "选择游戏或程序可执行文件 (.exe)";
            zh["HkShortToggle"] = "总开关切换";
            zh["HkShortNext"] = "下一个预设";
            zh["HkShortGammaDec"] = "伽马 -0.02";
            zh["HkShortGammaInc"] = "伽马 +0.02";
            zh["HkShortContrastDec"] = "对比度 -1%";
            zh["HkShortContrastInc"] = "对比度 +1%";
            zh["HkShortBrightDec"] = "亮度 -1%";
            zh["HkShortBrightInc"] = "亮度 +1%";
            zh["BtnResetHotkeys"] = "恢复默认热键";
            zh["HkHint"] = "点击输入框，按下所需快捷键组合，然后点击保存。";
            Loc["ZH"] = zh;

            // ================= Japanese =================
            var ja = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ja["AppTitle"] = "VisioNAT";
            ja["AppSubtitle"] = "ハードウェアガンマ＆カラーエンハンサー";
            ja["TabMain"] = "キャリブレーション";
            ja["TabGames"] = "ゲーム＆プロファイル";
            ja["TabHotkeys"] = "ホットキー";
            ja["TabAbout"] = "情報＆支援";
            ja["NavControls"] = "コントロール";
            ja["NavSettings"] = "設定";
            ja["SecDisplay"] = "ディスプレイ＆モニター";
            ja["SecAutomation"] = "自動検出＆HUD";
            ja["SecAudio"] = "メカニカルクリック音";
            ja["SecAppearance"] = "テーマ＆透明度";
            ja["SecBackup"] = "バックアップ＆復元";
            ja["SecHotkeys"] = "ホットキー一覧";
            ja["ThemeLabel"] = "テーマ:";
            ja["OpacityLabel"] = "ウィンドウ透明度:";
            ja["GameLabel"] = "対象ゲーム:";
            ja["PresetLabel"] = "プリセット:";
            ja["GammaLabel"] = "ガンマ (Gamma):";
            ja["BrightnessLabel"] = "輝度:";
            ja["ContrastLabel"] = "コントラスト:";
            ja["CurveModeLabel"] = "トーンカーブ:";
            ja["CurveLinear"] = "リニア (標準)";
            ja["CurveSCurve"] = "S字カーブ (暗所ブースト)";
            ja["BtnReset"] = "リセット 1.0";
            ja["BtnApply"] = "リアルタイム適用";
            ja["BtnSavePreset"] = "保存";
            ja["BtnAddPreset"] = "新規";
            ja["BtnDeletePreset"] = "削除";
            ja["PresetPromptTitle"] = "新規プリセット";
            ja["PresetPromptDesc"] = "プリセット名を入力してください:";
            ja["PresetDeleteConfirm"] = "プリセット '{0}' を削除しますか?";
            ja["CannotDeleteLastPreset"] = "最後のプリセットは削除できません。";
            ja["BtnSharePreset"] = "共有";
            ja["BtnImportPreset"] = "インポート";
            ja["BtnExportConfig"] = "バックアップ...";
            ja["BtnImportConfig"] = "復元...";
            ja["DisplayTargetLabel"] = "対象モニター:";
            ja["DisplayTargetGame"] = "ゲーム画面のみ (自動)";
            ja["DisplayTargetAll"] = "全モニター";
            ja["PresetCopied"] = "プリセットコードをクリップボードにコピーしました！";
            ja["PresetImported"] = "プリセットを正常にインポートしました！";
            ja["InvalidPresetCode"] = "クリップボードに有効なGCCコードがありません。";
            ja["BtnAddGame"] = "+ アクティブ";
            ja["BtnBrowseGame"] = "参照...";
            ja["BtnDeleteGame"] = "";
            ja["BtnSupport"] = "サポート";
            ja["AutoDetect"] = "ゲームウィンドウ検知時に自動切り替え";
            ja["AutoRestore"] = "デスクトップ切り替え時に通常カラーへ自動復元";
            ja["AllowDesktop"] = "デスクトップでの強調を許可 (デフォルト無効 — 目の保護)";
            ja["ShowOSD"] = "ホットキー操作時にゲーム内HUD通知を表示";
            ja["AudioFeedback"] = "キー操作時に高級オーディオ風のクリック音を鳴らす";
            ja["AudioVolume"] = "クリック音量:";
            ja["StartWithWindows"] = "Windows起動時に最小化で開始";
            ja["StatusReady"] = "● 準備完了 • ハードウェアGDIガンマ有効";
            ja["StatusGameActive"] = "ゲーム実行中: {0} ({1})";
            ja["StatusDesktop"] = "● デスクトップ • 標準カラー復元済み";
            ja["StatusToggledOff"] = "● キャリブレーション一時無効 (Ctrl+F10)";
            ja["HkToggle"] = "有効 / 無効切替:";
            ja["HkNext"] = "次プリセットへ順送り:";
            ja["HkGammaDec"] = "ガンマ減 -:";
            ja["HkGammaInc"] = "ガンマ増 +:";
            ja["HkContrastDec"] = "コントラスト -1%:";
            ja["HkContrastInc"] = "コントラスト +1%:";
            ja["HkBrightDec"] = "輝度 -1%:";
            ja["HkBrightInc"] = "輝度 +1%:";
            ja["SupportTitle"] = "VisioNATのサポート";
            ja["SupportDesc"] = "VisioNAT は Windows GDI で SDR の表示色を調整します。支援は任意です。";
            ja["ProjectSupport"] = "プロジェクトを支援";
            ja["ProjectWebsite"] = "ウェブサイト";
            ja["ProjectSource"] = "ソースコード";
            ja["ProjectIssues"] = "問題を報告";
            ja["ProjectDocs"] = "ドキュメント";
            ja["ProjectEmail"] = "連絡先メール";
            ja["ProjectUnconfigured"] = "公式連絡先と支援先は未設定です。";
            ja["ProjectOpen"] = "開く";
            ja["ProjectCopy"] = "コピー";
            ja["ProjectCopied"] = "コピー済み";
            ja["Copied"] = "コピー完了！";
            ja["Close"] = "閉じる";
            ja["TelemHotkeys"] = "ショートカット";
            ja["TelemToggle"] = "切替";
            ja["TelemNextPreset"] = "次のプリセット";
            ja["TelemEngine"] = "エンジン";
            ja["TelemDisplay"] = "ディスプレイ";
            ja["TelemAllDisplays"] = "全ディスプレイ";
            ja["TelemGameScreenAuto"] = "ゲーム画面 (自動)";
            ja["StatusMasterOff"] = "マスターOFF • ハードウェア調整を復元";
            ja["StatusRestorePending"] = "ハードウェア復元が未検証です";
            ja["StatusEditingWillApply"] = "編集中 '{0}' ({1}) • ゲーム内有効: {2}";
            ja["StatusEditingDesktop"] = "編集中 '{0}' ({1}) • ゲームがフォーカスされた時に適用";
            ja["ProtectedDesktopMsg"] = "デスクトッププロファイルは保護されており、削除できません。";
            ja["CannotDeleteLastMsg"] = "残っている最後のプロファイルを削除することはできません。";

                        ja["BtnScanGames"] = "ゲーム自動スキャン";
            ja["ScanResultMsg"] = "スキャン完了: {0} 個のゲーム/プロファイルが見つかりました。";
            ja["BrowseGameTitle"] = "ゲームの実行ファイル (.exe) を選択";
            ja["HkShortToggle"] = "マスタートグル";
            ja["HkShortNext"] = "次のプリセット";
            ja["HkShortGammaDec"] = "ガンマ -0.02";
            ja["HkShortGammaInc"] = "ガンマ +0.02";
            ja["HkShortContrastDec"] = "コントラスト -1%";
            ja["HkShortContrastInc"] = "コントラスト +1%";
            ja["HkShortBrightDec"] = "明るさ -1%";
            ja["HkShortBrightInc"] = "明るさ +1%";
            ja["BtnResetHotkeys"] = "デフォルトに戻す";
            ja["HkHint"] = "入力欄をクリックし、キーの組み合わせを押して保存をクリックします。";
            Loc["JA"] = ja;

            // ================= Korean =================
            var ko = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ko["AppTitle"] = "VisioNAT";
            ko["AppSubtitle"] = "하드웨어 감마 및 색상 향상기";
            ko["TabMain"] = "보정";
            ko["TabGames"] = "게임 및 프로필";
            ko["TabHotkeys"] = "단축키";
            ko["TabAbout"] = "정보 및 후원";
            ko["NavControls"] = "제어판";
            ko["NavSettings"] = "환경설정";
            ko["SecDisplay"] = "모니터 및 디스플레이";
            ko["SecAutomation"] = "자동 감지 및 HUD";
            ko["SecAudio"] = "촉각 오디오 피드백";
            ko["SecAppearance"] = "테마 및 투명도";
            ko["SecBackup"] = "백업 및 구성";
            ko["SecHotkeys"] = "단축키 안내";
            ko["ThemeLabel"] = "테마:";
            ko["OpacityLabel"] = "창 투명도:";
            ko["GameLabel"] = "대상 게임:";
            ko["PresetLabel"] = "프리셋:";
            ko["GammaLabel"] = "감마 (Gamma):";
            ko["BrightnessLabel"] = "밝기:";
            ko["ContrastLabel"] = "대비:";
            ko["CurveModeLabel"] = "톤 곡선:";
            ko["CurveLinear"] = "선형 (표준)";
            ko["CurveSCurve"] = "S-곡선 (암부 밝기 부스트)";
            ko["BtnReset"] = "초기화 1.0";
            ko["BtnApply"] = "실시간 적용";
            ko["BtnSavePreset"] = "저장";
            ko["BtnAddPreset"] = "신규";
            ko["BtnDeletePreset"] = "삭제";
            ko["PresetPromptTitle"] = "새 프리셋";
            ko["PresetPromptDesc"] = "새 프리셋 이름 입력:";
            ko["PresetDeleteConfirm"] = "프리셋 '{0}'을(를) 삭제하시겠습니까?";
            ko["CannotDeleteLastPreset"] = "마지막 남은 프리셋은 삭제할 수 없습니다.";
            ko["BtnSharePreset"] = "공유";
            ko["BtnImportPreset"] = "가져오기";
            ko["BtnExportConfig"] = "백업...";
            ko["BtnImportConfig"] = "복원...";
            ko["DisplayTargetLabel"] = "대상 모니터:";
            ko["DisplayTargetGame"] = "게임 화면만 (자동)";
            ko["DisplayTargetAll"] = "모든 모니터";
            ko["PresetCopied"] = "프리셋 코드가 클립보드에 복사되었습니다!";
            ko["PresetImported"] = "프리셋을 성공적으로 가져왔습니다!";
            ko["InvalidPresetCode"] = "클립보드에 유효한 GCC 코드가 없습니다.";
            ko["BtnAddGame"] = "+ 현재 창";
            ko["BtnBrowseGame"] = "찾아보기...";
            ko["BtnDeleteGame"] = "";
            ko["BtnSupport"] = "지원";
            ko["AutoDetect"] = "게임 실행 시 프로필 자동 전환";
            ko["AutoRestore"] = "바탕화면 전환 시 기본 색상으로 자동 복원";
            ko["AllowDesktop"] = "바탕화면에서 부스트 허용 (기본값 끔 — 눈 보호)";
            ko["ShowOSD"] = "단축키 사용 시 게임 내 오버레이(HUD) 알림 표시";
            ko["AudioFeedback"] = "단축키 조작 시 정밀 오디오 클릭음 재생";
            ko["AudioVolume"] = "클릭 음량:";
            ko["StartWithWindows"] = "Windows 시작 시 최소화 상태로 실행";
            ko["StatusReady"] = "● 준비 완료 • 하드웨어 GDI 감마 활성화됨";
            ko["StatusGameActive"] = "게임 실행 중: {0} ({1})";
            ko["StatusDesktop"] = "● 바탕화면 상태 • 기본 눈 보호 색상 복원됨";
            ko["StatusToggledOff"] = "● 보정 일시 중단됨 (Ctrl+F10)";
            ko["HkToggle"] = "켜기 / 끄기 (빠른 초기화):";
            ko["HkNext"] = "다음 프리셋 순환:";
            ko["HkGammaDec"] = "감마 감소 -:";
            ko["HkGammaInc"] = "감마 증가 +:";
            ko["HkContrastDec"] = "대비 -1%:";
            ko["HkContrastInc"] = "대비 +1%:";
            ko["HkBrightDec"] = "밝기 -1%:";
            ko["HkBrightInc"] = "밝기 +1%:";
            ko["SupportTitle"] = "VisioNAT 프로젝트 후원";
            ko["SupportDesc"] = "VisioNAT는 Windows GDI로 SDR 화면 색상을 조정합니다. 후원은 자발적입니다.";
            ko["ProjectSupport"] = "프로젝트 지원";
            ko["ProjectWebsite"] = "웹사이트";
            ko["ProjectSource"] = "소스 코드";
            ko["ProjectIssues"] = "문제 신고";
            ko["ProjectDocs"] = "문서";
            ko["ProjectEmail"] = "연락 이메일";
            ko["ProjectUnconfigured"] = "공식 연락처와 결제 정보가 설정되지 않았습니다.";
            ko["ProjectOpen"] = "열기";
            ko["ProjectCopy"] = "복사";
            ko["ProjectCopied"] = "복사됨";
            ko["Copied"] = "복사됨!";
            ko["Close"] = "닫기";
            ko["TelemHotkeys"] = "단축키";
            ko["TelemToggle"] = "전환";
            ko["TelemNextPreset"] = "다음 프리셋";
            ko["TelemEngine"] = "엔진";
            ko["TelemDisplay"] = "디스플레이";
            ko["TelemAllDisplays"] = "모든 디스플레이";
            ko["TelemGameScreenAuto"] = "게임 화면 (자동)";
            ko["StatusMasterOff"] = "마스터 OFF • 하드웨어 보정 복원됨";
            ko["StatusRestorePending"] = "하드웨어 복원 검증 대기 중";
            ko["StatusEditingWillApply"] = "편집 중 '{0}' ({1}) • 게임 내 활성: {2}";
            ko["StatusEditingDesktop"] = "편집 중 '{0}' ({1}) • 게임 창 활성화 시 적용";
            ko["ProtectedDesktopMsg"] = "바탕화면 프로필은 보호되어 있어 삭제할 수 없습니다.";
            ko["CannotDeleteLastMsg"] = "마지막 남은 프로필은 삭제할 수 없습니다.";

                        ko["BtnScanGames"] = "게임 자동 검색";
            ko["ScanResultMsg"] = "검색 완료: {0}개의 게임/프로필을 찾았습니다.";
            ko["BrowseGameTitle"] = "게임 실행 파일 (.exe) 선택";
            ko["HkShortToggle"] = "마스터 토글";
            ko["HkShortNext"] = "다음 프리셋";
            ko["HkShortGammaDec"] = "감마 -0.02";
            ko["HkShortGammaInc"] = "감마 +0.02";
            ko["HkShortContrastDec"] = "명암 -1%";
            ko["HkShortContrastInc"] = "명암 +1%";
            ko["HkShortBrightDec"] = "밝기 -1%";
            ko["HkShortBrightInc"] = "밝기 +1%";
            ko["BtnResetHotkeys"] = "기본값 복원";
            ko["HkHint"] = "입력 필드를 클릭하고 원하는 단축키를 누른 후 저장을 클릭하세요.";
            Loc["KO"] = ko;

            AddParityKeys();
            Loc["EN"]["UpdateTitle"] = "UPDATES";
            Loc["EN"]["UpdateAuto"] = "Automatically check for updates";
            Loc["EN"]["UpdateCheck"] = "Check now";
            Loc["EN"]["UpdateDownload"] = "Get update";
            Loc["EN"]["UpdateIdle"] = "Optional check at startup and daily while running.";
            Loc["EN"]["UpdateBusy"] = "Checking for updates…";
            Loc["EN"]["UpdateNew"] = "New version {0} is available. Open downloads to update.";
            Loc["EN"]["UpdateCurrent"] = "No newer stable release found.";
            Loc["EN"]["UpdateFailed"] = "Check failed. Try again later.";
            Loc["EN"]["UpdateUnavailable"] = "Update service is not available yet.";
            Loc["EN"]["UpdateSaveFailed"] = "Could not save preference; automatic checks off for this session.";
            Loc["EN"]["UpdateLinkError"] = "Could not open link.";
            Loc["RU"]["UpdateTitle"] = "ОБНОВЛЕНИЯ";
            Loc["RU"]["UpdateAuto"] = "Автоматически проверять обновления";
            Loc["RU"]["UpdateCheck"] = "Проверить сейчас";
            Loc["RU"]["UpdateDownload"] = "Скачать обновление";
            Loc["RU"]["UpdateIdle"] = "Проверка при запуске и раз в сутки, если включена.";
            Loc["RU"]["UpdateBusy"] = "Проверяем обновления…";
            Loc["RU"]["UpdateNew"] = "Доступна версия {0}. Откройте страницу скачивания.";
            Loc["RU"]["UpdateCurrent"] = "Более новых стабильных версий нет.";
            Loc["RU"]["UpdateFailed"] = "Не удалось проверить. Повторите позже.";
            Loc["RU"]["UpdateUnavailable"] = "Сервис обновлений пока недоступен.";
            Loc["RU"]["UpdateSaveFailed"] = "Не удалось сохранить настройку; автопроверка отключена до перезапуска.";
            Loc["RU"]["UpdateLinkError"] = "Не удалось открыть ссылку.";
            Loc["UA"]["UpdateTitle"] = "ОНОВЛЕННЯ";
            Loc["UA"]["UpdateAuto"] = "Автоматично перевіряти оновлення";
            Loc["UA"]["UpdateCheck"] = "Перевірити зараз";
            Loc["UA"]["UpdateDownload"] = "Завантажити оновлення";
            Loc["UA"]["UpdateIdle"] = "Перевірка під час запуску та щодня, якщо увімкнено.";
            Loc["UA"]["UpdateBusy"] = "Перевіряємо оновлення…";
            Loc["UA"]["UpdateNew"] = "Доступна версія {0}. Відкрийте сторінку завантаження.";
            Loc["UA"]["UpdateCurrent"] = "Новіших стабільних версій немає.";
            Loc["UA"]["UpdateFailed"] = "Не вдалося перевірити. Спробуйте пізніше.";
            Loc["UA"]["UpdateUnavailable"] = "Сервіс оновлень поки недоступний.";
            Loc["UA"]["UpdateSaveFailed"] = "Не вдалося зберегти налаштування; автоперевірка вимкнена до перезапуску.";
            Loc["UA"]["UpdateLinkError"] = "Не вдалося відкрити посилання.";
            Loc["DE"]["UpdateTitle"] = "UPDATES";
            Loc["DE"]["UpdateAuto"] = "Automatisch nach Updates suchen";
            Loc["DE"]["UpdateCheck"] = "Jetzt prüfen";
            Loc["DE"]["UpdateDownload"] = "Update herunterladen";
            Loc["DE"]["UpdateIdle"] = "Optional beim Start und täglich während der Laufzeit.";
            Loc["DE"]["UpdateBusy"] = "Suche nach Updates…";
            Loc["DE"]["UpdateNew"] = "Version {0} verfügbar. Öffnen Sie die Downloads.";
            Loc["DE"]["UpdateCurrent"] = "Keine neuere stabile Version gefunden.";
            Loc["DE"]["UpdateFailed"] = "Prüfung fehlgeschlagen. Später erneut versuchen.";
            Loc["DE"]["UpdateUnavailable"] = "Update-Dienst noch nicht verfügbar.";
            Loc["DE"]["UpdateSaveFailed"] = "Einstellung nicht gespeichert; automatische Prüfung bis Neustart aus.";
            Loc["DE"]["UpdateLinkError"] = "Link konnte nicht geöffnet werden.";
            Loc["FR"]["UpdateTitle"] = "MISES À JOUR";
            Loc["FR"]["UpdateAuto"] = "Rechercher automatiquement les mises à jour";
            Loc["FR"]["UpdateCheck"] = "Vérifier maintenant";
            Loc["FR"]["UpdateDownload"] = "Télécharger";
            Loc["FR"]["UpdateIdle"] = "Au démarrage puis chaque jour, si activé.";
            Loc["FR"]["UpdateBusy"] = "Recherche de mises à jour…";
            Loc["FR"]["UpdateNew"] = "Version {0} disponible. Ouvrez les téléchargements.";
            Loc["FR"]["UpdateCurrent"] = "Aucune version stable plus récente.";
            Loc["FR"]["UpdateFailed"] = "Échec de la vérification. Réessayez plus tard.";
            Loc["FR"]["UpdateUnavailable"] = "Service de mise à jour indisponible.";
            Loc["FR"]["UpdateSaveFailed"] = "Préférence non enregistrée ; vérification auto désactivée pour cette session.";
            Loc["FR"]["UpdateLinkError"] = "Impossible d’ouvrir le lien.";
            Loc["ES"]["UpdateTitle"] = "ACTUALIZACIONES";
            Loc["ES"]["UpdateAuto"] = "Buscar actualizaciones automáticamente";
            Loc["ES"]["UpdateCheck"] = "Buscar ahora";
            Loc["ES"]["UpdateDownload"] = "Descargar";
            Loc["ES"]["UpdateIdle"] = "Al iniciar y cada día, si está activado.";
            Loc["ES"]["UpdateBusy"] = "Buscando actualizaciones…";
            Loc["ES"]["UpdateNew"] = "Versión {0} disponible. Abra las descargas.";
            Loc["ES"]["UpdateCurrent"] = "No hay una versión estable más reciente.";
            Loc["ES"]["UpdateFailed"] = "Error de búsqueda. Inténtelo más tarde.";
            Loc["ES"]["UpdateUnavailable"] = "Servicio de actualizaciones no disponible.";
            Loc["ES"]["UpdateSaveFailed"] = "No se guardó la preferencia; búsqueda automática desactivada en esta sesión.";
            Loc["ES"]["UpdateLinkError"] = "No se pudo abrir el enlace.";
            Loc["PT"]["UpdateTitle"] = "ATUALIZAÇÕES";
            Loc["PT"]["UpdateAuto"] = "Verificar atualizações automaticamente";
            Loc["PT"]["UpdateCheck"] = "Verificar agora";
            Loc["PT"]["UpdateDownload"] = "Transferir";
            Loc["PT"]["UpdateIdle"] = "Ao iniciar e diariamente, se ativado.";
            Loc["PT"]["UpdateBusy"] = "A verificar atualizações…";
            Loc["PT"]["UpdateNew"] = "Versão {0} disponível. Abra os downloads.";
            Loc["PT"]["UpdateCurrent"] = "Não há versão estável mais recente.";
            Loc["PT"]["UpdateFailed"] = "Falha na verificação. Tente mais tarde.";
            Loc["PT"]["UpdateUnavailable"] = "Serviço de atualizações indisponível.";
            Loc["PT"]["UpdateSaveFailed"] = "Preferência não guardada; verificação automática desativada nesta sessão.";
            Loc["PT"]["UpdateLinkError"] = "Não foi possível abrir o link.";
            Loc["PL"]["UpdateTitle"] = "AKTUALIZACJE";
            Loc["PL"]["UpdateAuto"] = "Automatycznie sprawdzaj aktualizacje";
            Loc["PL"]["UpdateCheck"] = "Sprawdź teraz";
            Loc["PL"]["UpdateDownload"] = "Pobierz aktualizację";
            Loc["PL"]["UpdateIdle"] = "Przy uruchomieniu i raz dziennie, jeśli włączono.";
            Loc["PL"]["UpdateBusy"] = "Sprawdzanie aktualizacji…";
            Loc["PL"]["UpdateNew"] = "Dostępna wersja {0}. Otwórz stronę pobierania.";
            Loc["PL"]["UpdateCurrent"] = "Brak nowszej stabilnej wersji.";
            Loc["PL"]["UpdateFailed"] = "Sprawdzanie nieudane. Spróbuj później.";
            Loc["PL"]["UpdateUnavailable"] = "Usługa aktualizacji niedostępna.";
            Loc["PL"]["UpdateSaveFailed"] = "Nie zapisano preferencji; autosprawdzanie wyłączone do restartu.";
            Loc["PL"]["UpdateLinkError"] = "Nie można otworzyć linku.";
            Loc["IT"]["UpdateTitle"] = "AGGIORNAMENTI";
            Loc["IT"]["UpdateAuto"] = "Controlla aggiornamenti automaticamente";
            Loc["IT"]["UpdateCheck"] = "Controlla ora";
            Loc["IT"]["UpdateDownload"] = "Scarica aggiornamento";
            Loc["IT"]["UpdateIdle"] = "All’avvio e ogni giorno, se attivo.";
            Loc["IT"]["UpdateBusy"] = "Ricerca aggiornamenti…";
            Loc["IT"]["UpdateNew"] = "Versione {0} disponibile. Apri i download.";
            Loc["IT"]["UpdateCurrent"] = "Nessuna versione stabile più recente.";
            Loc["IT"]["UpdateFailed"] = "Verifica non riuscita. Riprova più tardi.";
            Loc["IT"]["UpdateUnavailable"] = "Servizio aggiornamenti non disponibile.";
            Loc["IT"]["UpdateSaveFailed"] = "Preferenza non salvata; controllo automatico disattivato in questa sessione.";
            Loc["IT"]["UpdateLinkError"] = "Impossibile aprire il link.";
            Loc["ZH"]["UpdateTitle"] = "更新";
            Loc["ZH"]["UpdateAuto"] = "自动检查更新";
            Loc["ZH"]["UpdateCheck"] = "立即检查";
            Loc["ZH"]["UpdateDownload"] = "获取更新";
            Loc["ZH"]["UpdateIdle"] = "启用后在启动时及运行期间每天检查。";
            Loc["ZH"]["UpdateBusy"] = "正在检查更新…";
            Loc["ZH"]["UpdateNew"] = "版本 {0} 已可用。请打开下载页面。";
            Loc["ZH"]["UpdateCurrent"] = "没有更新的稳定版本。";
            Loc["ZH"]["UpdateFailed"] = "检查失败，请稍后重试。";
            Loc["ZH"]["UpdateUnavailable"] = "更新服务尚不可用。";
            Loc["ZH"]["UpdateSaveFailed"] = "无法保存设置；本次运行已关闭自动检查。";
            Loc["ZH"]["UpdateLinkError"] = "无法打开链接。";
            Loc["JA"]["UpdateTitle"] = "更新";
            Loc["JA"]["UpdateAuto"] = "更新を自動確認する";
            Loc["JA"]["UpdateCheck"] = "今すぐ確認";
            Loc["JA"]["UpdateDownload"] = "更新を入手";
            Loc["JA"]["UpdateIdle"] = "有効時は起動時と実行中に毎日確認します。";
            Loc["JA"]["UpdateBusy"] = "更新を確認中…";
            Loc["JA"]["UpdateNew"] = "バージョン {0} が利用できます。ダウンロードページを開いてください。";
            Loc["JA"]["UpdateCurrent"] = "新しい安定版はありません。";
            Loc["JA"]["UpdateFailed"] = "確認に失敗しました。後で再試行してください。";
            Loc["JA"]["UpdateUnavailable"] = "更新サービスはまだ利用できません。";
            Loc["JA"]["UpdateSaveFailed"] = "設定を保存できず、今回の起動中は自動確認を無効にしました。";
            Loc["JA"]["UpdateLinkError"] = "リンクを開けませんでした。";
            Loc["KO"]["UpdateTitle"] = "업데이트";
            Loc["KO"]["UpdateAuto"] = "자동 업데이트 확인";
            Loc["KO"]["UpdateCheck"] = "지금 확인";
            Loc["KO"]["UpdateDownload"] = "업데이트 받기";
            Loc["KO"]["UpdateIdle"] = "사용 설정 시 시작할 때와 실행 중 매일 확인합니다.";
            Loc["KO"]["UpdateBusy"] = "업데이트 확인 중…";
            Loc["KO"]["UpdateNew"] = "버전 {0}을 사용할 수 있습니다. 다운로드 페이지를 여세요.";
            Loc["KO"]["UpdateCurrent"] = "더 새로운 안정 버전이 없습니다.";
            Loc["KO"]["UpdateFailed"] = "확인 실패. 나중에 다시 시도하세요.";
            Loc["KO"]["UpdateUnavailable"] = "업데이트 서비스가 아직 제공되지 않습니다.";
            Loc["KO"]["UpdateSaveFailed"] = "설정 저장 실패. 이번 실행에서는 자동 확인을 끕니다.";
            Loc["KO"]["UpdateLinkError"] = "링크를 열 수 없습니다.";
        }

        public static Dictionary<string, Dictionary<string, string>> AllDictionaries { get { return Loc; } }

        private static void AddParityKeys()
        {
            // EN
            var en = Loc["EN"];
            en["SecPresets"] = "COLOR PRESETS";
            en["SecHardwareTuning"] = "HARDWARE COLOR TUNING";
            en["SecSystemStatus"] = "SYSTEM STATUS & QUICK HOTKEYS";
            en["SecLutCurve"] = "HARDWARE LUT CURVE";
            en["ToneCurve"] = "Tone Curve:";
            en["Target"] = "Target:";
            en["MasterOn"] = "● MASTER: ON";
            en["MasterOff"] = "○ MASTER: OFF";
            en["CurveLinearShort"] = "Linear (Normal)";
            en["CurveSCurveShort"] = "S-Curve (Boost)";
            en["DesktopProfileName"] = "Desktop / Work";
            en["ZoneShadows"] = "Shadows";
            en["ZoneMids"] = "Mids";
            en["ZoneHighs"] = "Highs";
            en["TrayOpen"] = "⚡ Open VisioNAT";
            en["TrayRestore"] = "Restore Hardware Calibration";
            en["TrayExit"] = "Exit";
            en["ExitRestoreWarning"] = "Hardware color calibration could not be verified for all displays. Exit anyway?";
            en["TrayGame"] = "Game: {0}";
            en["TrayWillApply"] = "(Applies when game is focused)";

            // RU
            var ru = Loc["RU"];
            ru["SecPresets"] = "ПРЕСЕТЫ ЦВЕТА";
            ru["SecHardwareTuning"] = "АППАРАТНАЯ НАСТРОЙКА ЦВЕТА";
            ru["SecSystemStatus"] = "СТАТУС СИСТЕМЫ И ГОРЯЧИЕ КЛАВИШИ";
            ru["SecLutCurve"] = "МОНИТОР АППАРАТНОЙ LUT КРИВОЙ";
            ru["ToneCurve"] = "Тональная кривая:";
            ru["Target"] = "Цель:";
            ru["MasterOn"] = "● МАСТЕР: ВКЛ";
            ru["MasterOff"] = "○ МАСТЕР: ВЫКЛ";
            ru["CurveLinearShort"] = "Линейная (Норма)";
            ru["CurveSCurveShort"] = "S-Кривая (Буст)";
            ru["DesktopProfileName"] = "Рабочий стол";
            ru["ZoneShadows"] = "Тени";
            ru["ZoneMids"] = "Средние";
            ru["ZoneHighs"] = "Света";
            ru["TrayOpen"] = "⚡ Открыть VisioNAT";
            ru["TrayRestore"] = "Восстановить калибровку дисплея";
            ru["TrayExit"] = "Выход";
            ru["ExitRestoreWarning"] = "Не удалось подтвердить восстановление калибровки экрана. Все равно выйти?";
            ru["TrayGame"] = "Игра: {0}";
            ru["TrayWillApply"] = "(Будет применено при переходе в игру)";

            // UA
            var ua = Loc["UA"];
            ua["SecPresets"] = "ПРЕСЕТИ КОЛЬОРУ";
            ua["SecHardwareTuning"] = "АПАРАТНЕ НАЛАШТУВАННЯ КОЛЬОРУ";
            ua["SecSystemStatus"] = "СТАТУС СИСТЕМИ ТА ГАРЯЧІ КЛАВІШІ";
            ua["SecLutCurve"] = "МОНІТОР АПАРАТНОЇ КРИВОЇ LUT";
            ua["ToneCurve"] = "Тональна крива:";
            ua["Target"] = "Ціль:";
            ua["MasterOn"] = "● МАЙСТЕР: УВІМК";
            ua["MasterOff"] = "○ МАЙСТЕР: ВИМК";
            ua["CurveLinearShort"] = "Лінійна (Норма)";
            ua["CurveSCurveShort"] = "S-Крива (Буст)";
            ua["DesktopProfileName"] = "Робочий стіл";
            ua["ZoneShadows"] = "Тіні";
            ua["ZoneMids"] = "Середні";
            ua["ZoneHighs"] = "Світло";
            ua["TrayOpen"] = "⚡ Відкрити VisioNAT";
            ua["TrayRestore"] = "Відновити калібрування дисплея";
            ua["TrayExit"] = "Вихід";
            ua["ExitRestoreWarning"] = "Не вдалося підтвердити відновлення калібрування екрана. Все одно вийти?";
            ua["TrayGame"] = "Гра: {0}";
            ua["TrayWillApply"] = "(Буде застосовано під час переходу в гру)";

            // DE
            var de = Loc["DE"];
            de["SecPresets"] = "FARB-VOREINSTELLUNGEN";
            de["SecHardwareTuning"] = "HARDWARE-FARBANPASSUNG";
            de["SecSystemStatus"] = "SYSTEMSTATUS & SCHNELLTASTEN";
            de["SecLutCurve"] = "HARDWARE-LUT-MONITOR";
            de["ToneCurve"] = "Tonwertkurve:";
            de["Target"] = "Ziel:";
            de["MasterOn"] = "● MASTER: EIN";
            de["MasterOff"] = "○ MASTER: AUS";
            de["CurveLinearShort"] = "Linear (Normal)";
            de["CurveSCurveShort"] = "S-Kurve (Boost)";
            de["DesktopProfileName"] = "Desktop / Arbeit";
            de["ZoneShadows"] = "Tiefen";
            de["ZoneMids"] = "Mitten";
            de["ZoneHighs"] = "Lichter";
            de["TrayOpen"] = "⚡ VisioNAT öffnen";
            de["TrayRestore"] = "Hardware-Kalibrierung wiederherstellen";
            de["TrayExit"] = "Beenden";
            de["ExitRestoreWarning"] = "Hardware-Farbkalibrierung konnte nicht bestätigt werden. Trotzdem beenden?";
            de["TrayGame"] = "Spiel: {0}";
            de["TrayWillApply"] = "(Wird bei Spielfokus angewendet)";

            // FR
            var fr = Loc["FR"];
            fr["SecPresets"] = "PRÉRÉGLAGES DE COULEUR";
            fr["SecHardwareTuning"] = "RÉGLAGE DE COULEUR MATÉRIEL";
            fr["SecSystemStatus"] = "ÉTAT DU SYSTÈME & RACCOURCIS";
            fr["SecLutCurve"] = "MONITEUR DE COURBE LUT MATÉRIEL";
            fr["ToneCurve"] = "Courbe tonale :";
            fr["Target"] = "Cible :";
            fr["MasterOn"] = "● GÉNÉRAL : ACTIVÉ";
            fr["MasterOff"] = "○ GÉNÉRAL : DÉSACTIVÉ";
            fr["CurveLinearShort"] = "Linéaire (Normale)";
            fr["CurveSCurveShort"] = "Courbe S (Boost)";
            fr["DesktopProfileName"] = "Bureau / Travail";
            fr["ZoneShadows"] = "Ombres";
            fr["ZoneMids"] = "Moyens";
            fr["ZoneHighs"] = "Hautes lumières";
            fr["TrayOpen"] = "⚡ Ouvrir VisioNAT";
            fr["TrayRestore"] = "Restaurer l'étalonnage matériel";
            fr["TrayExit"] = "Quitter";
            fr["ExitRestoreWarning"] = "Impossible de vérifier la restauration de l'étalonnage. Quitter quand même ?";
            fr["TrayGame"] = "Jeu : {0}";
            fr["TrayWillApply"] = "(S'applique lorsque le jeu est au premier plan)";

            // ES
            var es = Loc["ES"];
            es["SecPresets"] = "PREAJUSTES DE COLOR";
            es["SecHardwareTuning"] = "AJUSTE DE COLOR POR HARDWARE";
            es["SecSystemStatus"] = "ESTADO DEL SISTEMA Y ATAJOS";
            es["SecLutCurve"] = "MONITOR DE CURVA LUT HARDWARE";
            es["ToneCurve"] = "Curva tonal:";
            es["Target"] = "Objetivo:";
            es["MasterOn"] = "● PRINCIPAL: ACT";
            es["MasterOff"] = "○ PRINCIPAL: DESACT";
            es["CurveLinearShort"] = "Lineal (Normal)";
            es["CurveSCurveShort"] = "Curva S (Boost)";
            es["DesktopProfileName"] = "Escritorio / Trabajo";
            es["ZoneShadows"] = "Sombras";
            es["ZoneMids"] = "Medios";
            es["ZoneHighs"] = "Luces";
            es["TrayOpen"] = "⚡ Abrir VisioNAT";
            es["TrayRestore"] = "Restaurar calibración de hardware";
            es["TrayExit"] = "Salir";
            es["ExitRestoreWarning"] = "No se pudo verificar la restauración del color. ¿Salir de todos modos?";
            es["TrayGame"] = "Juego: {0}";
            es["TrayWillApply"] = "(Se aplicará al enfocar el juego)";

            // PT
            var pt = Loc["PT"];
            pt["SecPresets"] = "PREDEFINIÇÕES DE COR";
            pt["SecHardwareTuning"] = "AJUSTE DE COR POR HARDWARE";
            pt["SecSystemStatus"] = "ESTADO DO SISTEMA E ATALHOS";
            pt["SecLutCurve"] = "MONITOR DE CURVA LUT HARDWARE";
            pt["ToneCurve"] = "Curva tonal:";
            pt["Target"] = "Alvo:";
            pt["MasterOn"] = "● PRINCIPAL: LIGADO";
            pt["MasterOff"] = "○ PRINCIPAL: DESLIGADO";
            pt["CurveLinearShort"] = "Linear (Normal)";
            pt["CurveSCurveShort"] = "Curva S (Boost)";
            pt["DesktopProfileName"] = "Área de Trabalho";
            pt["ZoneShadows"] = "Sombras";
            pt["ZoneMids"] = "Médios";
            pt["ZoneHighs"] = "Altas luzes";
            pt["TrayOpen"] = "⚡ Abrir VisioNAT";
            pt["TrayRestore"] = "Restaurar calibração de hardware";
            pt["TrayExit"] = "Sair";
            pt["ExitRestoreWarning"] = "Não foi possível verificar a restauração da calibração. Sair mesmo assim?";
            pt["TrayGame"] = "Jogo: {0}";
            pt["TrayWillApply"] = "(Será aplicado ao focar no jogo)";

            // PL
            var pl = Loc["PL"];
            pl["SecPresets"] = "PROFILE KOLORÓW";
            pl["SecHardwareTuning"] = "SPRZĘTOWA REGULACJA KOLORÓW";
            pl["SecSystemStatus"] = "STAN SYSTEMU I SKRÓTY";
            pl["SecLutCurve"] = "MONITOR KRZYWEJ SPRZĘTOWEJ LUT";
            pl["ToneCurve"] = "Krzywa tonów:";
            pl["Target"] = "Cel:";
            pl["MasterOn"] = "● GŁÓWNY: WŁ";
            pl["MasterOff"] = "○ GŁÓWNY: WYŁ";
            pl["CurveLinearShort"] = "Liniowa (Normalna)";
            pl["CurveSCurveShort"] = "Krzywa S (Boost)";
            pl["DesktopProfileName"] = "Pulpit / Praca";
            pl["ZoneShadows"] = "Cienie";
            pl["ZoneMids"] = "Średnie";
            pl["ZoneHighs"] = "Światła";
            pl["TrayOpen"] = "⚡ Otwórz VisioNAT";
            pl["TrayRestore"] = "Przywróć kalibrację sprzętową";
            pl["TrayExit"] = "Zakończ";
            pl["ExitRestoreWarning"] = "Nie udało się potwierdzić przywrócenia kalibracji. Wyjść mimo to?";
            pl["TrayGame"] = "Gra: {0}";
            pl["TrayWillApply"] = "(Zostanie zastosowane po powrocie do gry)";

            // IT
            var it = Loc["IT"];
            it["SecPresets"] = "PREIMPOSTAZIONI COLORE";
            it["SecHardwareTuning"] = "REGOLAZIONE COLORE HARDWARE";
            it["SecSystemStatus"] = "STATO DEL SISTEMA E SCORCIATOIE";
            it["SecLutCurve"] = "MONITOR CURVA LUT HARDWARE";
            it["ToneCurve"] = "Curva tonale:";
            it["Target"] = "Obiettivo:";
            it["MasterOn"] = "● PRINCIPALE: ON";
            it["MasterOff"] = "○ PRINCIPALE: OFF";
            it["CurveLinearShort"] = "Lineare (Normale)";
            it["CurveSCurveShort"] = "Curva S (Boost)";
            it["DesktopProfileName"] = "Desktop / Lavoro";
            it["ZoneShadows"] = "Ombre";
            it["ZoneMids"] = "Mezzitoni";
            it["ZoneHighs"] = "Alte luci";
            it["TrayOpen"] = "⚡ Apri VisioNAT";
            it["TrayRestore"] = "Ripristina calibrazione hardware";
            it["TrayExit"] = "Esci";
            it["ExitRestoreWarning"] = "Impossibile verificare il ripristino della calibrazione. Uscire comunque?";
            it["TrayGame"] = "Gioco: {0}";
            it["TrayWillApply"] = "(Verrà applicato al ritorno in gioco)";

            // ZH
            var zh = Loc["ZH"];
            zh["SecPresets"] = "色彩预设";
            zh["SecHardwareTuning"] = "硬件色彩调校";
            zh["SecSystemStatus"] = "系统状态与快捷键";
            zh["SecLutCurve"] = "硬件LUT曲线监视器";
            zh["ToneCurve"] = "色调曲线：";
            zh["Target"] = "目标：";
            zh["MasterOn"] = "● 总开关：开";
            zh["MasterOff"] = "○ 总开关：关";
            zh["CurveLinearShort"] = "线性 (常规)";
            zh["CurveSCurveShort"] = "S型曲线 (增强)";
            zh["DesktopProfileName"] = "桌面 / 办公";
            zh["ZoneShadows"] = "阴影";
            zh["ZoneMids"] = "中间调";
            zh["ZoneHighs"] = "高光";
            zh["TrayOpen"] = "⚡ 打开 VisioNAT";
            zh["TrayRestore"] = "恢复硬件校准";
            zh["TrayExit"] = "退出";
            zh["ExitRestoreWarning"] = "无法验证显示器硬件校准恢复。仍要退出吗？";
            zh["TrayGame"] = "游戏：{0}";
            zh["TrayWillApply"] = "(切换回游戏时生效)";

            // JA
            var ja = Loc["JA"];
            ja["SecPresets"] = "カラープリセット";
            ja["SecHardwareTuning"] = "ハードウェア色調調整";
            ja["SecSystemStatus"] = "システム状態とクイックホットキー";
            ja["SecLutCurve"] = "ハードウェアLUTカーブモニター";
            ja["ToneCurve"] = "トーンカーブ：";
            ja["Target"] = "対象：";
            ja["MasterOn"] = "● マスター：オン";
            ja["MasterOff"] = "○ マスター：オフ";
            ja["CurveLinearShort"] = "リニア (標準)";
            ja["CurveSCurveShort"] = "Sカーブ (ブースト)";
            ja["DesktopProfileName"] = "デスクトップ / 作業";
            ja["ZoneShadows"] = "シャドウ";
            ja["ZoneMids"] = "中間域";
            ja["ZoneHighs"] = "ハイライト";
            ja["TrayOpen"] = "⚡ VisioNAT を開く";
            ja["TrayRestore"] = "ハードウェアキャリブレーション復元";
            ja["TrayExit"] = "終了";
            ja["ExitRestoreWarning"] = "ハードウェアキャリブレーションの復元を確認できませんでした。終了しますか？";
            ja["TrayGame"] = "ゲーム：{0}";
            ja["TrayWillApply"] = "(ゲームフォーカス時に適用)";

            // KO
            var ko = Loc["KO"];
            ko["SecPresets"] = "색상 사전 설정";
            ko["SecHardwareTuning"] = "하드웨어 색상 보정";
            ko["SecSystemStatus"] = "시스템 상태 및 단축키";
            ko["SecLutCurve"] = "하드웨어 LUT 곡선 모니터";
            ko["ToneCurve"] = "톤 커브:";
            ko["Target"] = "대상:";
            ko["MasterOn"] = "● 마스터: 켜짐";
            ko["MasterOff"] = "○ 마스터: 꺼짐";
            ko["CurveLinearShort"] = "선형 (일반)";
            ko["CurveSCurveShort"] = "S-커브 (부스트)";
            ko["DesktopProfileName"] = "데스크톱 / 작업";
            ko["ZoneShadows"] = "어두운 영역";
            ko["ZoneMids"] = "중간 영역";
            ko["ZoneHighs"] = "밝은 영역";
            ko["TrayOpen"] = "⚡ VisioNAT 열기";
            ko["TrayRestore"] = "하드웨어 보정 복원";
            ko["TrayExit"] = "종료";
            ko["ExitRestoreWarning"] = "하드웨어 색상 보정 복원을 확인할 수 없습니다. 그래도 종료하시겠습니까?";
            ko["TrayGame"] = "게임: {0}";
            ko["TrayWillApply"] = "(게임 실행 시 적용됨)";

            // v2.2 advanced preset editor: all twelve locales share the same keys.
            Loc["EN"]["AdvancedPreset"] = "Advanced";
            Loc["EN"]["ShadowBoost"] = "Dark Boost";
            Loc["EN"]["ShadowRange"] = "Shadow range";
            Loc["EN"]["WarmthRelative"] = "Relative warmth (K)";
            Loc["EN"]["SmoothTransition"] = "Smooth apply (ms)";
            Loc["EN"]["PreserveCalibration"] = "Preserve monitor calibration";
            Loc["EN"]["AdvancedPreviewNote"] = "Software preview only; actual colors depend on the display. 6500 K = neutral; 0 ms = off.";
            Loc["EN"]["PreviewOriginal"] = "Original";
            Loc["EN"]["PreviewCorrected"] = "Corrected";
            Loc["EN"]["AdvancedReset"] = "Reset advanced";
            Loc["EN"]["AdvancedSave"] = "Save";
            Loc["EN"]["AdvancedChanged"] = "Preset changed while editing. Reopen the dialog.";
            Loc["RU"]["AdvancedPreset"] = "Дополнительно";
            Loc["RU"]["ShadowBoost"] = "Осветление теней";
            Loc["RU"]["ShadowRange"] = "Диапазон теней";
            Loc["RU"]["WarmthRelative"] = "Относительная теплота (К)";
            Loc["RU"]["SmoothTransition"] = "Плавный переход (мс)";
            Loc["RU"]["PreserveCalibration"] = "Сохранять калибровку монитора";
            Loc["RU"]["AdvancedPreviewNote"] = "Программный предпросмотр; реальные цвета зависят от дисплея. 6500 К — нейтрально; 0 мс — выкл.";
            Loc["RU"]["PreviewOriginal"] = "Исходное";
            Loc["RU"]["PreviewCorrected"] = "Коррекция";
            Loc["RU"]["AdvancedReset"] = "Сбросить доп. параметры";
            Loc["RU"]["AdvancedSave"] = "Сохранить";
            Loc["RU"]["AdvancedChanged"] = "Пресет изменился во время редактирования. Откройте окно заново.";
            Loc["UA"]["AdvancedPreset"] = "Додатково";
            Loc["UA"]["ShadowBoost"] = "Освітлення тіней";
            Loc["UA"]["ShadowRange"] = "Діапазон тіней";
            Loc["UA"]["WarmthRelative"] = "Відносна теплота (К)";
            Loc["UA"]["SmoothTransition"] = "Плавний перехід (мс)";
            Loc["UA"]["PreserveCalibration"] = "Зберігати калібрування монітора";
            Loc["UA"]["AdvancedPreviewNote"] = "Програмний перегляд; реальні кольори залежать від дисплея. 6500 К — нейтрально; 0 мс — вимк.";
            Loc["UA"]["PreviewOriginal"] = "Початкове";
            Loc["UA"]["PreviewCorrected"] = "Корекція";
            Loc["UA"]["AdvancedReset"] = "Скинути дод. параметри";
            Loc["UA"]["AdvancedSave"] = "Зберегти";
            Loc["UA"]["AdvancedChanged"] = "Пресет змінився під час редагування. Відкрийте вікно знову.";
            Loc["DE"]["AdvancedPreset"] = "Erweitert";
            Loc["DE"]["ShadowBoost"] = "Schattenaufhellung";
            Loc["DE"]["ShadowRange"] = "Schattenbereich";
            Loc["DE"]["WarmthRelative"] = "Relative Wärme (K)";
            Loc["DE"]["SmoothTransition"] = "Weicher Übergang (ms)";
            Loc["DE"]["PreserveCalibration"] = "Monitorkalibrierung erhalten";
            Loc["DE"]["AdvancedPreviewNote"] = "Nur Softwarevorschau; die Farben hängen vom Display ab. 6500 K = neutral; 0 ms = aus.";
            Loc["DE"]["PreviewOriginal"] = "Original";
            Loc["DE"]["PreviewCorrected"] = "Korrigiert";
            Loc["DE"]["AdvancedReset"] = "Erweitertes zurücksetzen";
            Loc["DE"]["AdvancedSave"] = "Speichern";
            Loc["DE"]["AdvancedChanged"] = "Voreinstellung geändert. Dialog erneut öffnen.";
            Loc["FR"]["AdvancedPreset"] = "Avancé";
            Loc["FR"]["ShadowBoost"] = "Éclaircir les ombres";
            Loc["FR"]["ShadowRange"] = "Plage des ombres";
            Loc["FR"]["WarmthRelative"] = "Chaleur relative (K)";
            Loc["FR"]["SmoothTransition"] = "Transition douce (ms)";
            Loc["FR"]["PreserveCalibration"] = "Préserver la calibration de l’écran";
            Loc["FR"]["AdvancedPreviewNote"] = "Aperçu logiciel uniquement. 6500 K = neutre ; 0 ms = désactivé.";
            Loc["FR"]["PreviewOriginal"] = "Original";
            Loc["FR"]["PreviewCorrected"] = "Corrigé";
            Loc["FR"]["AdvancedReset"] = "Réinitialiser";
            Loc["FR"]["AdvancedSave"] = "Enregistrer";
            Loc["FR"]["AdvancedChanged"] = "Préréglage modifié. Rouvrez la fenêtre.";
            Loc["ES"]["AdvancedPreset"] = "Avanzado";
            Loc["ES"]["ShadowBoost"] = "Aclarar sombras";
            Loc["ES"]["ShadowRange"] = "Rango de sombras";
            Loc["ES"]["WarmthRelative"] = "Calidez relativa (K)";
            Loc["ES"]["SmoothTransition"] = "Transición suave (ms)";
            Loc["ES"]["PreserveCalibration"] = "Conservar calibración del monitor";
            Loc["ES"]["AdvancedPreviewNote"] = "Vista previa de software. 6500 K = neutro; 0 ms = desactivado.";
            Loc["ES"]["PreviewOriginal"] = "Original";
            Loc["ES"]["PreviewCorrected"] = "Corregido";
            Loc["ES"]["AdvancedReset"] = "Restablecer ajustes";
            Loc["ES"]["AdvancedSave"] = "Guardar";
            Loc["ES"]["AdvancedChanged"] = "El preajuste cambió. Abra de nuevo el diálogo.";
            Loc["PT"]["AdvancedPreset"] = "Avançado";
            Loc["PT"]["ShadowBoost"] = "Clarear sombras";
            Loc["PT"]["ShadowRange"] = "Faixa de sombras";
            Loc["PT"]["WarmthRelative"] = "Calor relativo (K)";
            Loc["PT"]["SmoothTransition"] = "Transição suave (ms)";
            Loc["PT"]["PreserveCalibration"] = "Preservar calibração do monitor";
            Loc["PT"]["AdvancedPreviewNote"] = "Prévia por software. 6500 K = neutro; 0 ms = desligado.";
            Loc["PT"]["PreviewOriginal"] = "Original";
            Loc["PT"]["PreviewCorrected"] = "Corrigido";
            Loc["PT"]["AdvancedReset"] = "Redefinir ajustes";
            Loc["PT"]["AdvancedSave"] = "Salvar";
            Loc["PT"]["AdvancedChanged"] = "A predefinição mudou. Reabra a janela.";
            Loc["PL"]["AdvancedPreset"] = "Zaawansowane";
            Loc["PL"]["ShadowBoost"] = "Rozjaśnianie cieni";
            Loc["PL"]["ShadowRange"] = "Zakres cieni";
            Loc["PL"]["WarmthRelative"] = "Względne ocieplenie (K)";
            Loc["PL"]["SmoothTransition"] = "Płynne przejście (ms)";
            Loc["PL"]["PreserveCalibration"] = "Zachowaj kalibrację monitora";
            Loc["PL"]["AdvancedPreviewNote"] = "Tylko podgląd programowy. 6500 K = neutralnie; 0 ms = wył.";
            Loc["PL"]["PreviewOriginal"] = "Oryginał";
            Loc["PL"]["PreviewCorrected"] = "Korekcja";
            Loc["PL"]["AdvancedReset"] = "Resetuj ustawienia";
            Loc["PL"]["AdvancedSave"] = "Zapisz";
            Loc["PL"]["AdvancedChanged"] = "Profil zmienił się. Otwórz okno ponownie.";
            Loc["IT"]["AdvancedPreset"] = "Avanzato";
            Loc["IT"]["ShadowBoost"] = "Schiarisci ombre";
            Loc["IT"]["ShadowRange"] = "Intervallo ombre";
            Loc["IT"]["WarmthRelative"] = "Calore relativo (K)";
            Loc["IT"]["SmoothTransition"] = "Transizione graduale (ms)";
            Loc["IT"]["PreserveCalibration"] = "Mantieni calibrazione monitor";
            Loc["IT"]["AdvancedPreviewNote"] = "Anteprima software. 6500 K = neutro; 0 ms = disattivato.";
            Loc["IT"]["PreviewOriginal"] = "Originale";
            Loc["IT"]["PreviewCorrected"] = "Corretto";
            Loc["IT"]["AdvancedReset"] = "Ripristina impostazioni";
            Loc["IT"]["AdvancedSave"] = "Salva";
            Loc["IT"]["AdvancedChanged"] = "Il preset è cambiato. Riapri la finestra.";
            Loc["ZH"]["AdvancedPreset"] = "高级";
            Loc["ZH"]["ShadowBoost"] = "暗部提亮";
            Loc["ZH"]["ShadowRange"] = "暗部范围";
            Loc["ZH"]["WarmthRelative"] = "相对色温 (K)";
            Loc["ZH"]["SmoothTransition"] = "平滑过渡 (ms)";
            Loc["ZH"]["PreserveCalibration"] = "保留显示器校准";
            Loc["ZH"]["AdvancedPreviewNote"] = "仅软件预览。6500 K 为中性；0 ms 为关闭。";
            Loc["ZH"]["PreviewOriginal"] = "原始";
            Loc["ZH"]["PreviewCorrected"] = "校正";
            Loc["ZH"]["AdvancedReset"] = "重置高级设置";
            Loc["ZH"]["AdvancedSave"] = "保存";
            Loc["ZH"]["AdvancedChanged"] = "预设已更改，请重新打开窗口。";
            Loc["JA"]["AdvancedPreset"] = "詳細";
            Loc["JA"]["ShadowBoost"] = "シャドウ補正";
            Loc["JA"]["ShadowRange"] = "シャドウ範囲";
            Loc["JA"]["WarmthRelative"] = "相対色温度 (K)";
            Loc["JA"]["SmoothTransition"] = "滑らかな切替 (ms)";
            Loc["JA"]["PreserveCalibration"] = "モニター補正を保持";
            Loc["JA"]["AdvancedPreviewNote"] = "ソフトウェアプレビューのみ。6500 K は中立、0 ms は無効。";
            Loc["JA"]["PreviewOriginal"] = "元の画像";
            Loc["JA"]["PreviewCorrected"] = "補正後";
            Loc["JA"]["AdvancedReset"] = "詳細設定をリセット";
            Loc["JA"]["AdvancedSave"] = "保存";
            Loc["JA"]["AdvancedChanged"] = "プリセットが変更されました。開き直してください。";
            Loc["KO"]["AdvancedPreset"] = "고급";
            Loc["KO"]["ShadowBoost"] = "어두운 영역 보정";
            Loc["KO"]["ShadowRange"] = "어두운 영역 범위";
            Loc["KO"]["WarmthRelative"] = "상대 색온도 (K)";
            Loc["KO"]["SmoothTransition"] = "부드러운 전환 (ms)";
            Loc["KO"]["PreserveCalibration"] = "모니터 보정 유지";
            Loc["KO"]["AdvancedPreviewNote"] = "소프트웨어 미리보기입니다. 6500 K는 중립, 0 ms는 끔.";
            Loc["KO"]["PreviewOriginal"] = "원본";
            Loc["KO"]["PreviewCorrected"] = "보정";
            Loc["KO"]["AdvancedReset"] = "고급 설정 초기화";
            Loc["KO"]["AdvancedSave"] = "저장";
            Loc["KO"]["AdvancedChanged"] = "프리셋이 변경되었습니다. 창을 다시 여세요.";
            // Checkpoint 03: physical preview session, separate from software graph.
            Loc["EN"]["HardwarePreviewA"] = "A: System colors";
            Loc["EN"]["HardwarePreviewB"] = "B: Test preset (8 s)";
            Loc["EN"]["HardwarePreviewNote"] = "Tests only this monitor. Changing settings or leaving this window ends the test. Save is separate.";
            Loc["EN"]["HardwarePreviewReady"] = "A: system colors restored";
            Loc["EN"]["HardwarePreviewActive"] = "B: test active ({0} s)";
            Loc["EN"]["HardwarePreviewApplying"] = "Applying B ({0} s remaining)";
            Loc["EN"]["HardwarePreviewRestoring"] = "Restoring system colors…";
            Loc["EN"]["HardwarePreviewFailed"] = "Restore not verified. Select A to retry.";
            Loc["EN"]["HardwarePreviewUnavailable"] = "Test unavailable (Master OFF or session closed)";
            Loc["EN"]["HardwarePreviewRejected"] = "B not applied";
            Loc["RU"]["HardwarePreviewA"] = "A: Системные цвета";
            Loc["RU"]["HardwarePreviewB"] = "B: Проверить пресет (8 с)";
            Loc["RU"]["HardwarePreviewNote"] = "Только этот монитор. Изменение параметров или уход из окна завершает тест. Сохранение отдельно.";
            Loc["RU"]["HardwarePreviewReady"] = "A: системные цвета восстановлены";
            Loc["RU"]["HardwarePreviewActive"] = "B: тест активен ({0} с)";
            Loc["RU"]["HardwarePreviewApplying"] = "Применение B (осталось {0} с)";
            Loc["RU"]["HardwarePreviewRestoring"] = "Восстановление системных цветов…";
            Loc["RU"]["HardwarePreviewFailed"] = "Восстановление не подтверждено. Нажмите A для повтора.";
            Loc["RU"]["HardwarePreviewUnavailable"] = "Тест недоступен (Master OFF или сессия закрыта)";
            Loc["RU"]["HardwarePreviewRejected"] = "B не применён";
            Loc["UA"]["HardwarePreviewA"] = "A: Системні кольори";
            Loc["UA"]["HardwarePreviewB"] = "B: Перевірити пресет (8 с)";
            Loc["UA"]["HardwarePreviewNote"] = "Лише цей монітор. Зміна параметрів або вихід з вікна завершує тест. Збереження окремо.";
            Loc["UA"]["HardwarePreviewReady"] = "A: системні кольори відновлено";
            Loc["UA"]["HardwarePreviewActive"] = "B: тест активний ({0} с)";
            Loc["UA"]["HardwarePreviewApplying"] = "Застосування B (ще {0} с)";
            Loc["UA"]["HardwarePreviewRestoring"] = "Відновлення системних кольорів…";
            Loc["UA"]["HardwarePreviewFailed"] = "Відновлення не підтверджено. Натисніть A для повтору.";
            Loc["UA"]["HardwarePreviewUnavailable"] = "Тест недоступний (Master OFF або сеанс закрито)";
            Loc["UA"]["HardwarePreviewRejected"] = "B не застосовано";
            Loc["DE"]["HardwarePreviewA"] = "A: Systemfarben";
            Loc["DE"]["HardwarePreviewB"] = "B: Preset testen (8 s)";
            Loc["DE"]["HardwarePreviewNote"] = "Nur dieser Monitor. Änderungen oder Verlassen des Fensters beenden den Test. Speichern ist separat.";
            Loc["DE"]["HardwarePreviewReady"] = "A: Systemfarben wiederhergestellt";
            Loc["DE"]["HardwarePreviewActive"] = "B: Test aktiv ({0} s)";
            Loc["DE"]["HardwarePreviewApplying"] = "B wird angewendet ({0} s)";
            Loc["DE"]["HardwarePreviewRestoring"] = "Systemfarben werden wiederhergestellt…";
            Loc["DE"]["HardwarePreviewFailed"] = "Wiederherstellung nicht bestätigt. A erneut wählen.";
            Loc["DE"]["HardwarePreviewUnavailable"] = "Test nicht verfügbar (Master AUS oder Sitzung geschlossen)";
            Loc["DE"]["HardwarePreviewRejected"] = "B nicht angewendet";
            Loc["FR"]["HardwarePreviewA"] = "A : Couleurs système";
            Loc["FR"]["HardwarePreviewB"] = "B : Tester (8 s)";
            Loc["FR"]["HardwarePreviewNote"] = "Cet écran uniquement. Modifier les réglages ou quitter la fenêtre arrête le test. Enregistrement séparé.";
            Loc["FR"]["HardwarePreviewReady"] = "A : couleurs système restaurées";
            Loc["FR"]["HardwarePreviewActive"] = "B : test actif ({0} s)";
            Loc["FR"]["HardwarePreviewApplying"] = "Application de B ({0} s)";
            Loc["FR"]["HardwarePreviewRestoring"] = "Restauration des couleurs système…";
            Loc["FR"]["HardwarePreviewFailed"] = "Restauration non confirmée. Réessayer avec A.";
            Loc["FR"]["HardwarePreviewUnavailable"] = "Test indisponible (Master OFF ou session fermée)";
            Loc["FR"]["HardwarePreviewRejected"] = "B non appliqué";
            Loc["ES"]["HardwarePreviewA"] = "A: Colores del sistema";
            Loc["ES"]["HardwarePreviewB"] = "B: Probar (8 s)";
            Loc["ES"]["HardwarePreviewNote"] = "Solo este monitor. Cambiar ajustes o salir de la ventana termina la prueba. Guardado por separado.";
            Loc["ES"]["HardwarePreviewReady"] = "A: colores del sistema restaurados";
            Loc["ES"]["HardwarePreviewActive"] = "B: prueba activa ({0} s)";
            Loc["ES"]["HardwarePreviewApplying"] = "Aplicando B ({0} s)";
            Loc["ES"]["HardwarePreviewRestoring"] = "Restaurando colores del sistema…";
            Loc["ES"]["HardwarePreviewFailed"] = "Restauración no confirmada. Pulsa A para reintentar.";
            Loc["ES"]["HardwarePreviewUnavailable"] = "Prueba no disponible (Master OFF o sesión cerrada)";
            Loc["ES"]["HardwarePreviewRejected"] = "B no aplicado";
            Loc["PT"]["HardwarePreviewA"] = "A: Cores do sistema";
            Loc["PT"]["HardwarePreviewB"] = "B: Testar (8 s)";
            Loc["PT"]["HardwarePreviewNote"] = "Apenas este monitor. Alterar opções ou sair da janela encerra o teste. Guardar é separado.";
            Loc["PT"]["HardwarePreviewReady"] = "A: cores do sistema restauradas";
            Loc["PT"]["HardwarePreviewActive"] = "B: teste ativo ({0} s)";
            Loc["PT"]["HardwarePreviewApplying"] = "A aplicar B ({0} s)";
            Loc["PT"]["HardwarePreviewRestoring"] = "A restaurar cores do sistema…";
            Loc["PT"]["HardwarePreviewFailed"] = "Restauro não confirmado. Selecione A para tentar novamente.";
            Loc["PT"]["HardwarePreviewUnavailable"] = "Teste indisponível (Master OFF ou sessão fechada)";
            Loc["PT"]["HardwarePreviewRejected"] = "B não aplicado";
            Loc["PL"]["HardwarePreviewA"] = "A: Kolory systemu";
            Loc["PL"]["HardwarePreviewB"] = "B: Testuj preset (8 s)";
            Loc["PL"]["HardwarePreviewNote"] = "Tylko ten monitor. Zmiana ustawień lub opuszczenie okna kończy test. Zapis jest osobny.";
            Loc["PL"]["HardwarePreviewReady"] = "A: przywrócono kolory systemu";
            Loc["PL"]["HardwarePreviewActive"] = "B: test aktywny ({0} s)";
            Loc["PL"]["HardwarePreviewApplying"] = "Stosowanie B ({0} s)";
            Loc["PL"]["HardwarePreviewRestoring"] = "Przywracanie kolorów systemu…";
            Loc["PL"]["HardwarePreviewFailed"] = "Nie potwierdzono przywrócenia. Wybierz A, aby ponowić.";
            Loc["PL"]["HardwarePreviewUnavailable"] = "Test niedostępny (Master OFF lub zamknięta sesja)";
            Loc["PL"]["HardwarePreviewRejected"] = "Nie zastosowano B";
            Loc["IT"]["HardwarePreviewA"] = "A: Colori di sistema";
            Loc["IT"]["HardwarePreviewB"] = "B: Prova preset (8 s)";
            Loc["IT"]["HardwarePreviewNote"] = "Solo questo monitor. Modificare le opzioni o lasciare la finestra termina la prova. Salvataggio separato.";
            Loc["IT"]["HardwarePreviewReady"] = "A: colori di sistema ripristinati";
            Loc["IT"]["HardwarePreviewActive"] = "B: prova attiva ({0} s)";
            Loc["IT"]["HardwarePreviewApplying"] = "Applicazione di B ({0} s)";
            Loc["IT"]["HardwarePreviewRestoring"] = "Ripristino colori di sistema…";
            Loc["IT"]["HardwarePreviewFailed"] = "Ripristino non confermato. Seleziona A per riprovare.";
            Loc["IT"]["HardwarePreviewUnavailable"] = "Prova non disponibile (Master OFF o sessione chiusa)";
            Loc["IT"]["HardwarePreviewRejected"] = "B non applicato";
            Loc["ZH"]["HardwarePreviewA"] = "A：系统颜色";
            Loc["ZH"]["HardwarePreviewB"] = "B：测试预设（8 秒）";
            Loc["ZH"]["HardwarePreviewNote"] = "仅此显示器。更改设置或离开窗口会结束测试。保存需单独操作。";
            Loc["ZH"]["HardwarePreviewReady"] = "A：已恢复系统颜色";
            Loc["ZH"]["HardwarePreviewActive"] = "B：测试中（{0} 秒）";
            Loc["ZH"]["HardwarePreviewApplying"] = "正在应用 B（{0} 秒）";
            Loc["ZH"]["HardwarePreviewRestoring"] = "正在恢复系统颜色…";
            Loc["ZH"]["HardwarePreviewFailed"] = "恢复未确认。请选择 A 重试。";
            Loc["ZH"]["HardwarePreviewUnavailable"] = "测试不可用（主开关关闭或会话结束）";
            Loc["ZH"]["HardwarePreviewRejected"] = "未应用 B";
            Loc["JA"]["HardwarePreviewA"] = "A：システム色";
            Loc["JA"]["HardwarePreviewB"] = "B：プリセットを試す（8 秒）";
            Loc["JA"]["HardwarePreviewNote"] = "このモニターのみ。設定変更やウィンドウを離れると終了します。保存は別操作です。";
            Loc["JA"]["HardwarePreviewReady"] = "A：システム色を復元しました";
            Loc["JA"]["HardwarePreviewActive"] = "B：テスト中（{0} 秒）";
            Loc["JA"]["HardwarePreviewApplying"] = "B を適用中（{0} 秒）";
            Loc["JA"]["HardwarePreviewRestoring"] = "システム色を復元中…";
            Loc["JA"]["HardwarePreviewFailed"] = "復元未確認。A で再試行してください。";
            Loc["JA"]["HardwarePreviewUnavailable"] = "テスト不可（Master OFF またはセッション終了）";
            Loc["JA"]["HardwarePreviewRejected"] = "B は未適用";
            Loc["KO"]["HardwarePreviewA"] = "A: 시스템 색상";
            Loc["KO"]["HardwarePreviewB"] = "B: 프리셋 테스트 (8초)";
            Loc["KO"]["HardwarePreviewNote"] = "이 모니터만 해당합니다. 설정을 바꾸거나 창을 벗어나면 종료됩니다. 저장은 별도입니다.";
            Loc["KO"]["HardwarePreviewReady"] = "A: 시스템 색상 복원됨";
            Loc["KO"]["HardwarePreviewActive"] = "B: 테스트 중 ({0}초)";
            Loc["KO"]["HardwarePreviewApplying"] = "B 적용 중 ({0}초)";
            Loc["KO"]["HardwarePreviewRestoring"] = "시스템 색상 복원 중…";
            Loc["KO"]["HardwarePreviewFailed"] = "복원이 확인되지 않았습니다. A로 다시 시도하세요.";
            Loc["KO"]["HardwarePreviewUnavailable"] = "테스트 불가 (Master OFF 또는 세션 종료)";
            Loc["KO"]["HardwarePreviewRejected"] = "B 미적용";

            // Driver diagnostics.
            Loc["EN"]["DiagTitle"] = "Display diagnostics";
            Loc["EN"]["DiagRefresh"] = "Read LUT";
            Loc["EN"]["DiagExport"] = "Export CSV";
            Loc["EN"]["DiagReading"] = "Reading driver…";
            Loc["EN"]["DiagUnavailable"] = "No snapshot available. Retry.";
            Loc["EN"]["DiagNote"] = "Read-only snapshot, not optical measurement. Captured baseline and last requested LUT may be older.";
            Loc["EN"]["DiagLegend"] = "Dotted gray: baseline • dashed RGB: requested • solid RGB: observed";
            Loc["EN"]["DiagMetrics"] = "Read {0} ms | last GDI operation {1} ms\nΔ baseline {2} | Δ requested {3}";
            Loc["EN"]["DiagDirty"] = "Dirty: {0} | disconnected dirty owners: {1}";
            Loc["EN"]["DiagNoRead"] = "No verified SDR readback";
            Loc["RU"]["DiagTitle"] = "Диагностика дисплеев";
            Loc["RU"]["DiagRefresh"] = "Считать LUT";
            Loc["RU"]["DiagExport"] = "Экспорт CSV";
            Loc["RU"]["DiagReading"] = "Чтение драйвера…";
            Loc["RU"]["DiagUnavailable"] = "Нет снимка. Повторите чтение.";
            Loc["RU"]["DiagNote"] = "Снимок только для чтения, не оптическое измерение. Бейзлайн и последняя запрошенная LUT могут быть старше.";
            Loc["RU"]["DiagLegend"] = "Серый пунктир: бейзлайн • штрих RGB: запрос • сплошные RGB: чтение";
            Loc["RU"]["DiagMetrics"] = "Чтение {0} мс | последняя операция GDI {1} мс\nΔ бейзлайн {2} | Δ запрос {3}";
            Loc["RU"]["DiagDirty"] = "Dirty: {0} | отключённых dirty-владельцев: {1}";
            Loc["RU"]["DiagNoRead"] = "Нет подтверждённого чтения SDR";
            Loc["UA"]["DiagTitle"] = "Діагностика дисплеїв";
            Loc["UA"]["DiagRefresh"] = "Зчитати LUT";
            Loc["UA"]["DiagExport"] = "Експорт CSV";
            Loc["UA"]["DiagReading"] = "Зчитування драйвера…";
            Loc["UA"]["DiagUnavailable"] = "Немає знімка. Повторіть.";
            Loc["UA"]["DiagNote"] = "Знімок лише для читання, не оптичний вимір. Базова та остання запитана LUT можуть бути старішими.";
            Loc["UA"]["DiagLegend"] = "Сірий пунктир: база • штрихи RGB: запит • суцільні RGB: зчитано";
            Loc["UA"]["DiagMetrics"] = "Читання {0} мс | остання операція GDI {1} мс\nΔ база {2} | Δ запит {3}";
            Loc["UA"]["DiagDirty"] = "Dirty: {0} | від’єднані dirty-власники: {1}";
            Loc["UA"]["DiagNoRead"] = "Немає підтвердженого читання SDR";
            Loc["DE"]["DiagTitle"] = "Displaydiagnose";
            Loc["DE"]["DiagRefresh"] = "LUT lesen";
            Loc["DE"]["DiagExport"] = "CSV exportieren";
            Loc["DE"]["DiagReading"] = "Treiber wird gelesen…";
            Loc["DE"]["DiagUnavailable"] = "Keine Momentaufnahme. Erneut versuchen.";
            Loc["DE"]["DiagNote"] = "Nur Leseaufnahme, keine optische Messung. Basis und letzte Anforderung können älter sein.";
            Loc["DE"]["DiagLegend"] = "Grau gepunktet: Basis • RGB gestrichelt: Soll • RGB durchgezogen: Ist";
            Loc["DE"]["DiagMetrics"] = "Lesen {0} ms | letzter GDI-Vorgang {1} ms\nΔ Basis {2} | Δ Soll {3}";
            Loc["DE"]["DiagDirty"] = "Dirty: {0} | getrennte Dirty-Displays: {1}";
            Loc["DE"]["DiagNoRead"] = "Kein bestätigtes SDR-Auslesen";
            Loc["FR"]["DiagTitle"] = "Diagnostic des écrans";
            Loc["FR"]["DiagRefresh"] = "Lire la LUT";
            Loc["FR"]["DiagExport"] = "Exporter CSV";
            Loc["FR"]["DiagReading"] = "Lecture du pilote…";
            Loc["FR"]["DiagUnavailable"] = "Aucun relevé. Réessayer.";
            Loc["FR"]["DiagNote"] = "Relevé en lecture seule, pas une mesure optique. La base et la dernière demande peuvent être anciennes.";
            Loc["FR"]["DiagLegend"] = "Gris pointillé : base • RGB tirets : demande • RGB continu : lu";
            Loc["FR"]["DiagMetrics"] = "Lecture {0} ms | dernière opération GDI {1} ms\nΔ base {2} | Δ demande {3}";
            Loc["FR"]["DiagDirty"] = "Dirty : {0} | écrans déconnectés dirty : {1}";
            Loc["FR"]["DiagNoRead"] = "Pas de lecture SDR confirmée";
            Loc["ES"]["DiagTitle"] = "Diagnóstico de pantalla";
            Loc["ES"]["DiagRefresh"] = "Leer LUT";
            Loc["ES"]["DiagExport"] = "Exportar CSV";
            Loc["ES"]["DiagReading"] = "Leyendo controlador…";
            Loc["ES"]["DiagUnavailable"] = "Sin captura. Reintentar.";
            Loc["ES"]["DiagNote"] = "Captura de solo lectura, no medición óptica. La base y la última solicitud pueden ser anteriores.";
            Loc["ES"]["DiagLegend"] = "Gris punteado: base • RGB discontinuo: solicitud • RGB continuo: lectura";
            Loc["ES"]["DiagMetrics"] = "Lectura {0} ms | última operación GDI {1} ms\nΔ base {2} | Δ solicitud {3}";
            Loc["ES"]["DiagDirty"] = "Dirty: {0} | pantallas dirty desconectadas: {1}";
            Loc["ES"]["DiagNoRead"] = "Sin lectura SDR confirmada";
            Loc["PT"]["DiagTitle"] = "Diagnóstico de ecrã";
            Loc["PT"]["DiagRefresh"] = "Ler LUT";
            Loc["PT"]["DiagExport"] = "Exportar CSV";
            Loc["PT"]["DiagReading"] = "A ler o controlador…";
            Loc["PT"]["DiagUnavailable"] = "Sem captura. Tentar novamente.";
            Loc["PT"]["DiagNote"] = "Captura só de leitura, não medição ótica. A base e o último pedido podem ser anteriores.";
            Loc["PT"]["DiagLegend"] = "Cinzento pontilhado: base • RGB tracejado: pedido • RGB contínuo: leitura";
            Loc["PT"]["DiagMetrics"] = "Leitura {0} ms | última operação GDI {1} ms\nΔ base {2} | Δ pedido {3}";
            Loc["PT"]["DiagDirty"] = "Dirty: {0} | ecrãs dirty desligados: {1}";
            Loc["PT"]["DiagNoRead"] = "Sem leitura SDR confirmada";
            Loc["PL"]["DiagTitle"] = "Diagnostyka ekranów";
            Loc["PL"]["DiagRefresh"] = "Odczytaj LUT";
            Loc["PL"]["DiagExport"] = "Eksport CSV";
            Loc["PL"]["DiagReading"] = "Odczyt sterownika…";
            Loc["PL"]["DiagUnavailable"] = "Brak odczytu. Spróbuj ponownie.";
            Loc["PL"]["DiagNote"] = "Zrzut tylko do odczytu, nie pomiar optyczny. Baza i ostatnie żądanie mogą być starsze.";
            Loc["PL"]["DiagLegend"] = "Szare kropki: baza • RGB kreski: żądanie • RGB ciągłe: odczyt";
            Loc["PL"]["DiagMetrics"] = "Odczyt {0} ms | ostatnia operacja GDI {1} ms\nΔ baza {2} | Δ żądanie {3}";
            Loc["PL"]["DiagDirty"] = "Dirty: {0} | odłączone ekrany dirty: {1}";
            Loc["PL"]["DiagNoRead"] = "Brak potwierdzonego odczytu SDR";
            Loc["IT"]["DiagTitle"] = "Diagnostica schermi";
            Loc["IT"]["DiagRefresh"] = "Leggi LUT";
            Loc["IT"]["DiagExport"] = "Esporta CSV";
            Loc["IT"]["DiagReading"] = "Lettura del driver…";
            Loc["IT"]["DiagUnavailable"] = "Nessun dato. Riprovare.";
            Loc["IT"]["DiagNote"] = "Istantanea in sola lettura, non misura ottica. Base e ultima richiesta possono essere precedenti.";
            Loc["IT"]["DiagLegend"] = "Grigio puntinato: base • RGB tratteggiato: richiesta • RGB continuo: lettura";
            Loc["IT"]["DiagMetrics"] = "Lettura {0} ms | ultima operazione GDI {1} ms\nΔ base {2} | Δ richiesta {3}";
            Loc["IT"]["DiagDirty"] = "Dirty: {0} | schermi dirty scollegati: {1}";
            Loc["IT"]["DiagNoRead"] = "Nessuna lettura SDR confermata";
            Loc["ZH"]["DiagTitle"] = "显示器诊断";
            Loc["ZH"]["DiagRefresh"] = "读取 LUT";
            Loc["ZH"]["DiagExport"] = "导出 CSV";
            Loc["ZH"]["DiagReading"] = "正在读取驱动…";
            Loc["ZH"]["DiagUnavailable"] = "没有快照，请重试。";
            Loc["ZH"]["DiagNote"] = "只读快照，不是光学测量。基线和上次请求的 LUT 可能较旧。";
            Loc["ZH"]["DiagLegend"] = "灰色点线：基线 • RGB 虚线：请求 • RGB 实线：读回";
            Loc["ZH"]["DiagMetrics"] = "读取 {0} ms | 上次 GDI 操作 {1} ms\nΔ 基线 {2} | Δ 请求 {3}";
            Loc["ZH"]["DiagDirty"] = "Dirty：{0} | 已断开的 dirty 显示器：{1}";
            Loc["ZH"]["DiagNoRead"] = "无已确认的 SDR 读回";
            Loc["JA"]["DiagTitle"] = "ディスプレイ診断";
            Loc["JA"]["DiagRefresh"] = "LUT 読み取り";
            Loc["JA"]["DiagExport"] = "CSV 出力";
            Loc["JA"]["DiagReading"] = "ドライバーから読み取り中…";
            Loc["JA"]["DiagUnavailable"] = "スナップショットがありません。再試行してください。";
            Loc["JA"]["DiagNote"] = "読み取り専用の記録で、光学測定ではありません。基準と前回の要求は古い場合があります。";
            Loc["JA"]["DiagLegend"] = "灰色点線：基準 • RGB 破線：要求 • RGB 実線：読取";
            Loc["JA"]["DiagMetrics"] = "読取 {0} ms | 前回の GDI 操作 {1} ms\nΔ 基準 {2} | Δ 要求 {3}";
            Loc["JA"]["DiagDirty"] = "Dirty: {0} | 切断中の dirty 画面: {1}";
            Loc["JA"]["DiagNoRead"] = "確認済み SDR 読取なし";
            Loc["KO"]["DiagTitle"] = "디스플레이 진단";
            Loc["KO"]["DiagRefresh"] = "LUT 읽기";
            Loc["KO"]["DiagExport"] = "CSV 내보내기";
            Loc["KO"]["DiagReading"] = "드라이버 읽는 중…";
            Loc["KO"]["DiagUnavailable"] = "스냅샷이 없습니다. 다시 시도하세요.";
            Loc["KO"]["DiagNote"] = "읽기 전용 스냅샷이며 광학 측정이 아닙니다. 기준 및 마지막 요청 LUT는 오래된 값일 수 있습니다.";
            Loc["KO"]["DiagLegend"] = "회색 점선: 기준 • RGB 파선: 요청 • RGB 실선: 읽기";
            Loc["KO"]["DiagMetrics"] = "읽기 {0} ms | 마지막 GDI 작업 {1} ms\nΔ 기준 {2} | Δ 요청 {3}";
            Loc["KO"]["DiagDirty"] = "Dirty: {0} | 연결 해제된 dirty 화면: {1}";
            Loc["KO"]["DiagNoRead"] = "확인된 SDR 읽기 없음";

            Loc["EN"]["DiagCached"] = "Last boost (cached)";
            Loc["RU"]["DiagCached"] = "Последний буст (снимок)";
            Loc["UA"]["DiagCached"] = "Останній буст (знімок)";
            Loc["DE"]["DiagCached"] = "Letzter Boost (gespeichert)";
            Loc["FR"]["DiagCached"] = "Dernier boost (en cache)";
            Loc["ES"]["DiagCached"] = "Último realce (captura)";
            Loc["PT"]["DiagCached"] = "Último realce (registo)";
            Loc["PL"]["DiagCached"] = "Ostatni boost (zapis)";
            Loc["IT"]["DiagCached"] = "Ultimo boost (salvato)";
            Loc["ZH"]["DiagCached"] = "上次增强（缓存）";
            Loc["JA"]["DiagCached"] = "前回のブースト（記録）";
            Loc["KO"]["DiagCached"] = "마지막 부스트 (기록)";

            Loc["EN"]["RecoveryTitle"] = "Crash recovery";
            Loc["EN"]["RecoveryNote"] = "An interrupted session may have left modified colors. Choose a display to restore its saved calibration, or keep its current colors. Boost stays OFF until you enable it.";
            Loc["EN"]["RecoveryRestore"] = "Restore colors";
            Loc["EN"]["RecoveryKeep"] = "Keep current";
            Loc["EN"]["RecoveryRefresh"] = "Refresh";
            Loc["EN"]["RecoveryReading"] = "Checking recovery…";
            Loc["EN"]["RecoveryEmpty"] = "No pending recovery records.";
            Loc["EN"]["RecoverySelect"] = "Select a record.";
            Loc["EN"]["RecoveryError"] = "Recovery unavailable or unverified; check records.";
            Loc["EN"]["RecoveryDone"] = "Choice completed.";
            Loc["EN"]["RecoveryBlocked"] = "Boost blocked: check crash recovery.";
            Loc["EN"]["RecoveryOffer"] = "Restore available";
            Loc["EN"]["RecoveryDeferred"] = "Display offline or in HDR";
            Loc["EN"]["RecoveryChanged"] = "Current colors changed; no restore";
            Loc["RU"]["RecoveryTitle"] = "Аварийное восстановление";
            Loc["RU"]["RecoveryNote"] = "После сбоя могли остаться изменённые цвета. Выберите монитор и восстановите сохранённую калибровку или оставьте текущие цвета. Буст выключен до ручного включения.";
            Loc["RU"]["RecoveryRestore"] = "Восстановить";
            Loc["RU"]["RecoveryKeep"] = "Оставить текущие";
            Loc["RU"]["RecoveryRefresh"] = "Обновить";
            Loc["RU"]["RecoveryReading"] = "Проверка восстановления…";
            Loc["RU"]["RecoveryEmpty"] = "Нет незакрытых записей.";
            Loc["RU"]["RecoverySelect"] = "Выберите запись.";
            Loc["RU"]["RecoveryError"] = "Восстановление недоступно или не подтверждено; проверьте записи.";
            Loc["RU"]["RecoveryDone"] = "Выбор выполнен.";
            Loc["RU"]["RecoveryBlocked"] = "Буст заблокирован: проверьте восстановление.";
            Loc["RU"]["RecoveryOffer"] = "Можно восстановить";
            Loc["RU"]["RecoveryDeferred"] = "Монитор отключён или в HDR";
            Loc["RU"]["RecoveryChanged"] = "Цвета изменились; без восстановления";
            Loc["UA"]["RecoveryTitle"] = "Аварійне відновлення";
            Loc["UA"]["RecoveryNote"] = "Після збою могли залишитися змінені кольори. Виберіть монітор і відновіть збережене калібрування або залиште поточні кольори. Буст вимкнено до ручного ввімкнення.";
            Loc["UA"]["RecoveryRestore"] = "Відновити";
            Loc["UA"]["RecoveryKeep"] = "Залишити поточні";
            Loc["UA"]["RecoveryRefresh"] = "Оновити";
            Loc["UA"]["RecoveryReading"] = "Перевірка відновлення…";
            Loc["UA"]["RecoveryEmpty"] = "Немає незакритих записів.";
            Loc["UA"]["RecoverySelect"] = "Виберіть запис.";
            Loc["UA"]["RecoveryError"] = "Відновлення недоступне або не підтверджене; перевірте записи.";
            Loc["UA"]["RecoveryDone"] = "Вибір виконано.";
            Loc["UA"]["RecoveryBlocked"] = "Буст заблоковано: перевірте відновлення.";
            Loc["UA"]["RecoveryOffer"] = "Можна відновити";
            Loc["UA"]["RecoveryDeferred"] = "Монітор вимкнено або в HDR";
            Loc["UA"]["RecoveryChanged"] = "Кольори змінилися; без відновлення";
            Loc["DE"]["RecoveryTitle"] = "Absturzwiederherstellung";
            Loc["DE"]["RecoveryNote"] = "Nach einem Absturz können geänderte Farben bleiben. Wählen Sie den Monitor und stellen Sie die gespeicherte Kalibrierung wieder her oder behalten Sie die Farben. Boost bleibt AUS.";
            Loc["DE"]["RecoveryRestore"] = "Wiederherstellen";
            Loc["DE"]["RecoveryKeep"] = "Farben behalten";
            Loc["DE"]["RecoveryRefresh"] = "Aktualisieren";
            Loc["DE"]["RecoveryReading"] = "Wiederherstellung prüfen…";
            Loc["DE"]["RecoveryEmpty"] = "Keine offenen Einträge.";
            Loc["DE"]["RecoverySelect"] = "Eintrag auswählen.";
            Loc["DE"]["RecoveryError"] = "Wiederherstellung nicht verfügbar oder unbestätigt.";
            Loc["DE"]["RecoveryDone"] = "Auswahl abgeschlossen.";
            Loc["DE"]["RecoveryBlocked"] = "Boost gesperrt: Wiederherstellung prüfen.";
            Loc["DE"]["RecoveryOffer"] = "Wiederherstellung möglich";
            Loc["DE"]["RecoveryDeferred"] = "Monitor getrennt oder im HDR-Modus";
            Loc["DE"]["RecoveryChanged"] = "Farben geändert; keine Wiederherstellung";
            Loc["FR"]["RecoveryTitle"] = "Récupération après panne";
            Loc["FR"]["RecoveryNote"] = "Une panne peut laisser les couleurs modifiées. Sélectionnez un écran pour restaurer son étalonnage ou conserver ses couleurs. Le boost reste désactivé.";
            Loc["FR"]["RecoveryRestore"] = "Restaurer";
            Loc["FR"]["RecoveryKeep"] = "Conserver";
            Loc["FR"]["RecoveryRefresh"] = "Actualiser";
            Loc["FR"]["RecoveryReading"] = "Vérification…";
            Loc["FR"]["RecoveryEmpty"] = "Aucune récupération en attente.";
            Loc["FR"]["RecoverySelect"] = "Sélectionnez une entrée.";
            Loc["FR"]["RecoveryError"] = "Récupération indisponible ou non vérifiée.";
            Loc["FR"]["RecoveryDone"] = "Choix effectué.";
            Loc["FR"]["RecoveryBlocked"] = "Boost bloqué : vérifier la récupération.";
            Loc["FR"]["RecoveryOffer"] = "Restauration possible";
            Loc["FR"]["RecoveryDeferred"] = "Écran déconnecté ou en HDR";
            Loc["FR"]["RecoveryChanged"] = "Couleurs modifiées ; pas de restauration";
            Loc["ES"]["RecoveryTitle"] = "Recuperación tras fallo";
            Loc["ES"]["RecoveryNote"] = "Un fallo puede dejar los colores modificados. Elige una pantalla para restaurar su calibración o conservar los colores actuales. El realce sigue desactivado.";
            Loc["ES"]["RecoveryRestore"] = "Restaurar";
            Loc["ES"]["RecoveryKeep"] = "Conservar";
            Loc["ES"]["RecoveryRefresh"] = "Actualizar";
            Loc["ES"]["RecoveryReading"] = "Comprobando recuperación…";
            Loc["ES"]["RecoveryEmpty"] = "No hay registros pendientes.";
            Loc["ES"]["RecoverySelect"] = "Selecciona un registro.";
            Loc["ES"]["RecoveryError"] = "Recuperación no disponible o no verificada.";
            Loc["ES"]["RecoveryDone"] = "Elección completada.";
            Loc["ES"]["RecoveryBlocked"] = "Realce bloqueado: comprueba la recuperación.";
            Loc["ES"]["RecoveryOffer"] = "Restauración disponible";
            Loc["ES"]["RecoveryDeferred"] = "Monitor desconectado o en HDR";
            Loc["ES"]["RecoveryChanged"] = "Colores cambiados; sin restauración";
            Loc["PT"]["RecoveryTitle"] = "Recuperação após falha";
            Loc["PT"]["RecoveryNote"] = "Uma falha pode deixar as cores alteradas. Selecione um ecrã para restaurar a calibração ou manter as cores atuais. O realce permanece desligado.";
            Loc["PT"]["RecoveryRestore"] = "Restaurar";
            Loc["PT"]["RecoveryKeep"] = "Manter atuais";
            Loc["PT"]["RecoveryRefresh"] = "Atualizar";
            Loc["PT"]["RecoveryReading"] = "A verificar recuperação…";
            Loc["PT"]["RecoveryEmpty"] = "Sem registos pendentes.";
            Loc["PT"]["RecoverySelect"] = "Selecione um registo.";
            Loc["PT"]["RecoveryError"] = "Recuperação indisponível ou não verificada.";
            Loc["PT"]["RecoveryDone"] = "Escolha concluída.";
            Loc["PT"]["RecoveryBlocked"] = "Realce bloqueado: verifique a recuperação.";
            Loc["PT"]["RecoveryOffer"] = "Restauro disponível";
            Loc["PT"]["RecoveryDeferred"] = "Monitor desligado ou em HDR";
            Loc["PT"]["RecoveryChanged"] = "Cores alteradas; sem restauro";
            Loc["PL"]["RecoveryTitle"] = "Odzyskiwanie po awarii";
            Loc["PL"]["RecoveryNote"] = "Awaria może pozostawić zmienione kolory. Wybierz ekran, aby przywrócić kalibrację lub zachować obecne kolory. Wzmocnienie pozostaje wyłączone.";
            Loc["PL"]["RecoveryRestore"] = "Przywróć";
            Loc["PL"]["RecoveryKeep"] = "Zachowaj";
            Loc["PL"]["RecoveryRefresh"] = "Odśwież";
            Loc["PL"]["RecoveryReading"] = "Sprawdzanie odzyskiwania…";
            Loc["PL"]["RecoveryEmpty"] = "Brak oczekujących wpisów.";
            Loc["PL"]["RecoverySelect"] = "Wybierz wpis.";
            Loc["PL"]["RecoveryError"] = "Odzyskiwanie niedostępne lub niepotwierdzone.";
            Loc["PL"]["RecoveryDone"] = "Wybór zakończony.";
            Loc["PL"]["RecoveryBlocked"] = "Wzmocnienie zablokowane: sprawdź odzyskiwanie.";
            Loc["PL"]["RecoveryOffer"] = "Można przywrócić";
            Loc["PL"]["RecoveryDeferred"] = "Monitor odłączony lub w HDR";
            Loc["PL"]["RecoveryChanged"] = "Kolory zmienione; bez przywracania";
            Loc["IT"]["RecoveryTitle"] = "Ripristino dopo arresto";
            Loc["IT"]["RecoveryNote"] = "Un arresto anomalo può lasciare colori modificati. Seleziona lo schermo per ripristinare la calibrazione o mantenere i colori attuali. Il boost resta disattivato.";
            Loc["IT"]["RecoveryRestore"] = "Ripristina";
            Loc["IT"]["RecoveryKeep"] = "Mantieni";
            Loc["IT"]["RecoveryRefresh"] = "Aggiorna";
            Loc["IT"]["RecoveryReading"] = "Verifica ripristino…";
            Loc["IT"]["RecoveryEmpty"] = "Nessun elemento in attesa.";
            Loc["IT"]["RecoverySelect"] = "Seleziona un elemento.";
            Loc["IT"]["RecoveryError"] = "Ripristino non disponibile o non verificato.";
            Loc["IT"]["RecoveryDone"] = "Scelta completata.";
            Loc["IT"]["RecoveryBlocked"] = "Boost bloccato: verifica il ripristino.";
            Loc["IT"]["RecoveryOffer"] = "Ripristino disponibile";
            Loc["IT"]["RecoveryDeferred"] = "Monitor scollegato o in HDR";
            Loc["IT"]["RecoveryChanged"] = "Colori modificati; nessun ripristino";
            Loc["ZH"]["RecoveryTitle"] = "崩溃恢复";
            Loc["ZH"]["RecoveryNote"] = "异常退出后可能保留了修改的颜色。选择显示器以恢复保存的校准或保留当前颜色。增强功能保持关闭，直到手动开启。";
            Loc["ZH"]["RecoveryRestore"] = "恢复颜色";
            Loc["ZH"]["RecoveryKeep"] = "保留当前";
            Loc["ZH"]["RecoveryRefresh"] = "刷新";
            Loc["ZH"]["RecoveryReading"] = "正在检查恢复…";
            Loc["ZH"]["RecoveryEmpty"] = "没有待处理记录。";
            Loc["ZH"]["RecoverySelect"] = "选择一条记录。";
            Loc["ZH"]["RecoveryError"] = "恢复不可用或未经验证。";
            Loc["ZH"]["RecoveryDone"] = "选择已完成。";
            Loc["ZH"]["RecoveryBlocked"] = "增强已阻止：请检查崩溃恢复。";
            Loc["ZH"]["RecoveryOffer"] = "可恢复";
            Loc["ZH"]["RecoveryDeferred"] = "显示器已断开或处于 HDR 模式";
            Loc["ZH"]["RecoveryChanged"] = "颜色已变化；不恢复";
            Loc["JA"]["RecoveryTitle"] = "クラッシュ復旧";
            Loc["JA"]["RecoveryNote"] = "異常終了後に色の変更が残る場合があります。画面を選んで校正を復元するか現在の色を維持してください。ブーストは手動で有効にするまで停止します。";
            Loc["JA"]["RecoveryRestore"] = "色を復元";
            Loc["JA"]["RecoveryKeep"] = "現在を維持";
            Loc["JA"]["RecoveryRefresh"] = "更新";
            Loc["JA"]["RecoveryReading"] = "復旧を確認中…";
            Loc["JA"]["RecoveryEmpty"] = "未処理の記録はありません。";
            Loc["JA"]["RecoverySelect"] = "記録を選択してください。";
            Loc["JA"]["RecoveryError"] = "復旧不可、または未確認です。";
            Loc["JA"]["RecoveryDone"] = "選択完了。";
            Loc["JA"]["RecoveryBlocked"] = "ブースト停止：復旧を確認してください。";
            Loc["JA"]["RecoveryOffer"] = "復元可能";
            Loc["JA"]["RecoveryDeferred"] = "モニター未接続または HDR モード";
            Loc["JA"]["RecoveryChanged"] = "色が変更済み：復元なし";
            Loc["KO"]["RecoveryTitle"] = "충돌 복구";
            Loc["KO"]["RecoveryNote"] = "비정상 종료 후 변경된 색상이 남을 수 있습니다. 화면을 선택하여 저장된 보정을 복원하거나 현재 색상을 유지하세요. 부스트는 수동으로 켤 때까지 꺼집니다.";
            Loc["KO"]["RecoveryRestore"] = "색상 복원";
            Loc["KO"]["RecoveryKeep"] = "현재 유지";
            Loc["KO"]["RecoveryRefresh"] = "새로 고침";
            Loc["KO"]["RecoveryReading"] = "복구 확인 중…";
            Loc["KO"]["RecoveryEmpty"] = "대기 중인 기록 없음.";
            Loc["KO"]["RecoverySelect"] = "기록을 선택하세요.";
            Loc["KO"]["RecoveryError"] = "복구 불가 또는 확인되지 않음.";
            Loc["KO"]["RecoveryDone"] = "선택 완료.";
            Loc["KO"]["RecoveryBlocked"] = "부스트 차단: 복구를 확인하세요.";
            Loc["KO"]["RecoveryOffer"] = "복원 가능";
            Loc["KO"]["RecoveryDeferred"] = "모니터 연결 해제 또는 HDR 모드";
            Loc["KO"]["RecoveryChanged"] = "색상 변경됨; 복원 안 함";
            // Presentation and info strings (all 12 supported locales).
            Loc["EN"]["UiSimple"] = "Simple";
            Loc["EN"]["UiFull"] = "Full mode";
            Loc["EN"]["UiControls"] = "Controls";
            Loc["EN"]["UiSettings"] = "Settings";
            Loc["EN"]["UiInfoShort"] = "Info";
            Loc["EN"]["UiInfo"] = "Info & support";
            Loc["EN"]["UiForeground"] = "Detected profile";
            Loc["EN"]["UiRestore"] = "Restore colors";
            Loc["EN"]["UiReset"] = "Reset sliders";
            Loc["EN"]["UiCopyDiagnostic"] = "Copy diagnostics";
            Loc["EN"]["UiCopyFailed"] = "Clipboard unavailable";
            Loc["EN"]["UiSupportVoluntary"] = "Support is voluntary. Reporting bugs and sharing the project help too.";
            Loc["EN"]["UiReview"] = "CONFIG REVIEW REQUIRED (import original INI)";
            Loc["EN"]["UiUnsaved"] = "UNSAVED CONFIG";
            Loc["EN"]["UiPreferenceFailed"] = "UI preference not saved";
            Loc["EN"]["UiWaiting"] = "Waiting for verified hardware status";
            Loc["RU"]["UiSimple"] = "Простой";
            Loc["RU"]["UiFull"] = "Полный режим";
            Loc["RU"]["UiControls"] = "Управление";
            Loc["RU"]["UiSettings"] = "Настройки";
            Loc["RU"]["UiInfoShort"] = "Инфо";
            Loc["RU"]["UiInfo"] = "Инфо и поддержка";
            Loc["RU"]["UiForeground"] = "Обнаруженный профиль";
            Loc["RU"]["UiRestore"] = "Вернуть цвета";
            Loc["RU"]["UiReset"] = "Сбросить ползунки";
            Loc["RU"]["UiCopyDiagnostic"] = "Копировать диагностику";
            Loc["RU"]["UiCopyFailed"] = "Буфер обмена недоступен";
            Loc["RU"]["UiSupportVoluntary"] = "Поддержка добровольная. Сообщения об ошибках и рекомендации проекта тоже помогают.";
            Loc["RU"]["UiReview"] = "ПРОВЕРЬТЕ КОНФИГ (импортируйте исходный INI)";
            Loc["RU"]["UiUnsaved"] = "КОНФИГ НЕ СОХРАНЁН";
            Loc["RU"]["UiPreferenceFailed"] = "Вид окна не сохранён";
            Loc["RU"]["UiWaiting"] = "Ожидание подтверждённого статуса дисплея";
            Loc["UA"]["UiSimple"] = "Простий";
            Loc["UA"]["UiFull"] = "Повний режим";
            Loc["UA"]["UiControls"] = "Керування";
            Loc["UA"]["UiSettings"] = "Налаштування";
            Loc["UA"]["UiInfoShort"] = "Інфо";
            Loc["UA"]["UiInfo"] = "Інфо й підтримка";
            Loc["UA"]["UiForeground"] = "Виявлений профіль";
            Loc["UA"]["UiRestore"] = "Відновити кольори";
            Loc["UA"]["UiReset"] = "Скинути повзунки";
            Loc["UA"]["UiCopyDiagnostic"] = "Копіювати діагностику";
            Loc["UA"]["UiCopyFailed"] = "Буфер обміну недоступний";
            Loc["UA"]["UiSupportVoluntary"] = "Підтримка добровільна. Повідомлення про помилки та поширення проєкту також допомагають.";
            Loc["UA"]["UiReview"] = "ПЕРЕВІРТЕ КОНФІГ (імпортуйте вихідний INI)";
            Loc["UA"]["UiUnsaved"] = "КОНФІГ НЕ ЗБЕРЕЖЕНО";
            Loc["UA"]["UiPreferenceFailed"] = "Вигляд не збережено";
            Loc["UA"]["UiWaiting"] = "Очікування підтвердженого стану дисплея";
            Loc["DE"]["UiSimple"] = "Einfach";
            Loc["DE"]["UiFull"] = "Vollmodus";
            Loc["DE"]["UiControls"] = "Steuerung";
            Loc["DE"]["UiSettings"] = "Einstellungen";
            Loc["DE"]["UiInfoShort"] = "Info";
            Loc["DE"]["UiInfo"] = "Info & Support";
            Loc["DE"]["UiForeground"] = "Erkanntes Profil";
            Loc["DE"]["UiRestore"] = "Farben zurück";
            Loc["DE"]["UiReset"] = "Regler zurück";
            Loc["DE"]["UiCopyDiagnostic"] = "Diagnose kopieren";
            Loc["DE"]["UiCopyFailed"] = "Zwischenablage nicht verfügbar";
            Loc["DE"]["UiSupportVoluntary"] = "Unterstützung ist freiwillig. Fehler melden und das Projekt teilen hilft auch.";
            Loc["DE"]["UiReview"] = "KONFIGURATION PRÜFEN (Original-INI importieren)";
            Loc["DE"]["UiUnsaved"] = "KONFIG NICHT GESPEICHERT";
            Loc["DE"]["UiPreferenceFailed"] = "Ansicht nicht gespeichert";
            Loc["DE"]["UiWaiting"] = "Warte auf bestätigten Anzeigestatus";
            Loc["FR"]["UiSimple"] = "Simple";
            Loc["FR"]["UiFull"] = "Mode complet";
            Loc["FR"]["UiControls"] = "Contrôles";
            Loc["FR"]["UiSettings"] = "Paramètres";
            Loc["FR"]["UiInfoShort"] = "Info";
            Loc["FR"]["UiInfo"] = "Info & soutien";
            Loc["FR"]["UiForeground"] = "Profil détecté";
            Loc["FR"]["UiRestore"] = "Rétablir couleurs";
            Loc["FR"]["UiReset"] = "Réinit. réglages";
            Loc["FR"]["UiCopyDiagnostic"] = "Copier le diagnostic";
            Loc["FR"]["UiCopyFailed"] = "Presse-papiers indisponible";
            Loc["FR"]["UiSupportVoluntary"] = "Le soutien est facultatif. Signaler les erreurs et partager le projet aide aussi.";
            Loc["FR"]["UiReview"] = "CONFIG À VÉRIFIER (importer INI original)";
            Loc["FR"]["UiUnsaved"] = "CONFIG NON ENREGISTRÉE";
            Loc["FR"]["UiPreferenceFailed"] = "Vue non enregistrée";
            Loc["FR"]["UiWaiting"] = "Attente de l’état matériel confirmé";
            Loc["ES"]["UiSimple"] = "Simple";
            Loc["ES"]["UiFull"] = "Modo completo";
            Loc["ES"]["UiControls"] = "Controles";
            Loc["ES"]["UiSettings"] = "Ajustes";
            Loc["ES"]["UiInfoShort"] = "Info";
            Loc["ES"]["UiInfo"] = "Info y apoyo";
            Loc["ES"]["UiForeground"] = "Perfil detectado";
            Loc["ES"]["UiRestore"] = "Restaurar colores";
            Loc["ES"]["UiReset"] = "Reiniciar ajustes";
            Loc["ES"]["UiCopyDiagnostic"] = "Copiar diagnóstico";
            Loc["ES"]["UiCopyFailed"] = "Portapapeles no disponible";
            Loc["ES"]["UiSupportVoluntary"] = "El apoyo es voluntario. Informar de errores y compartir el proyecto también ayuda.";
            Loc["ES"]["UiReview"] = "REVISAR CONFIG (importar INI original)";
            Loc["ES"]["UiUnsaved"] = "CONFIG NO GUARDADA";
            Loc["ES"]["UiPreferenceFailed"] = "Vista no guardada";
            Loc["ES"]["UiWaiting"] = "Esperando estado de pantalla verificado";
            Loc["PT"]["UiSimple"] = "Simples";
            Loc["PT"]["UiFull"] = "Modo completo";
            Loc["PT"]["UiControls"] = "Controlos";
            Loc["PT"]["UiSettings"] = "Definições";
            Loc["PT"]["UiInfoShort"] = "Info";
            Loc["PT"]["UiInfo"] = "Info e apoio";
            Loc["PT"]["UiForeground"] = "Perfil detetado";
            Loc["PT"]["UiRestore"] = "Restaurar cores";
            Loc["PT"]["UiReset"] = "Repor ajustes";
            Loc["PT"]["UiCopyDiagnostic"] = "Copiar diagnóstico";
            Loc["PT"]["UiCopyFailed"] = "Área de transferência indisponível";
            Loc["PT"]["UiSupportVoluntary"] = "O apoio é voluntário. Comunicar erros e partilhar o projeto também ajuda.";
            Loc["PT"]["UiReview"] = "REVER CONFIG (importar INI original)";
            Loc["PT"]["UiUnsaved"] = "CONFIG NÃO GUARDADA";
            Loc["PT"]["UiPreferenceFailed"] = "Vista não guardada";
            Loc["PT"]["UiWaiting"] = "A aguardar estado de ecrã verificado";
            Loc["PL"]["UiSimple"] = "Prosty";
            Loc["PL"]["UiFull"] = "Pełny tryb";
            Loc["PL"]["UiControls"] = "Sterowanie";
            Loc["PL"]["UiSettings"] = "Ustawienia";
            Loc["PL"]["UiInfoShort"] = "Info";
            Loc["PL"]["UiInfo"] = "Info i wsparcie";
            Loc["PL"]["UiForeground"] = "Wykryty profil";
            Loc["PL"]["UiRestore"] = "Przywróć kolory";
            Loc["PL"]["UiReset"] = "Reset suwaków";
            Loc["PL"]["UiCopyDiagnostic"] = "Kopiuj diagnostykę";
            Loc["PL"]["UiCopyFailed"] = "Schowek niedostępny";
            Loc["PL"]["UiSupportVoluntary"] = "Wsparcie jest dobrowolne. Zgłaszanie błędów i polecanie projektu również pomaga.";
            Loc["PL"]["UiReview"] = "SPRAWDŹ KONFIG (importuj oryginalny INI)";
            Loc["PL"]["UiUnsaved"] = "KONFIG NIEZAPISANY";
            Loc["PL"]["UiPreferenceFailed"] = "Widok niezapisany";
            Loc["PL"]["UiWaiting"] = "Oczekiwanie na potwierdzony stan ekranu";
            Loc["IT"]["UiSimple"] = "Semplice";
            Loc["IT"]["UiFull"] = "Modalità completa";
            Loc["IT"]["UiControls"] = "Controlli";
            Loc["IT"]["UiSettings"] = "Impostazioni";
            Loc["IT"]["UiInfoShort"] = "Info";
            Loc["IT"]["UiInfo"] = "Info e supporto";
            Loc["IT"]["UiForeground"] = "Profilo rilevato";
            Loc["IT"]["UiRestore"] = "Ripristina colori";
            Loc["IT"]["UiReset"] = "Reimposta cursori";
            Loc["IT"]["UiCopyDiagnostic"] = "Copia diagnostica";
            Loc["IT"]["UiCopyFailed"] = "Appunti non disponibili";
            Loc["IT"]["UiSupportVoluntary"] = "Il supporto è volontario. Segnalare errori e condividere il progetto aiuta anche.";
            Loc["IT"]["UiReview"] = "VERIFICA CONFIG (importa INI originale)";
            Loc["IT"]["UiUnsaved"] = "CONFIG NON SALVATA";
            Loc["IT"]["UiPreferenceFailed"] = "Vista non salvata";
            Loc["IT"]["UiWaiting"] = "Attesa dello stato display verificato";
            Loc["ZH"]["UiSimple"] = "简易";
            Loc["ZH"]["UiFull"] = "完整模式";
            Loc["ZH"]["UiControls"] = "控制";
            Loc["ZH"]["UiSettings"] = "设置";
            Loc["ZH"]["UiInfoShort"] = "信息";
            Loc["ZH"]["UiInfo"] = "信息与支持";
            Loc["ZH"]["UiForeground"] = "检测到的配置";
            Loc["ZH"]["UiRestore"] = "恢复颜色";
            Loc["ZH"]["UiReset"] = "重置滑块";
            Loc["ZH"]["UiCopyDiagnostic"] = "复制诊断信息";
            Loc["ZH"]["UiCopyFailed"] = "剪贴板不可用";
            Loc["ZH"]["UiSupportVoluntary"] = "支持是自愿的。反馈问题和分享项目也有帮助。";
            Loc["ZH"]["UiReview"] = "需要检查配置（导入原始 INI）";
            Loc["ZH"]["UiUnsaved"] = "配置未保存";
            Loc["ZH"]["UiPreferenceFailed"] = "界面首选项未保存";
            Loc["ZH"]["UiWaiting"] = "等待已验证的显示状态";
            Loc["JA"]["UiSimple"] = "簡易";
            Loc["JA"]["UiFull"] = "詳細モード";
            Loc["JA"]["UiControls"] = "操作";
            Loc["JA"]["UiSettings"] = "設定";
            Loc["JA"]["UiInfoShort"] = "情報";
            Loc["JA"]["UiInfo"] = "情報と支援";
            Loc["JA"]["UiForeground"] = "検出プロファイル";
            Loc["JA"]["UiRestore"] = "色を復元";
            Loc["JA"]["UiReset"] = "スライダー初期化";
            Loc["JA"]["UiCopyDiagnostic"] = "診断情報をコピー";
            Loc["JA"]["UiCopyFailed"] = "クリップボードを利用できません";
            Loc["JA"]["UiSupportVoluntary"] = "支援は任意です。不具合報告やプロジェクトの共有も助けになります。";
            Loc["JA"]["UiReview"] = "設定の確認が必要（元のINIを読み込む）";
            Loc["JA"]["UiUnsaved"] = "設定未保存";
            Loc["JA"]["UiPreferenceFailed"] = "表示設定未保存";
            Loc["JA"]["UiWaiting"] = "確認済みの画面状態を待機中";
            Loc["KO"]["UiSimple"] = "간단";
            Loc["KO"]["UiFull"] = "전체 모드";
            Loc["KO"]["UiControls"] = "제어";
            Loc["KO"]["UiSettings"] = "설정";
            Loc["KO"]["UiInfoShort"] = "정보";
            Loc["KO"]["UiInfo"] = "정보 및 지원";
            Loc["KO"]["UiForeground"] = "감지된 프로필";
            Loc["KO"]["UiRestore"] = "색상 복원";
            Loc["KO"]["UiReset"] = "슬라이더 초기화";
            Loc["KO"]["UiCopyDiagnostic"] = "진단 복사";
            Loc["KO"]["UiCopyFailed"] = "클립보드를 사용할 수 없음";
            Loc["KO"]["UiSupportVoluntary"] = "지원은 자발적입니다. 오류 제보와 프로젝트 공유도 도움이 됩니다.";
            Loc["KO"]["UiReview"] = "설정 확인 필요 (원본 INI 가져오기)";
            Loc["KO"]["UiUnsaved"] = "설정 저장 안 됨";
            Loc["KO"]["UiPreferenceFailed"] = "보기 설정 저장 안 됨";
            Loc["KO"]["UiWaiting"] = "확인된 화면 상태 대기 중";

            // Lifecycle and hotkey warnings.
            Loc["EN"]["HotkeyRecordPrompt"] = "Press a shortcut…";
            Loc["EN"]["S3NoExe"] = "Executable path unavailable or not supported. Select the EXE file.";
            Loc["EN"]["S3AmbiguousExe"] = "Multiple profiles use this executable. Resolve the duplicate profiles.";
            Loc["EN"]["HotkeyInvalid"] = "Invalid shortcut";
            Loc["EN"]["HotkeyDuplicate"] = "Duplicate shortcut";
            Loc["EN"]["HotkeyUnavailable"] = "Shortcut unavailable in Windows";
            Loc["EN"]["HotkeyReviewWarning"] = "Some shortcuts are inactive; check their warnings.";
            Loc["EN"]["HotkeyAllRegistered"] = "All shortcuts registered.";
            Loc["EN"]["S3InstanceUnavailable"] = "Another VisioNAT instance exists, but its window did not acknowledge the request. Check the tray, wait, or close it normally; no second instance was started.";
            Loc["EN"]["S3StartupFailed"] = "Autostart was not changed; check the existing Windows startup entry.";
            Loc["EN"]["S3ConfigRollback"] = "Configuration rollback could not be saved.";
            Loc["RU"]["HotkeyRecordPrompt"] = "Нажмите сочетание…";
            Loc["RU"]["S3NoExe"] = "Путь к приложению недоступен или не поддерживается. Выберите EXE-файл.";
            Loc["RU"]["S3AmbiguousExe"] = "Несколько профилей используют этот EXE. Устраните дубликаты.";
            Loc["RU"]["HotkeyInvalid"] = "Некорректное сочетание";
            Loc["RU"]["HotkeyDuplicate"] = "Дубликат сочетания";
            Loc["RU"]["HotkeyUnavailable"] = "Сочетание недоступно в Windows";
            Loc["RU"]["HotkeyReviewWarning"] = "Часть хоткеев неактивна; проверьте предупреждения.";
            Loc["RU"]["HotkeyAllRegistered"] = "Все хоткеи зарегистрированы.";
            Loc["RU"]["S3InstanceUnavailable"] = "VisioNAT уже запущен, но окно не подтвердило запрос. Проверьте трей, подождите или штатно закройте программу. Второй экземпляр не запущен.";
            Loc["RU"]["S3StartupFailed"] = "Автозапуск не изменён; проверьте существующую запись Windows.";
            Loc["RU"]["S3ConfigRollback"] = "Не удалось сохранить откат конфигурации.";
            Loc["UA"]["HotkeyRecordPrompt"] = "Натисніть сполучення…";
            Loc["UA"]["S3NoExe"] = "Шлях до програми недоступний або не підтримується. Виберіть EXE-файл.";
            Loc["UA"]["S3AmbiguousExe"] = "Кілька профілів використовують цей EXE. Усуньте дублікати.";
            Loc["UA"]["HotkeyInvalid"] = "Некоректне сполучення";
            Loc["UA"]["HotkeyDuplicate"] = "Дублікат сполучення";
            Loc["UA"]["HotkeyUnavailable"] = "Сполучення недоступне у Windows";
            Loc["UA"]["HotkeyReviewWarning"] = "Частина гарячих клавіш неактивна; перевірте попередження.";
            Loc["UA"]["HotkeyAllRegistered"] = "Усі гарячі клавіші зареєстровано.";
            Loc["UA"]["S3InstanceUnavailable"] = "VisioNAT вже запущено, але вікно не підтвердило запит. Перевірте трей, зачекайте або закрийте програму штатно. Другий екземпляр не запущено.";
            Loc["UA"]["S3StartupFailed"] = "Автозапуск не змінено; перевірте наявний запис Windows.";
            Loc["UA"]["S3ConfigRollback"] = "Не вдалося зберегти відкат конфігурації.";
            Loc["DE"]["HotkeyRecordPrompt"] = "Kürzel drücken…";
            Loc["DE"]["S3NoExe"] = "EXE-Pfad fehlt oder wird nicht unterstützt. EXE-Datei auswählen.";
            Loc["DE"]["S3AmbiguousExe"] = "Mehrere Profile nutzen diese EXE. Duplikate beheben.";
            Loc["DE"]["HotkeyInvalid"] = "Ungültige Tastenkombination";
            Loc["DE"]["HotkeyDuplicate"] = "Doppelte Tastenkombination";
            Loc["DE"]["HotkeyUnavailable"] = "Tastenkombination unter Windows nicht verfügbar";
            Loc["DE"]["HotkeyReviewWarning"] = "Einige Kürzel sind inaktiv; Warnungen prüfen.";
            Loc["DE"]["HotkeyAllRegistered"] = "Alle Kürzel registriert.";
            Loc["DE"]["S3InstanceUnavailable"] = "VisioNAT läuft bereits, aber das Fenster hat nicht geantwortet. Infobereich prüfen, warten oder die App normal schließen. Keine zweite Instanz gestartet.";
            Loc["DE"]["S3StartupFailed"] = "Autostart unverändert; vorhandenen Windows-Eintrag prüfen.";
            Loc["DE"]["S3ConfigRollback"] = "Konfigurationsrücknahme konnte nicht gespeichert werden.";
            Loc["FR"]["HotkeyRecordPrompt"] = "Appuyez sur les touches…";
            Loc["FR"]["S3NoExe"] = "Chemin EXE indisponible ou non pris en charge. Sélectionnez le fichier EXE.";
            Loc["FR"]["S3AmbiguousExe"] = "Plusieurs profils utilisent cet EXE. Corrigez les doublons.";
            Loc["FR"]["HotkeyInvalid"] = "Raccourci invalide";
            Loc["FR"]["HotkeyDuplicate"] = "Raccourci en double";
            Loc["FR"]["HotkeyUnavailable"] = "Raccourci indisponible sous Windows";
            Loc["FR"]["HotkeyReviewWarning"] = "Certains raccourcis sont inactifs ; vérifiez les alertes.";
            Loc["FR"]["HotkeyAllRegistered"] = "Tous les raccourcis sont enregistrés.";
            Loc["FR"]["S3InstanceUnavailable"] = "VisioNAT est déjà ouvert mais sa fenêtre ne répond pas. Vérifiez la zone de notification, patientez ou fermez-le normalement. Aucune seconde instance lancée.";
            Loc["FR"]["S3StartupFailed"] = "Démarrage automatique inchangé ; vérifiez l’entrée Windows existante.";
            Loc["FR"]["S3ConfigRollback"] = "Impossible d’enregistrer la restauration de la configuration.";
            Loc["ES"]["HotkeyRecordPrompt"] = "Pulse un atajo…";
            Loc["ES"]["S3NoExe"] = "Ruta EXE no disponible o incompatible. Seleccione el archivo EXE.";
            Loc["ES"]["S3AmbiguousExe"] = "Varios perfiles usan este EXE. Resuelva los duplicados.";
            Loc["ES"]["HotkeyInvalid"] = "Atajo no válido";
            Loc["ES"]["HotkeyDuplicate"] = "Atajo duplicado";
            Loc["ES"]["HotkeyUnavailable"] = "Atajo no disponible en Windows";
            Loc["ES"]["HotkeyReviewWarning"] = "Hay atajos inactivos; revise los avisos.";
            Loc["ES"]["HotkeyAllRegistered"] = "Todos los atajos registrados.";
            Loc["ES"]["S3InstanceUnavailable"] = "VisioNAT ya está en ejecución, pero su ventana no respondió. Revise la bandeja, espere o cierre la aplicación normalmente. No se inició otra instancia.";
            Loc["ES"]["S3StartupFailed"] = "Inicio automático sin cambios; revise la entrada existente de Windows.";
            Loc["ES"]["S3ConfigRollback"] = "No se pudo guardar la reversión de la configuración.";
            Loc["PT"]["HotkeyRecordPrompt"] = "Prima um atalho…";
            Loc["PT"]["S3NoExe"] = "Caminho EXE indisponível ou incompatível. Selecione o ficheiro EXE.";
            Loc["PT"]["S3AmbiguousExe"] = "Vários perfis usam este EXE. Resolva os duplicados.";
            Loc["PT"]["HotkeyInvalid"] = "Atalho inválido";
            Loc["PT"]["HotkeyDuplicate"] = "Atalho duplicado";
            Loc["PT"]["HotkeyUnavailable"] = "Atalho indisponível no Windows";
            Loc["PT"]["HotkeyReviewWarning"] = "Há atalhos inativos; verifique os avisos.";
            Loc["PT"]["HotkeyAllRegistered"] = "Todos os atalhos registados.";
            Loc["PT"]["S3InstanceUnavailable"] = "O VisioNAT já está em execução, mas a janela não respondeu. Verifique a área de notificação, aguarde ou feche a aplicação normalmente. Nenhuma segunda instância iniciada.";
            Loc["PT"]["S3StartupFailed"] = "Arranque automático inalterado; verifique a entrada existente do Windows.";
            Loc["PT"]["S3ConfigRollback"] = "Não foi possível guardar a reversão da configuração.";
            Loc["PL"]["HotkeyRecordPrompt"] = "Naciśnij skrót…";
            Loc["PL"]["S3NoExe"] = "Ścieżka EXE niedostępna lub nieobsługiwana. Wybierz plik EXE.";
            Loc["PL"]["S3AmbiguousExe"] = "Kilka profili używa tego EXE. Usuń duplikaty.";
            Loc["PL"]["HotkeyInvalid"] = "Nieprawidłowy skrót";
            Loc["PL"]["HotkeyDuplicate"] = "Powielony skrót";
            Loc["PL"]["HotkeyUnavailable"] = "Skrót niedostępny w Windows";
            Loc["PL"]["HotkeyReviewWarning"] = "Niektóre skróty są nieaktywne; sprawdź ostrzeżenia.";
            Loc["PL"]["HotkeyAllRegistered"] = "Wszystkie skróty zarejestrowano.";
            Loc["PL"]["S3InstanceUnavailable"] = "VisioNAT już działa, ale okno nie odpowiedziało. Sprawdź zasobnik, poczekaj lub zamknij program normalnie. Nie uruchomiono drugiej instancji.";
            Loc["PL"]["S3StartupFailed"] = "Autostart bez zmian; sprawdź istniejący wpis Windows.";
            Loc["PL"]["S3ConfigRollback"] = "Nie udało się zapisać cofnięcia konfiguracji.";
            Loc["IT"]["HotkeyRecordPrompt"] = "Premi un tasto…";
            Loc["IT"]["S3NoExe"] = "Percorso EXE non disponibile o non supportato. Seleziona il file EXE.";
            Loc["IT"]["S3AmbiguousExe"] = "Più profili usano questo EXE. Risolvi i duplicati.";
            Loc["IT"]["HotkeyInvalid"] = "Scorciatoia non valida";
            Loc["IT"]["HotkeyDuplicate"] = "Scorciatoia duplicata";
            Loc["IT"]["HotkeyUnavailable"] = "Scorciatoia non disponibile in Windows";
            Loc["IT"]["HotkeyReviewWarning"] = "Alcune scorciatoie sono inattive; verifica gli avvisi.";
            Loc["IT"]["HotkeyAllRegistered"] = "Tutte le scorciatoie registrate.";
            Loc["IT"]["S3InstanceUnavailable"] = "VisioNAT è già in esecuzione, ma la finestra non ha risposto. Controlla l’area di notifica, attendi o chiudi normalmente l’app. Nessuna seconda istanza avviata.";
            Loc["IT"]["S3StartupFailed"] = "Avvio automatico invariato; verifica la voce Windows esistente.";
            Loc["IT"]["S3ConfigRollback"] = "Impossibile salvare il ripristino della configurazione.";
            Loc["ZH"]["HotkeyRecordPrompt"] = "按下快捷键…";
            Loc["ZH"]["S3NoExe"] = "无法获取或不支持 EXE 路径，请选择 EXE 文件。";
            Loc["ZH"]["S3AmbiguousExe"] = "多个配置使用此 EXE，请处理重复配置。";
            Loc["ZH"]["HotkeyInvalid"] = "无效快捷键";
            Loc["ZH"]["HotkeyDuplicate"] = "重复快捷键";
            Loc["ZH"]["HotkeyUnavailable"] = "Windows 中快捷键不可用";
            Loc["ZH"]["HotkeyReviewWarning"] = "部分快捷键未启用，请查看警告。";
            Loc["ZH"]["HotkeyAllRegistered"] = "所有快捷键已注册。";
            Loc["ZH"]["S3InstanceUnavailable"] = "VisioNAT 已在运行，但窗口未确认请求。请检查通知区域、等待或正常关闭程序。未启动第二个实例。";
            Loc["ZH"]["S3StartupFailed"] = "自动启动未更改；请检查 Windows 现有启动项。";
            Loc["ZH"]["S3ConfigRollback"] = "无法保存配置回退。";
            Loc["JA"]["HotkeyRecordPrompt"] = "キーを押す…";
            Loc["JA"]["S3NoExe"] = "EXE のパスを取得できないか、未対応です。EXE ファイルを選択してください。";
            Loc["JA"]["S3AmbiguousExe"] = "複数のプロファイルがこの EXE を使用しています。重複を解消してください。";
            Loc["JA"]["HotkeyInvalid"] = "無効なショートカット";
            Loc["JA"]["HotkeyDuplicate"] = "重複したショートカット";
            Loc["JA"]["HotkeyUnavailable"] = "Windows で利用できないショートカット";
            Loc["JA"]["HotkeyReviewWarning"] = "一部のショートカットが無効です。警告を確認してください。";
            Loc["JA"]["HotkeyAllRegistered"] = "すべてのショートカットを登録しました。";
            Loc["JA"]["S3InstanceUnavailable"] = "VisioNAT は起動済みですが、ウィンドウが応答しません。通知領域を確認するか、待機または通常終了してください。2 つ目のインスタンスは起動していません。";
            Loc["JA"]["S3StartupFailed"] = "自動起動は変更されていません。Windows の既存の起動項目を確認してください。";
            Loc["JA"]["S3ConfigRollback"] = "設定のロールバックを保存できませんでした。";
            Loc["KO"]["HotkeyRecordPrompt"] = "단축키 누르기…";
            Loc["KO"]["S3NoExe"] = "EXE 경로를 확인할 수 없거나 지원하지 않습니다. EXE 파일을 선택하세요.";
            Loc["KO"]["S3AmbiguousExe"] = "여러 프로필이 이 EXE를 사용합니다. 중복을 해결하세요.";
            Loc["KO"]["HotkeyInvalid"] = "잘못된 단축키";
            Loc["KO"]["HotkeyDuplicate"] = "중복 단축키";
            Loc["KO"]["HotkeyUnavailable"] = "Windows에서 사용할 수 없는 단축키";
            Loc["KO"]["HotkeyReviewWarning"] = "일부 단축키가 비활성화되었습니다. 경고를 확인하세요.";
            Loc["KO"]["HotkeyAllRegistered"] = "모든 단축키가 등록되었습니다.";
            Loc["KO"]["S3InstanceUnavailable"] = "VisioNAT가 이미 실행 중이지만 창이 응답하지 않았습니다. 알림 영역을 확인하거나 기다리거나 정상적으로 종료하세요. 두 번째 인스턴스는 시작하지 않았습니다.";
            Loc["KO"]["S3StartupFailed"] = "자동 시작이 변경되지 않았습니다. 기존 Windows 시작 항목을 확인하세요.";
            Loc["KO"]["S3ConfigRollback"] = "설정 되돌리기를 저장하지 못했습니다.";
            // Safety-critical final workflow and accessible action names.
            Loc["EN"]["A11yToggleAction"] = "Toggle";
            Loc["EN"]["A11yLanguage"] = "Language";
            Loc["EN"]["A11yMinimize"] = "Minimize to tray";
            Loc["EN"]["StatusMasterOffPreview"] = "Master OFF • Preview only (hardware unaffected)";
            Loc["EN"]["StatusSaveFailed"] = "Configuration write failed; changes not saved";
            Loc["EN"]["StatusEnableFailed"] = "Cannot enable until settings are saved";
            Loc["EN"]["ImportRestoringFirst"] = "Restoring colors before importing configuration…";
            Loc["EN"]["ImportConfirmQuestion"] = "Replace configuration with {0} profiles? Colors will be restored first. Master will remain OFF and startup settings will be preserved.";
            Loc["EN"]["ImportRestoreFailed"] = "Import cancelled; color restoration pending. Existing file unchanged.";
            Loc["EN"]["ImportCommitFailed"] = "Import could not be committed. Existing file retained.";
            Loc["EN"]["ExitRestoreTimeout"] = "The display driver has not finished restoring colors. Exit anyway? Recovery evidence will be retained; restoration is NOT confirmed. Choose No to keep waiting.";
            Loc["EN"]["StatusDriverBusy"] = "Display driver still busy; waiting for restoration. Exit again for options.";
            Loc["EN"]["ImportExistingKept"] = "Existing configuration was not modified.";
            Loc["EN"]["ImportMigrationNotice"] = "Legacy migration (original bytes will be archived before commit):";
            Loc["RU"]["A11yToggleAction"] = "Переключить";
            Loc["RU"]["A11yLanguage"] = "Язык";
            Loc["RU"]["A11yMinimize"] = "Свернуть в трей";
            Loc["RU"]["StatusMasterOffPreview"] = "Мастер ВЫКЛ • Только предпросмотр, монитор не изменяется";
            Loc["RU"]["StatusSaveFailed"] = "Не удалось записать конфигурацию; изменения не сохранены";
            Loc["RU"]["StatusEnableFailed"] = "Включение возможно только после сохранения настроек";
            Loc["RU"]["ImportRestoringFirst"] = "Восстановление цветов перед импортом…";
            Loc["RU"]["ImportConfirmQuestion"] = "Заменить конфигурацию на {0} профилей? Сначала цвета будут восстановлены. Мастер останется ВЫКЛ; настройки автозапуска сохранятся.";
            Loc["RU"]["ImportRestoreFailed"] = "Импорт отменён: восстановление цветов не завершено. Исходный файл не изменён.";
            Loc["RU"]["ImportCommitFailed"] = "Не удалось сохранить импорт. Исходный файл сохранён.";
            Loc["RU"]["ExitRestoreTimeout"] = "Драйвер ещё не завершил восстановление цветов. Всё равно выйти? Данные восстановления останутся, возврат цветов НЕ подтверждён. Нажмите «Нет», чтобы ждать дальше.";
            Loc["RU"]["StatusDriverBusy"] = "Драйвер занят; ожидаем восстановления. Повторите выход для выбора действия.";
            Loc["RU"]["ImportExistingKept"] = "Исходная конфигурация не изменена.";
            Loc["RU"]["ImportMigrationNotice"] = "Миграция старого формата (исходные байты будут архивированы до записи):";
            Loc["UA"]["A11yToggleAction"] = "Перемкнути";
            Loc["UA"]["A11yLanguage"] = "Мова";
            Loc["UA"]["A11yMinimize"] = "Згорнути в трей";
            Loc["UA"]["StatusMasterOffPreview"] = "Майстер ВИМК • Лише перегляд, монітор не змінюється";
            Loc["UA"]["StatusSaveFailed"] = "Не вдалося записати конфігурацію; зміни не збережено";
            Loc["UA"]["StatusEnableFailed"] = "Увімкнення можливе лише після збереження налаштувань";
            Loc["UA"]["ImportRestoringFirst"] = "Відновлення кольорів перед імпортом…";
            Loc["UA"]["ImportConfirmQuestion"] = "Замінити конфігурацію на {0} профілів? Спочатку буде відновлено кольори. Майстер залишиться ВИМК; налаштування автозапуску збережуться.";
            Loc["UA"]["ImportRestoreFailed"] = "Імпорт скасовано: відновлення кольорів не завершено. Початковий файл не змінено.";
            Loc["UA"]["ImportCommitFailed"] = "Не вдалося зберегти імпорт. Початковий файл збережено.";
            Loc["UA"]["ExitRestoreTimeout"] = "Драйвер ще не завершив відновлення кольорів. Все одно вийти? Дані відновлення збережуться; відновлення НЕ підтверджено. Натисніть «Ні», щоб чекати далі.";
            Loc["UA"]["StatusDriverBusy"] = "Драйвер зайнятий; очікуємо відновлення. Повторіть вихід для вибору дії.";
            Loc["UA"]["ImportExistingKept"] = "Початкову конфігурацію не змінено.";
            Loc["UA"]["ImportMigrationNotice"] = "Міграція старого формату (початкові байти буде архівовано до запису):";
            Loc["DE"]["A11yToggleAction"] = "Umschalten";
            Loc["DE"]["A11yLanguage"] = "Sprache";
            Loc["DE"]["A11yMinimize"] = "In Infobereich minimieren";
            Loc["DE"]["StatusMasterOffPreview"] = "Master AUS • Nur Vorschau, keine Hardwareänderung";
            Loc["DE"]["StatusSaveFailed"] = "Konfiguration konnte nicht gespeichert werden";
            Loc["DE"]["StatusEnableFailed"] = "Erst nach dem Speichern aktivierbar";
            Loc["DE"]["ImportRestoringFirst"] = "Farben werden vor dem Import wiederhergestellt…";
            Loc["DE"]["ImportConfirmQuestion"] = "Konfiguration durch {0} Profile ersetzen? Zuerst werden die Farben wiederhergestellt. Master bleibt AUS; Autostart bleibt unverändert.";
            Loc["DE"]["ImportRestoreFailed"] = "Import abgebrochen: Farbwiederherstellung steht aus. Ursprungsdatei unverändert.";
            Loc["DE"]["ImportCommitFailed"] = "Import konnte nicht gespeichert werden. Ursprungsdatei bleibt erhalten.";
            Loc["DE"]["ExitRestoreTimeout"] = "Der Grafiktreiber hat die Farbwiederherstellung noch nicht beendet. Trotzdem beenden? Wiederherstellungsdaten bleiben erhalten; Wiederherstellung NICHT bestätigt. Nein wählen, um weiter zu warten.";
            Loc["DE"]["StatusDriverBusy"] = "Treiber beschäftigt; warte auf Wiederherstellung. Erneut beenden für Optionen.";
            Loc["DE"]["ImportExistingKept"] = "Bestehende Konfiguration unverändert.";
            Loc["DE"]["ImportMigrationNotice"] = "Migration alter Konfiguration (Originaldaten werden vor dem Speichern archiviert):";
            Loc["FR"]["A11yToggleAction"] = "Basculer";
            Loc["FR"]["A11yLanguage"] = "Langue";
            Loc["FR"]["A11yMinimize"] = "Réduire dans la zone de notification";
            Loc["FR"]["StatusMasterOffPreview"] = "Maître ARRÊT • Aperçu seul, matériel inchangé";
            Loc["FR"]["StatusSaveFailed"] = "Échec de l’enregistrement de la configuration";
            Loc["FR"]["StatusEnableFailed"] = "Activation possible après enregistrement des paramètres";
            Loc["FR"]["ImportRestoringFirst"] = "Restauration des couleurs avant importation…";
            Loc["FR"]["ImportConfirmQuestion"] = "Remplacer la configuration par {0} profils ? Les couleurs seront restaurées d’abord. Le mode maître restera désactivé et le démarrage automatique sera conservé.";
            Loc["FR"]["ImportRestoreFailed"] = "Import annulé : restauration des couleurs en attente. Fichier initial inchangé.";
            Loc["FR"]["ImportCommitFailed"] = "Impossible de valider l’import. Fichier initial conservé.";
            Loc["FR"]["ExitRestoreTimeout"] = "Le pilote graphique n’a pas terminé la restauration. Quitter quand même ? Les données de récupération seront conservées ; restauration NON confirmée. Choisissez Non pour attendre.";
            Loc["FR"]["StatusDriverBusy"] = "Pilote occupé ; restauration en attente. Quittez à nouveau pour les options.";
            Loc["FR"]["ImportExistingKept"] = "Configuration existante inchangée.";
            Loc["FR"]["ImportMigrationNotice"] = "Migration ancienne (octets originaux archivés avant enregistrement) :";
            Loc["ES"]["A11yToggleAction"] = "Alternar";
            Loc["ES"]["A11yLanguage"] = "Idioma";
            Loc["ES"]["A11yMinimize"] = "Minimizar al área de notificación";
            Loc["ES"]["StatusMasterOffPreview"] = "Maestro DESACTIVADO • Solo vista previa, hardware sin cambios";
            Loc["ES"]["StatusSaveFailed"] = "No se pudo guardar la configuración";
            Loc["ES"]["StatusEnableFailed"] = "Guarda los ajustes antes de activar";
            Loc["ES"]["ImportRestoringFirst"] = "Restaurando colores antes de importar…";
            Loc["ES"]["ImportConfirmQuestion"] = "¿Sustituir la configuración por {0} perfiles? Primero se restaurarán los colores. El modo maestro seguirá desactivado y se conservará el inicio automático.";
            Loc["ES"]["ImportRestoreFailed"] = "Importación cancelada: restauración pendiente. Archivo original intacto.";
            Loc["ES"]["ImportCommitFailed"] = "No se pudo guardar la importación. Archivo original conservado.";
            Loc["ES"]["ExitRestoreTimeout"] = "El controlador aún no ha restaurado los colores. ¿Salir de todos modos? Se conservarán los datos de recuperación; restauración NO confirmada. Pulsa No para esperar.";
            Loc["ES"]["StatusDriverBusy"] = "Controlador ocupado; esperando restauración. Vuelve a salir para ver opciones.";
            Loc["ES"]["ImportExistingKept"] = "Configuración existente intacta.";
            Loc["ES"]["ImportMigrationNotice"] = "Migración antigua (datos originales archivados antes de guardar):";
            Loc["PT"]["A11yToggleAction"] = "Alternar";
            Loc["PT"]["A11yLanguage"] = "Idioma";
            Loc["PT"]["A11yMinimize"] = "Minimizar para a área de notificação";
            Loc["PT"]["StatusMasterOffPreview"] = "Mestre DESLIGADO • Só pré-visualização, hardware intacto";
            Loc["PT"]["StatusSaveFailed"] = "Não foi possível guardar a configuração";
            Loc["PT"]["StatusEnableFailed"] = "Guarde as definições antes de ativar";
            Loc["PT"]["ImportRestoringFirst"] = "A restaurar cores antes de importar…";
            Loc["PT"]["ImportConfirmQuestion"] = "Substituir a configuração por {0} perfis? As cores serão restauradas primeiro. O modo mestre ficará desligado e o arranque automático será preservado.";
            Loc["PT"]["ImportRestoreFailed"] = "Importação cancelada: restauro pendente. Ficheiro original intacto.";
            Loc["PT"]["ImportCommitFailed"] = "Não foi possível guardar a importação. Ficheiro original preservado.";
            Loc["PT"]["ExitRestoreTimeout"] = "O controlador ainda não restaurou as cores. Sair mesmo assim? Os dados de recuperação serão preservados; restauro NÃO confirmado. Escolha Não para esperar.";
            Loc["PT"]["StatusDriverBusy"] = "Controlador ocupado; a aguardar restauro. Saia novamente para ver opções.";
            Loc["PT"]["ImportExistingKept"] = "Configuração existente intacta.";
            Loc["PT"]["ImportMigrationNotice"] = "Migração antiga (dados originais arquivados antes de guardar):";
            Loc["PL"]["A11yToggleAction"] = "Przełącz";
            Loc["PL"]["A11yLanguage"] = "Język";
            Loc["PL"]["A11yMinimize"] = "Minimalizuj do zasobnika";
            Loc["PL"]["StatusMasterOffPreview"] = "Master WYŁ. • Tylko podgląd, sprzęt bez zmian";
            Loc["PL"]["StatusSaveFailed"] = "Nie udało się zapisać konfiguracji";
            Loc["PL"]["StatusEnableFailed"] = "Zapisz ustawienia przed włączeniem";
            Loc["PL"]["ImportRestoringFirst"] = "Przywracanie kolorów przed importem…";
            Loc["PL"]["ImportConfirmQuestion"] = "Zastąpić konfigurację przez {0} profili? Najpierw przywrócimy kolory. Master pozostanie wyłączony, autostart bez zmian.";
            Loc["PL"]["ImportRestoreFailed"] = "Import anulowany: przywracanie kolorów trwa. Plik bez zmian.";
            Loc["PL"]["ImportCommitFailed"] = "Nie udało się zapisać importu. Plik oryginalny zachowany.";
            Loc["PL"]["ExitRestoreTimeout"] = "Sterownik nie zakończył przywracania kolorów. Mimo to wyjść? Dane odzyskiwania pozostaną; przywracanie NIEPOTWIERDZONE. Wybierz Nie, aby czekać.";
            Loc["PL"]["StatusDriverBusy"] = "Sterownik zajęty; oczekiwanie na przywrócenie. Ponów wyjście, aby zobaczyć opcje.";
            Loc["PL"]["ImportExistingKept"] = "Istniejąca konfiguracja bez zmian.";
            Loc["PL"]["ImportMigrationNotice"] = "Migracja starego formatu (oryginalne dane zostaną zarchiwizowane przed zapisem):";
            Loc["IT"]["A11yToggleAction"] = "Attiva/disattiva";
            Loc["IT"]["A11yLanguage"] = "Lingua";
            Loc["IT"]["A11yMinimize"] = "Riduci nell’area di notifica";
            Loc["IT"]["StatusMasterOffPreview"] = "Master DISATTIVATO • Solo anteprima, hardware invariato";
            Loc["IT"]["StatusSaveFailed"] = "Impossibile salvare la configurazione";
            Loc["IT"]["StatusEnableFailed"] = "Salva le impostazioni prima di attivare";
            Loc["IT"]["ImportRestoringFirst"] = "Ripristino colori prima dell’importazione…";
            Loc["IT"]["ImportConfirmQuestion"] = "Sostituire la configurazione con {0} profili? Prima saranno ripristinati i colori. Master resterà disattivato e l’avvio automatico sarà conservato.";
            Loc["IT"]["ImportRestoreFailed"] = "Importazione annullata: ripristino in attesa. File originale invariato.";
            Loc["IT"]["ImportCommitFailed"] = "Impossibile salvare l’importazione. File originale conservato.";
            Loc["IT"]["ExitRestoreTimeout"] = "Il driver non ha finito di ripristinare i colori. Uscire comunque? I dati di recupero saranno conservati; ripristino NON confermato. Scegli No per attendere.";
            Loc["IT"]["StatusDriverBusy"] = "Driver occupato; in attesa del ripristino. Esci di nuovo per le opzioni.";
            Loc["IT"]["ImportExistingKept"] = "Configurazione esistente invariata.";
            Loc["IT"]["ImportMigrationNotice"] = "Migrazione precedente (dati originali archiviati prima del salvataggio):";
            Loc["ZH"]["A11yToggleAction"] = "切换";
            Loc["ZH"]["A11yLanguage"] = "语言";
            Loc["ZH"]["A11yMinimize"] = "最小化到托盘";
            Loc["ZH"]["StatusMasterOffPreview"] = "主开关关闭 • 仅预览，不修改硬件";
            Loc["ZH"]["StatusSaveFailed"] = "配置写入失败，未保存更改";
            Loc["ZH"]["StatusEnableFailed"] = "保存设置后才能启用";
            Loc["ZH"]["ImportRestoringFirst"] = "导入配置前正在恢复颜色…";
            Loc["ZH"]["ImportConfirmQuestion"] = "用 {0} 个配置替换当前配置？将先恢复颜色。主开关保持关闭，保留自启动设置。";
            Loc["ZH"]["ImportRestoreFailed"] = "导入取消：颜色恢复尚未完成。原文件未修改。";
            Loc["ZH"]["ImportCommitFailed"] = "无法保存导入。保留原文件。";
            Loc["ZH"]["ExitRestoreTimeout"] = "显示驱动尚未完成颜色恢复。仍要退出吗？将保留恢复数据；恢复尚未确认。选择“否”继续等待。";
            Loc["ZH"]["StatusDriverBusy"] = "驱动正忙，等待恢复。再次退出可查看选项。";
            Loc["ZH"]["ImportExistingKept"] = "原配置未修改。";
            Loc["ZH"]["ImportMigrationNotice"] = "旧版迁移（保存前将归档原始字节）：";
            Loc["JA"]["A11yToggleAction"] = "切り替え";
            Loc["JA"]["A11yLanguage"] = "言語";
            Loc["JA"]["A11yMinimize"] = "トレイに最小化";
            Loc["JA"]["StatusMasterOffPreview"] = "マスター OFF • プレビューのみ、ハードウェア変更なし";
            Loc["JA"]["StatusSaveFailed"] = "設定の保存に失敗しました";
            Loc["JA"]["StatusEnableFailed"] = "設定を保存してから有効にしてください";
            Loc["JA"]["ImportRestoringFirst"] = "設定のインポート前に色を復元中…";
            Loc["JA"]["ImportConfirmQuestion"] = "設定を {0} 個のプロファイルで置き換えますか？先に色を復元します。マスターは OFF のまま、自動起動設定は維持されます。";
            Loc["JA"]["ImportRestoreFailed"] = "色の復元が未完了のためインポートを中止しました。元のファイルに変更はありません。";
            Loc["JA"]["ImportCommitFailed"] = "インポートを保存できませんでした。元のファイルを保持しました。";
            Loc["JA"]["ExitRestoreTimeout"] = "ドライバーによる色の復元が完了していません。終了しますか？復元データは保持されますが、復元は未確認です。「いいえ」で待機します。";
            Loc["JA"]["StatusDriverBusy"] = "ドライバー処理中、復元を待機しています。再度終了操作で選択肢を表示します。";
            Loc["JA"]["ImportExistingKept"] = "既存の設定は変更されていません。";
            Loc["JA"]["ImportMigrationNotice"] = "旧形式の移行（保存前に元のバイトを保管）：";
            Loc["KO"]["A11yToggleAction"] = "전환";
            Loc["KO"]["A11yLanguage"] = "언어";
            Loc["KO"]["A11yMinimize"] = "트레이로 최소화";
            Loc["KO"]["StatusMasterOffPreview"] = "마스터 꺼짐 • 미리 보기만, 하드웨어 변경 없음";
            Loc["KO"]["StatusSaveFailed"] = "설정 저장 실패; 변경 사항이 저장되지 않음";
            Loc["KO"]["StatusEnableFailed"] = "설정을 저장해야 활성화할 수 있습니다";
            Loc["KO"]["ImportRestoringFirst"] = "가져오기 전 색상 복원 중…";
            Loc["KO"]["ImportConfirmQuestion"] = "설정을 프로필 {0}개로 바꿀까요? 먼저 색상을 복원합니다. 마스터는 꺼진 상태로 유지되며 자동 시작 설정은 보존됩니다.";
            Loc["KO"]["ImportRestoreFailed"] = "색상 복원이 끝나지 않아 가져오기를 취소했습니다. 원본 파일은 변경되지 않았습니다.";
            Loc["KO"]["ImportCommitFailed"] = "가져오기를 저장할 수 없습니다. 원본 파일은 보존됩니다.";
            Loc["KO"]["ExitRestoreTimeout"] = "드라이버가 색상 복원을 완료하지 못했습니다. 그래도 종료할까요? 복구 데이터는 보존되지만 복원은 확인되지 않았습니다. 계속 기다리려면 아니요를 선택하세요.";
            Loc["KO"]["StatusDriverBusy"] = "드라이버가 사용 중입니다. 복원을 기다리는 중입니다. 종료를 다시 선택하면 옵션이 표시됩니다.";
            Loc["KO"]["ImportExistingKept"] = "기존 설정은 변경되지 않았습니다.";
            Loc["KO"]["ImportMigrationNotice"] = "이전 형식 이전(저장하기 전에 원본 바이트 보관):";
            InitPolishStrings();
        }

        private static void InitPolishStrings()
        {
            Action<string, string, string, string, string, string, string, string, string, string, string, string, string> add =
                delegate(string k, string en, string ru, string ua, string de, string fr, string es, string pt, string pl, string it, string zh, string ja, string ko)
                {
                    Loc["EN"][k] = en; Loc["RU"][k] = ru; Loc["UA"][k] = ua; Loc["DE"][k] = de;
                    Loc["FR"][k] = fr; Loc["ES"][k] = es; Loc["PT"][k] = pt; Loc["PL"][k] = pl;
                    Loc["IT"][k] = it; Loc["ZH"][k] = zh; Loc["JA"][k] = ja; Loc["KO"][k] = ko;
                };

            add("AudioVolShort", "Vol:", "Громк.:", "Гучн.:", "Lautst.:", "Vol.:", "Vol.:", "Vol.:", "Głośn.:", "Vol.:", "音量:", "音量:", "음량:");
            add("StatusRestoringCal",
                "Restoring calibration...", "Восстановление калибровки...", "Відновлення калібрування...", "Kalibrierung wird wiederhergestellt...",
                "Restauration de l’étalonnage...", "Restaurando calibración...", "A restaurar calibração...", "Przywracanie kalibracji...",
                "Ripristino calibrazione...", "正在恢复校准...", "キャリブレーションを復元中...", "보정 복원 중...");
            add("StatusApplyingLut",
                "Applying hardware LUT...", "Применение аппаратной LUT...", "Застосування апаратної LUT...", "Hardware-LUT wird angewendet...",
                "Application de la LUT matérielle...", "Aplicando LUT de hardware...", "A aplicar LUT de hardware...", "Stosowanie sprzętowej LUT...",
                "Applicazione LUT hardware...", "正在应用硬件 LUT...", "ハードウェア LUT を適用中...", "하드웨어 LUT 적용 중...");
            add("StatusActiveWinCancel",
                "Active window selection cancelled.", "Выбор активного окна отменён.", "Вибір активного вікна скасовано.", "Auswahl des aktiven Fensters abgebrochen.",
                "Sélection de la fenêtre active annulée.", "Selección de ventana activa cancelada.", "Seleção da janela ativa cancelada.", "Anulowano wybór aktywnego okna.",
                "Selezione finestra attiva annullata.", "已取消活动窗口选择。", "アクティブウィンドウの選択をキャンセルしました。", "활성 창 선택이 취소되었습니다.");
            add("StatusActiveWinPrompt",
                "Switch to your target game window within 3 seconds...", "Переключитесь на окно игры в течение 3 секунд...", "Перемкніться на вікно гри протягом 3 секунд...", "Innerhalb von 3 Sekunden zum Spielfenster wechseln...",
                "Basculez vers le jeu cible dans les 3 secondes...", "Cambia a la ventana del juego en 3 segundos...", "Mude para a janela do jogo em 3 segundos...", "Przełącz na okno gry w ciągu 3 sekund...",
                "Passa alla finestra del gioco entro 3 secondi...", "请在 3 秒内切换到目标游戏窗口...", "3秒以内に対象のゲームウィンドウへ切り替えてください...", "3초 이내에 대상 게임 창으로 전환하세요...");
            add("StatusActiveWinExpired",
                "Selection expired: VisioNAT or desktop was focused.", "Время выбора истекло: был активен VisioNAT или рабочий стол.", "Час вибору вичерпано: активним був VisioNAT або робочий стіл.", "Auswahl abgelaufen: VisioNAT oder Desktop war aktiv.",
                "Sélection expirée : VisioNAT ou le bureau était actif.", "Selección caducada: VisioNAT o el escritorio estaba activo.", "Seleção expirada: VisioNAT ou ambiente de trabalho ativo.", "Wybór wygasł: aktywny był VisioNAT lub pulpit.",
                "Selezione scaduta: VisioNAT o desktop attivo.", "选择超时：焦点仍在 VisioNAT 或桌面。", "選択期限切れ：VisioNAT またはデスクトップが選択されていました。", "선택 시간 초과: VisioNAT 또는 바탕 화면이 활성화되어 있었습니다.");
            add("StatusScanningGames",
                "Scanning libraries for games in background...", "Фоновый поиск игр в библиотеках...", "Фоновий пошук ігор у бібліотеках...", "Spielebibliotheken werden im Hintergrund durchsucht...",
                "Analyse des bibliothèques de jeux en arrière-plan...", "Buscando juegos en bibliotecas en segundo plano...", "A procurar jogos nas bibliotecas em segundo plano...", "Skanowanie bibliotek gier w tle...",
                "Ricerca giochi nelle librerie in background...", "正在后台扫描游戏库...", "バックグラウンドでゲームライブラリをスキャン中...", "백그라운드에서 게임 라이브러리 검색 중...");
            add("StatusPresetSaved",
                "✓ Preset '{0}' saved!", "✓ Пресет «{0}» сохранён!", "✓ Пресет «{0}» збережено!", "✓ Profil «{0}» gespeichert!",
                "✓ Préréglage « {0} » enregistré !", "✓ Preajuste «{0}» guardado.", "✓ Predefinição '{0}' guardada!", "✓ Zapisano profil „{0}”!",
                "✓ Preset «{0}» salvato!", "✓ 预设“{0}”已保存！", "✓ プリセット「{0}」を保存しました！", "✓ '{0}' 프리셋이 저장되었습니다!");
            add("StatusPresetCreated",
                "Preset '{0}' created!", "Пресет «{0}» создан!", "Пресет «{0}» створено!", "Profil «{0}» erstellt!",
                "Préréglage « {0} » créé !", "Preajuste «{0}» creado.", "Predefinição '{0}' criada!", "Utworzono profil „{0}”!",
                "Preset «{0}» creato!", "已创建预设“{0}”！", "プリセット「{0}」を作成しました！", "'{0}' 프리셋이 생성되었습니다!");
            add("StatusPresetDeleted",
                "Preset deleted.", "Пресет удалён.", "Пресет видалено.", "Profil gelöscht.",
                "Préréglage supprimé.", "Preajuste eliminado.", "Predefinição eliminada.", "Usunięto profil.",
                "Preset eliminato.", "预设已删除。", "プリセットを削除しました。", "프리셋이 삭제되었습니다.");
            add("StatusBackupSaved",
                "Backup saved: {0}", "Резервная копия сохранена: {0}", "Резервну копію збережено: {0}", "Sicherung gespeichert: {0}",
                "Sauvegarde enregistrée : {0}", "Copia de seguridad guardada: {0}", "Cópia de segurança guardada: {0}", "Zapisano kopię: {0}",
                "Backup salvato: {0}", "备份已保存：{0}", "バックアップを保存しました：{0}", "백업이 저장되었습니다: {0}");
            add("StatusConfigImported",
                "Configuration imported: {0} • Master OFF", "Конфигурация импортирована: {0} • Мастер ВЫКЛ", "Конфігурацію імпортовано: {0} • Майстер ВИМК", "Konfiguration importiert: {0} • Master AUS",
                "Configuration importée : {0} • Master OFF", "Configuración importada: {0} • Master OFF", "Configuração importada: {0} • Master OFF", "Zaimportowano konfigurację: {0} • Master WYŁ",
                "Configurazione importata: {0} • Master OFF", "已导入配置：{0} • 主开关已关闭", "設定をインポートしました：{0} • マスター OFF", "구성 가져옴: {0} • 마스터 꺼짐");
            add("StatusImportRestart",
                "Imported file saved; restart VisioNAT to reload settings. {0}", "Импортированный файл сохранён; перезапустите VisioNAT для применения настроек. {0}", "Імпортований файл збережено; перезапустіть VisioNAT для оновлення налаштувань. {0}", "Importierte Datei gespeichert; VisioNAT zum Neuladen neu starten. {0}",
                "Fichier importé enregistré ; redémarrez VisioNAT pour recharger les paramètres. {0}", "Archivo importado guardado; reinicia VisioNAT para recargar la configuración. {0}", "Ficheiro importado guardado; reinicie o VisioNAT para recarregar. {0}", "Zapisano plik importu; uruchom ponownie VisioNAT, aby odświeżyć ustawienia. {0}",
                "File importato salvato; riavvia VisioNAT per ricaricare le impostazioni. {0}", "已保存导入文件；请重启 VisioNAT 以重新加载设置。{0}", "インポートファイルを保存しました。設定を再読み込みするため VisioNAT を再起動してください。{0}", "가져온 파일이 저장되었습니다. 설정을 다시 불러오려면 VisioNAT을 재시작하세요. {0}");
            add("StatusRestoringExit",
                "Restoring calibration before exit...", "Восстановление калибровки перед выходом...", "Відновлення калібрування перед виходом...", "Kalibrierung vor dem Beenden wiederherstellen...",
                "Restauration de l’étalonnage avant de quitter...", "Restaurando calibración antes de salir...", "A restaurar calibração antes de sair...", "Przywracanie kalibracji przed wyjściem...",
                "Ripristino calibrazione prima dell’uscita...", "退出前正在恢复校准...", "終了前にキャリブレーションを復元中...", "종료 전 보정 복원 중...");
            add("ErrInvalidPresetName",
                "Invalid preset name characters (=, newline).", "Недопустимые символы в имени пресета (=, перенос строки).", "Неприпустимі символи в назві пресета (=, перенесення рядка).", "Ungültige Zeichen im Profilnamen (=, Zeilenumbruch).",
                "Caractères non valides dans le nom du préréglage (=, retour à la ligne).", "Caracteres no válidos en el nombre del preajuste (=, salto de línea).", "Carateres inválidos no nome da predefinição (=, quebra de linha).", "Nieprawidłowe znaki w nazwie profilu (=, nowa linia).",
                "Caratteri non validi nel nome del preset (=, a capo).", "预设名称包含无效字符（=、换行符）。", "プリセット名に無効な文字（=、改行）が含まれています。", "프리셋 이름에 잘못된 문자(=, 줄 바꿈)가 포함되어 있습니다.");
            add("ErrPresetExists",
                "Preset '{0}' already exists in this profile.", "Пресет «{0}» уже существует в этом профиле.", "Пресет «{0}» уже існує в цьому профілі.", "Profil «{0}» existiert bereits.",
                "Le préréglage « {0} » existe déjà dans ce profil.", "El preajuste «{0}» ya existe en este perfil.", "A predefinição '{0}' já existe neste perfil.", "Profil „{0}” już istnieje.",
                "Il preset «{0}» esiste già in questo profilo.", "此配置文件中已存在预设“{0}”。", "プリセット「{0}」は既に存在します。", "'{0}' 프리셋이 이미 이 프로필에 있습니다.");
            add("ErrImportFailed",
                "Import failed: {0}", "Ошибка импорта: {0}", "Помилка імпорту: {0}", "Import fehlgeschlagen: {0}",
                "Échec de l’importation : {0}", "Error al importar: {0}", "Falha ao importar: {0}", "Błąd importu: {0}",
                "Importazione non riuscita: {0}", "导入失败：{0}", "インポートに失敗しました：{0}", "가져오기 실패: {0}");
            add("ErrBackupFailed",
                "Backup failed: {0}", "Ошибка резервного копирования: {0}", "Помилка резервного копіювання: {0}", "Sicherung fehlgeschlagen: {0}",
                "Échec de la sauvegarde : {0}", "Error de copia de seguridad: {0}", "Falha na cópia de segurança: {0}", "Błąd kopii zapasowej: {0}",
                "Backup non riuscito: {0}", "备份失败：{0}", "バックアップに失敗しました：{0}", "백업 실패: {0}");
            add("ErrHardwareStopped",
                "Hardware control stopped after an error. VisioNAT will close; restart it after verifying calibration.",
                "Управление дисплеем остановлено после ошибки. VisioNAT закроется; перезапустите после проверки калибровки.",
                "Керування дисплеєм зупинено після помилки. VisioNAT закриється; перезапустіть після перевірки калібрування.",
                "Hardwaresteuerung nach Fehler gestoppt. VisioNAT wird beendet; nach Prüfung der Kalibrierung neu starten.",
                "Contrôle matériel arrêté après une erreur. VisioNAT va se fermer ; redémarrez après vérification.",
                "Control de hardware detenido por error. VisioNAT se cerrará; reinicia tras verificar la calibración.",
                "Controlo de hardware parado após erro. O VisioNAT será fechado; reinicie após verificar a calibração.",
                "Sterowanie sprzętowe zatrzymane po błędzie. VisioNAT zostanie zamknięty; uruchom ponownie po sprawdzeniu.",
                "Controllo hardware interrotto dopo un errore. VisioNAT verrà chiuso; riavvia dopo il controllo.",
                "发生错误后已停止硬件控制。VisioNAT 将关闭；请在确认校准后重启。",
                "エラーによりハードウェア制御を停止しました。VisioNAT を終了します。確認後に再起動してください。",
                "오류 발생 후 하드웨어 제어가 중지되었습니다. VisioNAT이 종료되며, 보정 확인 후 다시 시작하세요.");
            add("ErrFatalTitle",
                "VisioNAT Error", "Ошибка VisioNAT", "Помилка VisioNAT", "VisioNAT-Fehler",
                "Erreur VisioNAT", "Error de VisioNAT", "Erro do VisioNAT", "Błąd VisioNAT",
                "Errore VisioNAT", "VisioNAT 错误", "VisioNAT エラー", "VisioNAT 오류");
            add("ErrFatalBody",
                "Fatal Error in VisioNAT:\n{0}", "Критическая ошибка в VisioNAT:\n{0}", "Критична помилка у VisioNAT:\n{0}", "Schwerwiegender Fehler in VisioNAT:\n{0}",
                "Erreur critique dans VisioNAT :\n{0}", "Error fatal en VisioNAT:\n{0}", "Erro fatal no VisioNAT:\n{0}", "Błąd krytyczny w VisioNAT:\n{0}",
                "Errore irreversibile in VisioNAT:\n{0}", "VisioNAT 发生严重错误：\n{0}", "VisioNAT で致命的なエラーが発生しました：\n{0}", "VisioNAT 치명적 오류:\n{0}");
            add("OsdCalRestored",
                "Calibration Restored", "Калибровка восстановлена", "Калібрування відновлено", "Kalibrierung wiederhergestellt",
                "Étalonnage restauré", "Calibración restaurada", "Calibração restaurada", "Przywrócono kalibrację",
                "Calibrazione ripristinata", "校准已恢复", "キャリブレーションを復元", "보정이 복원되었습니다");
            add("OsdRestoreUnverified",
                "Restore Unverified", "Возврат не подтверждён", "Повернення не підтверджено", "Wiederherstellung nicht bestätigt",
                "Restauration non vérifiée", "Restauración no verificada", "Restauro não verificado", "Niezweryfikowane przywrócenie",
                "Ripristino non verificato", "恢复未验证", "復元未確認", "복원이 확인되지 않음");
            add("UiSupportOfflineBtn",
                "Support details (offline)", "Реквизиты поддержки (офлайн)", "Реквізити підтримки (офлайн)", "Supportdaten (offline)",
                "Coordonnées de soutien (hors ligne)", "Datos de apoyo (sin conexión)", "Dados de apoio (offline)", "Dane wsparcia (offline)",
                "Dettagli supporto (offline)", "支持信息（离线）", "サポート情報（オフライン）", "후원 정보(오프라인)");
            add("UiSupportCopyAddr",
                "Copy", "Копировать", "Копіювати", "Kopieren",
                "Copier", "Copiar", "Copiar", "Kopiuj",
                "Copia", "复制", "コピー", "복사");
            add("UiSupportCopied",
                "Copied", "Скопировано", "Скопійовано", "Kopiert",
                "Copié", "Copiado", "Copiado", "Skopiowano",
                "Copiato", "已复制", "コピー済み", "복사됨");
            add("UiSupportCryptoWarn",
                "Use only the specified network and token. Transfers are usually irreversible.",
                "Выбирайте только указанные сеть и токен. Переводы обычно необратимы.",
                "Вибирайте лише зазначену мережу й токен. Перекази зазвичай незворотні.",
                "Nur das angegebene Netzwerk und Token verwenden. Überweisungen sind meist unumkehrbar.",
                "Utilisez uniquement le réseau et le jeton indiqués. Les transferts sont généralement irréversibles.",
                "Usa solo la red y el token indicados. Las transferencias suelen ser irreversibles.",
                "Use apenas a rede e o token indicados. As transferências são normalmente irreversíveis.",
                "Używaj wyłącznie wskazanej sieci i tokena. Przelewy są zwykle nieodwracalne.",
                "Usa solo la rete e il token indicati. I trasferimenti sono normalmente irreversibili.",
                "仅使用指定网络和代币。转账通常不可撤销。",
                "指定されたネットワークとトークンのみ使用してください。送金は通常取り消せません。",
                "지정된 네트워크와 토큰만 사용하세요. 전송은 일반적으로 취소할 수 없습니다.");
            add("UiSupportDestinationsCount",
                "{0} destinations", "{0} способов поддержки", "{0} способів підтримки", "{0} Optionen",
                "{0} options", "{0} opciones", "{0} opções", "{0} opcji",
                "{0} opzioni", "{0} 种支持方式", "{0} 件の支援方法", "{0}개 후원 방법");
            add("RecoveryDisconnectedMonitor",
                "Disconnected display", "Отключённый монитор", "Вимкнений монітор", "Getrennter Monitor",
                "Écran déconnecté", "Monitor desconectado", "Monitor desligado", "Odłączony monitor",
                "Monitor scollegato", "已断开的显示器", "未接続モニター", "연결 해제된 모니터");
            add("RecoveryHintOffer",
                "This display still has boosted colors from an interrupted session. Click 'Restore colors' to revert, or 'Keep current'.",
                "На этом мониторе остались изменённые цвета после сбоя. Нажмите «Восстановить», чтобы вернуть калибровку, или «Оставить текущие».",
                "На цьому моніторі залишилися змінені кольори після збою. Натисніть «Відновити», щоб повернути калібрування, або «Залишити поточні».",
                "Dieser Monitor zeigt noch geänderte Farben nach dem Absturz. Klicken Sie auf «Wiederherstellen» oder «Farben behalten».",
                "Cet écran conserve les couleurs modifiées après la panne. Cliquez sur « Restaurer » pour rétablir ou « Conserver ».",
                "Esta pantalla conserva colores modificados tras el fallo. Pulsa «Restaurar» para revertir o «Conservar».",
                "Este ecrã mantém cores alteradas após a falha. Clique em 'Restaurar' ou 'Manter atuais'.",
                "Ten monitor zachował zmienione kolory po awarii. Kliknij „Przywróć” lub „Zachowaj”.",
                "Questo schermo mantiene i colori modificati dopo l'arresto. Fai clic su «Ripristina» o «Mantieni».",
                "此显示器仍保留异常退出前的色彩。点击「恢复颜色」还原，或点击「保留当前」。",
                "このモニターには異常終了前の色が残っています。「色を復元」または「現在を維持」をクリックしてください。",
                "이 모니터에 비정상 종료 전 색상이 남아 있습니다. '색상 복원' 또는 '현재 유지'를 클릭하세요.");
            add("RecoveryHintDeferred",
                "This display is currently disconnected or in HDR mode, so restore is disabled. If your screen looks normal, click 'Keep current' to clear the old record and unlock boost.",
                "Этот монитор сейчас отключён или в режиме HDR, поэтому откат недоступен. Если цвета на экране в порядке — нажмите «Оставить текущие», чтобы закрыть старую запись и разблокировать буст.",
                "Цей монітор зараз вимкнено або в режимі HDR, тому відкат недоступний. Якщо кольори на екрані в нормі — натисніть «Залишити поточні», щоб закрити старий запис і розблокувати буст.",
                "Dieser Monitor ist getrennt oder im HDR-Modus, daher ist Wiederherstellen deaktiviert. Wenn alles normal aussieht, klicken Sie auf «Farben behalten», um den alten Eintrag zu schließen und Boost freizugeben.",
                "Cet écran est déconnecté ou en mode HDR ; la restauration est désactivée. Si l'affichage semble normal, cliquez sur « Conserver » pour effacer l'ancienne entrée et débloquer le boost.",
                "Este monitor está desconectado o en HDR, por lo que restaurar está desactivado. Si la imagen es normal, pulsa «Conservar» para cerrar el registro y desbloquear el realce.",
                "Este monitor está desligado ou em HDR, pelo que o restauro está desativado. Se o ecrã estiver normal, clique em 'Manter atuais' para limpar o registo e desbloquear o realce.",
                "Ten monitor jest odłączony lub w trybie HDR, więc przywracanie jest wyłączone. Jeśli obraz wygląda normalnie, kliknij „Zachowaj”, aby zamknąć stary wpis i odblokować wzmocnienie.",
                "Questo monitor è scollegato o in HDR, quindi il ripristino è disattivato. Se lo schermo è normale, clicca su «Mantieni» per chiudere la voce e sbloccare il boost.",
                "此显示器当前已断开或处于 HDR 模式，无法恢复。如果屏幕显示正常，请点击「保留当前」以清除旧记录并解锁增强功能。",
                "このモニターは現在未接続または HDR モードのため復元できません。画面が正常なら「現在を維持」をクリックして古い記録を閉じ、ブーストを解除してください。",
                "이 모니터는 현재 연결이 끊겼거나 HDR 모드이므로 복원이 비활성화되었습니다. 화면이 정상이라면 '현재 유지'를 눌러 이전 기록을 정리하고 부스트 잠금을 해제하세요.");
            add("RecoveryHintChanged",
                "Screen colors already changed externally. The old record was archived; no restore needed.",
                "Цвета экрана уже изменились. Старая запись перенесена в архив, восстановление не требуется.",
                "Кольори екрана вже змінилися. Старий запис перенесено до архіву, відновлення не потрібне.",
                "Die Bildschirmfarben wurden bereits extern geändert. Der alte Eintrag wurde archiviert; keine Wiederherstellung nötig.",
                "Les couleurs de l'écran ont déjà changé. L'ancienne entrée a été archivée ; aucune restauration requise.",
                "Los colores ya cambiaron externamente. El registro antiguo se archivó; no hace falta restaurar.",
                "As cores do ecrã já mudaram externamente. O registo antigo foi arquivado; não é necessário restaurar.",
                "Kolory ekranu już się zmieniły. Stary wpis zarchiwizowano; przywracanie nie jest potrzebne.",
                "I colori dello schermo sono già cambiati. La vecchia voce è stata archiviata; ripristino non necessario.",
                "屏幕颜色已在外部改变。旧记录已归档，无需恢复。",
                "画面の色はすでに外部で変更されています。古い記録はアーカイブ済みのため復元は不要です。",
                "화면 색상이 이미 외부에서 변경되었습니다. 이전 기록은 보관되었으며 복원이 필요하지 않습니다.");
            add("SettingsTabGeneral",
                "General", "Основные", "Основні", "Allgemein",
                "Général", "General", "Geral", "Ogólne",
                "Generale", "常规", "一般", "일반");
            add("SettingsTabHotkeys",
                "Hotkeys", "Клавиши", "Клавіші", "Tasten",
                "Raccourcis", "Atajos", "Atalhos", "Skróty",
                "Scorciatoie", "快捷键", "ホットキー", "단축키");
            add("SettingsTabSystem",
                "System", "Система", "Система", "System",
                "Système", "Sistema", "Sistema", "System",
                "Sistema", "系统", "システム", "시스템");
            add("SecTools",
                "DIAGNOSTICS & RECOVERY", "ДИАГНОСТИКА И ВОССТАНОВЛЕНИЕ", "ДІАГНОСТИКА ТА ВІДНОВЛЕННЯ", "DIAGNOSE & WIEDERHERSTELLUNG",
                "DIAGNOSTIC & RÉCUPÉRATION", "DIAGNÓSTICO Y RECUPERACIÓN", "DIAGNÓSTICO E RECUPERAÇÃO", "DIAGNOSTYKA I ODZYSKIWANIE",
                "DIAGNOSTICA E RIPRISTINO", "诊断与恢复", "診断と復元", "진단 및 복구");
            add("LutCurveTitle",
                "LUT CURVE", "КРИВАЯ LUT", "КРИВА LUT", "LUT-KURVE",
                "COURBE LUT", "CURVA LUT", "CURVA LUT", "KRZYWA LUT",
                "CURVA LUT", "LUT 曲线", "LUT カーブ", "LUT 곡선");
            add("LutRgbTitle",
                "LUT (RGB)", "LUT (RGB)", "LUT (RGB)", "LUT (RGB)",
                "LUT (RGB)", "LUT (RGB)", "LUT (RGB)", "LUT (RGB)",
                "LUT (RGB)", "LUT (RGB)", "LUT (RGB)", "LUT (RGB)");
            add("LutLinearShort",
                "Linear", "Линейная", "Лінійна", "Linear",
                "Linéaire", "Lineal", "Linear", "Liniowa",
                "Lineare", "线性", "リニア", "선형");
            add("LutSCurveShort",
                "S-Curve", "S-кривая", "S-крива", "S-Kurve",
                "Courbe S", "Curva S", "Curva S", "Krzywa S",
                "Curva S", "S 曲线", "S カーブ", "S 곡선");
            add("EngineGdiShort",
                "Hardware GDI", "Аппаратный GDI", "Апаратний GDI", "Hardware-GDI",
                "GDI matériel", "GDI hardware", "GDI hardware", "Sprzętowe GDI",
                "GDI hardware", "硬件 GDI", "ハードウェア GDI", "하드웨어 GDI");
            add("BtnQuickAB",
                "A/B", "A/B", "A/B", "A/B",
                "A/B", "A/B", "A/B", "A/B",
                "A/B", "A/B", "A/B", "A/B");
            add("BtnQuickABTip",
                "Compare with neutral 1.0 (hold or toggle)",
                "Сравнить с нейтральными цветами 1.0",
                "Порівняти з нейтральними кольорами 1.0",
                "Mit neutralem 1.0 vergleichen",
                "Comparer avec 1.0 neutre",
                "Comparar con 1.0 neutro",
                "Comparar com 1.0 neutro",
                "Porównaj z neutralnym 1.0",
                "Confronta con 1.0 neutro",
                "与中性 1.0 对比",
                "ニュートラル 1.0 と比較",
                "중립 1.0과 비교");
            add("SupportCatAll",
                "All", "Все", "Усі", "Alle",
                "Tous", "Todos", "Todos", "Wszystkie",
                "Tutti", "全部", "すべて", "전체");
            add("SupportCatFiat",
                "Services / Pay", "Сервисы / Pay", "Сервіси / Pay", "Dienste / Pay",
                "Services / Pay", "Servicios / Pay", "Serviços / Pay", "Usługi / Pay",
                "Servizi / Pay", "服务 / 支付", "サービス / 決済", "서비스 / 결제");
            add("SupportCatCrypto",
                "Crypto", "Крипто", "Крипто", "Krypto",
                "Crypto", "Cripto", "Cripto", "Krypto",
                "Crypto", "加密货币", "暗号資産", "암호화폐");
            add("SupportAssetInstant",
                "Instant", "Мгновенно", "Миттєво", "Sofort",
                "Instantané", "Instantáneo", "Instantâneo", "Natychmiast",
                "Istantaneo", "即时", "即時", "즉시");
            add("ScanNoNewMsg",
                "No new installed games found.",
                "Новых установленных игр не найдено.",
                "Нових встановлених ігор не знайдено.",
                "Keine neuen installierten Spiele gefunden.",
                "Aucun nouveau jeu installé trouvé.",
                "No se encontraron nuevos juegos instalados.",
                "Nenhum novo jogo instalado encontrado.",
                "Nie znaleziono nowych zainstalowanych gier.",
                "Nessun nuovo gioco installato trovato.",
                "未发现新安装的游戏。",
                "新しくインストールされたゲームは見つかりませんでした。",
                "새로 설치된 게임을 찾지 못했습니다.");
            add("StatusUnsaved",
                "Unsaved changes", "Есть несохранённые изменения", "Є незбережені зміни", "Ungespeicherte Änderungen",
                "Modifications non enregistrées", "Cambios sin guardar", "Alterações por guardar", "Niezapisane zmiany",
                "Modifiche non salvate", "有未保存的更改", "未保存の変更", "저장되지 않은 변경사항");
            add("ColorAccuratePause",
                "Auto-pause in photo/video editors (Photoshop, Resolve...)",
                "Автопауза в фото/видео редакторах (Photoshop, Resolve...)",
                "Автопауза у фото/відео редакторах (Photoshop, Resolve...)",
                "Auto-Pause in Bild-/Video-Editoren (Photoshop, Resolve...)",
                "Pause auto dans éditeurs photo/vidéo (Photoshop, Resolve...)",
                "Pausa auto en editores foto/vídeo (Photoshop, Resolve...)",
                "Pausa auto em editores foto/vídeo (Photoshop, Resolve...)",
                "Auto-pauza w edytorach foto/wideo (Photoshop, Resolve...)",
                "Pausa auto in editor foto/video (Photoshop, Resolve...)",
                "在修图/剪辑软件中自动暂停 (Photoshop、Resolve...)",
                "写真・動画編集ソフトで自動一時停止 (Photoshop、Resolve...)",
                "사진/영상 편집기에서 자동 일시중지 (Photoshop, Resolve...)");
            add("TrayQuickFlyoutOpt",
                "Show quick flyout on tray left-click",
                "Быстрая панель по левому клику в трее",
                "Швидка панель за лівим кліком у треї",
                "Schnellpanel bei Linksklick im Tray",
                "Panneau rapide au clic gauche dans la barre",
                "Panel rápido con clic izquierdo en bandeja",
                "Painel rápido no clique esquerdo na bandeja",
                "Szybki panel po kliknięciu LPM w zasobniku",
                "Pannello rapido con clic sinistro nella tray",
                "左键单击托盘图标时显示快捷面板",
                "トレイ左クリックでクイックパネル表示",
                "트레이 왼쪽 클릭 시 빠른 패널 표시");
            add("TrayPause1h",
                "Pause for 1 hour", "Пауза на 1 час", "Пауза на 1 годину", "1 Stunde pausieren",
                "Pause 1 heure", "Pausar 1 hora", "Pausar 1 hora", "Pauza na 1 godz.",
                "Pausa di 1 ora", "暂停 1 小时", "1 時間一時停止", "1시간 일시중지");
            add("TrayResumePause",
                "Resume ({0}m)", "Продолжить ({0}м)", "Продовжити ({0}хв)", "Fortsetzen ({0}m)",
                "Reprendre ({0}m)", "Reanudar ({0}m)", "Retomar ({0}m)", "Wznów ({0}m)",
                "Riprendi ({0}m)", "恢复 ({0}m)", "再開 ({0}m)", "재개 ({0}m)");
            add("StatusPausedMins",
                "Paused • {0} min left (colors restored)",
                "Пауза • осталось {0} мин (цвета восстановлены)",
                "Пауза • залишилось {0} хв (кольори відновлено)",
                "Pausiert • noch {0} Min (Farben wiederhergestellt)",
                "En pause • {0} min restantes (couleurs restaurées)",
                "En pausa • quedan {0} min (colores restaurados)",
                "Em pausa • faltam {0} min (cores restauradas)",
                "Pauza • zostało {0} min (kolory przywrócone)",
                "In pausa • {0} min rimasti (colori ripristinati)",
                "已暂停 • 剩余 {0} 分钟（已恢复原色）",
                "一時停止中 • 残り {0} 分（色を復元済み）",
                "일시중지됨 • {0}분 남음 (색상 복원됨)");
            add("StatusColorAccuratePaused",
                "Auto-paused for {0} (neutral colors)",
                "Автопауза для {0} (нейтральные цвета)",
                "Автопауза для {0} (нейтральні кольори)",
                "Auto-Pause für {0} (neutrale Farben)",
                "Pause auto pour {0} (couleurs neutres)",
                "Pausa auto para {0} (colores neutros)",
                "Pausa auto para {0} (cores neutras)",
                "Auto-pauza dla {0} (neutralne kolory)",
                "Pausa auto per {0} (colori neutri)",
                "已为 {0} 自动暂停（保持原色）",
                "{0} のため自動一時停止（標準色）",
                "{0} 실행 중 자동 일시중지 (기본 색상)");
            add("SecNightSchedule",
                "NIGHT SHIELD SCHEDULE", "РАСПИСАНИЕ NIGHT SHIELD", "РОЗКЛАД NIGHT SHIELD", "NIGHT-SHIELD-ZEITPLAN",
                "HORAIRE NIGHT SHIELD", "HORARIO NIGHT SHIELD", "HORÁRIO NIGHT SHIELD", "HARMONOGRAM NIGHT SHIELD",
                "ORARIO NIGHT SHIELD", "护眼模式定时", "ナイトシールド予定", "야간 보호 일정");
            add("NightScheduleEnable",
                "Warm screen automatically on schedule (pauses in games)",
                "Тёплый экран по расписанию (пауза в играх)",
                "Теплий екран за розкладом (пауза в іграх)",
                "Warmes Bild nach Zeitplan (Pause in Spielen)",
                "Écran chaud selon l'horaire (pause en jeu)",
                "Pantalla cálida por horario (pausa en juegos)",
                "Ecrã quente por horário (pausa em jogos)",
                "Ciepły ekran wg planu (pauza w grach)",
                "Schermo caldo programmato (pausa nei giochi)",
                "按计划自动开启暖色（游戏中自动暂停）",
                "予定で自動的に暖色化（ゲーム中は停止）",
                "일정에 따라 자동으로 따뜻한 화면 (게임 중 중지)");
            add("NightScheduleStart",
                "From:", "С:", "З:", "Von:",
                "De :", "De:", "De:", "Od:",
                "Da:", "开始:", "開始:", "시작:");
            add("NightScheduleEnd",
                "To:", "До:", "До:", "Bis:",
                "À :", "A:", "Até:", "Do:",
                "A:", "结束:", "終了:", "종료:");
            add("NightScheduleWarmth",
                "Tone:", "Тон:", "Тон:", "Ton:",
                "Ton :", "Tono:", "Tom:", "Ton:",
                "Tono:", "色温:", "色温度:", "색온도:");
            add("StatusNightSchedule",
                "● Night Shield Active ({0}K)",
                "● Night Shield активен ({0}K)",
                "● Night Shield активний ({0}K)",
                "● Night Shield aktiv ({0}K)",
                "● Night Shield actif ({0}K)",
                "● Night Shield activo ({0}K)",
                "● Night Shield ativo ({0}K)",
                "● Night Shield aktywny ({0}K)",
                "● Night Shield attivo ({0}K)",
                "● 护眼模式已启用 ({0}K)",
                "● ナイトシールド有効 ({0}K)",
                "● 야간 보호 활성 ({0}K)");
            add("FlyoutOpen",
                "Open", "Открыть", "Відкрити", "Öffnen",
                "Ouvrir", "Abrir", "Abrir", "Otwórz",
                "Apri", "打开", "開く", "열기");
            add("FlyoutPause1h",
                "Pause 1h", "Пауза 1ч", "Пауза 1г", "Pause 1h",
                "Pause 1h", "Pausa 1h", "Pausa 1h", "Pauza 1h",
                "Pausa 1h", "暂停1小时", "1時間停止", "1시간 정지");
            add("UpdateInstallNow",
                "Update Now", "Обновить", "Оновити", "Aktualisieren",
                "Mettre à jour", "Actualizar", "Atualizar", "Aktualizuj",
                "Aggiorna", "立即更新", "今すぐ更新", "지금 업데이트");
            add("UpdateDownloading",
                "Downloading update... {0}%",
                "Загрузка обновления... {0}%",
                "Завантаження оновлення... {0}%",
                "Update wird geladen... {0}%",
                "Téléchargement... {0}%",
                "Descargando actualización... {0}%",
                "A transferir atualização... {0}%",
                "Pobieranie aktualizacji... {0}%",
                "Download aggiornamento... {0}%",
                "正在下载更新... {0}%",
                "更新をダウンロード中... {0}%",
                "업데이트 다운로드 중... {0}%");
            add("UpdateVerifying",
                "Verifying SHA-256 checksum...",
                "Проверка контрольной суммы SHA-256...",
                "Перевірка контрольної суми SHA-256...",
                "SHA-256-Prüfsumme wird überprüft...",
                "Vérification SHA-256...",
                "Verificando suma SHA-256...",
                "A verificar SHA-256...",
                "Weryfikacja sumy SHA-256...",
                "Verifica checksum SHA-256...",
                "正在验证 SHA-256 校验和...",
                "SHA-256 を検証中...",
                "SHA-256 체크섬 확인 중...");
            add("UpdateApplying",
                "Applying update with rollback guard...",
                "Установка обновления с защитой отката...",
                "Встановлення оновлення із захистом відкату...",
                "Update wird mit Rollback-Schutz installiert...",
                "Installation avec protection de retour...",
                "Aplicando actualización con reversión...",
                "A aplicar atualização com reversão...",
                "Instalowanie z ochroną wycofania...",
                "Applicazione con protezione rollback...",
                "正在应用更新（含回滚保护）...",
                "ロールバック保護付きで適用中...",
                "롤백 보호와 함께 업데이트 적용 중...");
            add("UpdateInstallFailed",
                "Update failed: {0}",
                "Ошибка обновления: {0}",
                "Помилка оновлення: {0}",
                "Update fehlgeschlagen: {0}",
                "Échec de mise à jour : {0}",
                "Error al actualizar: {0}",
                "Falha ao atualizar: {0}",
                "Błąd aktualizacji: {0}",
                "Aggiornamento fallito: {0}",
                "更新失败：{0}",
                "更新に失敗：{0}",
                "업데이트 실패: {0}");
            add("UpdateReleasesShort",
                "Releases", "Релизы", "Релізи", "Releases",
                "Versions", "Versiones", "Versões", "Wydania",
                "Versioni", "发布页", "リリース", "릴리스");
            add("BtnWinDisplaySettings",
                "Display (HDR)", "Экран (HDR)", "Екран (HDR)", "Anzeige (HDR)",
                "Écran (HDR)", "Pantalla (HDR)", "Tela (HDR)", "Ekran (HDR)",
                "Schermo (HDR)", "显示 (HDR)", "画面 (HDR)", "디스플레이 (HDR)");
            add("StatusHdrAcmBlocked",
                "HDR / Auto Color active — LUT blocked. Use Windows Display (HDR) or DDC/CI brightness.",
                "Активен HDR / Auto Color — LUT заблокирован. Откройте Экран (HDR) или яркость DDC/CI.",
                "Активний HDR / Auto Color — LUT заблоковано. Відкрийте Екран (HDR) або яскравість DDC/CI.",
                "HDR / Auto Color aktiv — LUT blockiert. Anzeige (HDR) oder DDC/CI-Helligkeit nutzen.",
                "HDR / Auto Color actif — LUT bloqué. Ouvrez Écran (HDR) ou la luminosité DDC/CI.",
                "HDR / Auto Color activo — LUT bloqueado. Usa Pantalla (HDR) o brillo DDC/CI.",
                "HDR / Auto Color ativo — LUT bloqueado. Use Tela (HDR) ou brilho DDC/CI.",
                "HDR / Auto Color aktywny — LUT zablokowany. Użyj Ekran (HDR) lub jasności DDC/CI.",
                "HDR / Auto Color attivo — LUT bloccato. Usa Schermo (HDR) o luminosità DDC/CI.",
                "已启用 HDR / 自动色彩 — LUT 已阻止。请打开显示 (HDR) 或使用 DDC/CI 亮度。",
                "HDR / 自動カラーが有効 — LUT は無効です。画面 (HDR) または DDC/CI 輝度を使用してください。",
                "HDR / 자동 색상 활성 — LUT 차단됨. 디스플레이 (HDR) 또는 DDC/CI 밝기를 사용하세요.");
            add("FlyoutHwBrightness",
                "Monitor Brightness", "Яркость монитора", "Яскравість монітора", "Monitorhelligkeit",
                "Luminosité écran", "Brillo monitor", "Brilho do monitor", "Jasność monitora",
                "Luminosità schermo", "显示器亮度", "モニター輝度", "모니터 밝기");
            add("FlyoutMonitorContrast",
                "Monitor Contrast", "Контраст монитора", "Контраст монітора", "Monitorkontrast",
                "Contraste écran", "Contraste monitor", "Contraste do monitor", "Kontrast monitora",
                "Contrasto schermo", "显示器对比度", "モニター対比", "모니터 대비");
            add("HardwareBacklightOpt",
                "Enable monitor brightness/contrast (DDC/CI)",
                "Яркость/контраст монитора (DDC/CI)",
                "Яскравість/контраст монітора (DDC/CI)",
                "Monitorhelligkeit/-kontrast (DDC/CI)",
                "Luminosité/contraste écran (DDC/CI)",
                "Brillo/contraste monitor (DDC/CI)",
                "Brilho/contraste monitor (DDC/CI)",
                "Jasność/kontrast monitora (DDC/CI)",
                "Luminosità/contrasto schermo (DDC/CI)",
                "启用显示器亮度/对比度 (DDC/CI)",
                "モニター輝度/コントラスト (DDC/CI)",
                "모니터 밝기/대비 제어 (DDC/CI)");
            add("ProfileTargetMissing",
                "File not found", "Файл не найден", "Файл не знайдено", "Datei fehlt",
                "Fichier introuvable", "Archivo no encontrado", "Ficheiro não encontrado", "Brak pliku",
                "File non trovato", "未找到文件", "ファイル不明", "파일 없음");
            add("ProfileTargetUnbound",
                "No .exe linked", "Не привязан .exe", "Не прив’язано .exe", "Keine .exe verknüpft",
                "Aucun .exe lié", "Sin .exe vinculado", "Sem .exe associado", "Brak pliku .exe",
                "Nessun .exe collegato", "未绑定 .exe", ".exe 未設定", ".exe 미연결");
            add("FlyoutDdcWheelHint",
                "Wheel: Brightness ±5% • Ctrl+Wheel: Contrast ±5%",
                "Колесо: яркость ±5% • Ctrl+Колесо: контраст ±5%",
                "Колесо: яскравість ±5% • Ctrl+Колесо: контраст ±5%",
                "Mausrad: Helligkeit ±5% • Strg+Rad: Kontrast ±5%",
                "Molette : Luminosité ±5% • Ctrl+Molette : Contraste ±5%",
                "Rueda: Brillo ±5% • Ctrl+Rueda: Contraste ±5%",
                "Roda: Brilho ±5% • Ctrl+Roda: Contraste ±5%",
                "Kółko: Jasność ±5% • Ctrl+Kółko: Kontrast ±5%",
                "Rotella: Luminosità ±5% • Ctrl+Rotella: Contrasto ±5%",
                "滚轮：亮度 ±5% • Ctrl+滚轮：对比度 ±5%",
                "ホイール：輝度 ±5% • Ctrl+ホイール：対比 ±5%",
                "휠: 밝기 ±5% • Ctrl+휠: 대비 ±5%");
            add("ShadowBoostShort",
                "Shadows (Dark Boost):", "Тени (Dark Boost):", "Тіні (Dark Boost):", "Schatten (Dark Boost):",
                "Ombres (Dark Boost):", "Sombras (Dark Boost):", "Sombras (Dark Boost):", "Cienie (Dark Boost):",
                "Ombre (Dark Boost):", "暗部增强 (Dark Boost):", "暗部強調 (Dark Boost):", "어두운 영역 (Dark Boost):");
            add("RampGuardOpt",
                "Re-apply LUT if game resets it (Ramp Guard)",
                "Удерживать LUT при сбросе игрой (Ramp Guard)",
                "Утримувати LUT при скиданні грою (Ramp Guard)",
                "LUT bei Spiel-Reset halten (Ramp Guard)",
                "Maintenir le LUT si le jeu le réinitialise",
                "Mantener LUT si el juego lo reinicia",
                "Manter LUT se o jogo o repuser",
                "Utrzymuj LUT po resecie gry (Ramp Guard)",
                "Mantieni LUT se il gioco lo reimposta",
                "游戏重置时自动恢复 LUT (Ramp Guard)",
                "ゲーム側のリセット時に LUT を再適用",
                "게임 초기화 시 LUT 자동 복구 (Ramp Guard)");
            add("StatusRampGuardForeign",
                "External color profile detected — Ramp Guard paused",
                "Обнаружен внешний цветовой профиль — Ramp Guard приостановлен",
                "Виявлено зовнішній профіль кольору — Ramp Guard призупинено",
                "Externes Farbprofil erkannt — Ramp Guard pausiert",
                "Profil couleur externe détecté — Ramp Guard en pause",
                "Perfil de color externo detectado — Ramp Guard en pausa",
                "Perfil de cor externo detetado — Ramp Guard em pausa",
                "Wykryto zewnętrzny profil kolorów — Ramp Guard wstrzymany",
                "Profilo colore esterno rilevato — Ramp Guard in pausa",
                "检测到外部色彩配置 — Ramp Guard 已暂停",
                "外部カラープロファイルを検出 — Ramp Guard 一時停止",
                "외부 색상 프로필 감지 — Ramp Guard 일시 중지");
            add("RgbRedGain",
                "Red gain (R), %", "Красный канал (R), %", "Червоний канал (R), %", "Rot-Anteil (R), %",
                "Gain rouge (R), %", "Ganancia rojo (R), %", "Ganho vermelho (R), %", "Kanał czerwony (R), %",
                "Guadagno rosso (R), %", "红色增益 (R), %", "赤ゲイン (R), %", "적색 게인 (R), %");
            add("RgbGreenGain",
                "Green gain (G), %", "Зелёный канал (G), %", "Зелений канал (G), %", "Grün-Anteil (G), %",
                "Gain vert (G), %", "Ganancia verde (G), %", "Ganho verde (G), %", "Kanał zielony (G), %",
                "Guadagno verde (G), %", "绿色增益 (G), %", "緑ゲイン (G), %", "녹색 게인 (G), %");
            add("RgbBlueGain",
                "Blue gain (B), %", "Синий канал (B), %", "Синій канал (B), %", "Blau-Anteil (B), %",
                "Gain bleu (B), %", "Ganancia azul (B), %", "Ganho azul (B), %", "Kanał niebieski (B), %",
                "Guadagno blu (B), %", "蓝色增益 (B), %", "青ゲイン (B), %", "청색 게인 (B), %");
            add("TemplateCustom",
                "Custom preset…", "Свой пресет…", "Власний пресет…", "Eigenes Preset…",
                "Préréglage personnalisé…", "Preajuste personalizado…", "Predefinição personalizada…", "Własny preset…",
                "Preset personalizzato…", "自定义预设…", "カスタムプリセット…", "사용자 프리셋…");
            add("TemplateTarkovShadow",
                "Tarkov — Shadow Lift (γ 1.35, Shadows 45%)",
                "Tarkov — Shadow Lift (γ 1.35, Тени 45%)",
                "Tarkov — Shadow Lift (γ 1.35, Тіні 45%)",
                "Tarkov — Shadow Lift (γ 1.35, Schatten 45%)",
                "Tarkov — Shadow Lift (γ 1.35, Ombres 45%)",
                "Tarkov — Shadow Lift (γ 1.35, Sombras 45%)",
                "Tarkov — Shadow Lift (γ 1.35, Sombras 45%)",
                "Tarkov — Shadow Lift (γ 1.35, Cienie 45%)",
                "Tarkov — Shadow Lift (γ 1.35, Ombre 45%)",
                "Tarkov — 暗部提亮 (γ 1.35, 暗部 45%)",
                "Tarkov — シャドウリフト (γ 1.35, 暗部 45%)",
                "Tarkov — 섀도우 리프트 (γ 1.35, 암부 45%)");
            add("TemplateTarkovNight",
                "Tarkov — Night Raid (γ 1.55, Shadows 60%)",
                "Tarkov — Ночной рейд (γ 1.55, Тени 60%)",
                "Tarkov — Нічний рейд (γ 1.55, Тіні 60%)",
                "Tarkov — Nacht-Raid (γ 1.55, Schatten 60%)",
                "Tarkov — Raid de nuit (γ 1.55, Ombres 60%)",
                "Tarkov — Incursión nocturna (γ 1.55, Sombras 60%)",
                "Tarkov — Raid noturno (γ 1.55, Sombras 60%)",
                "Tarkov — Nocny rajd (γ 1.55, Cienie 60%)",
                "Tarkov — Raid notturno (γ 1.55, Ombre 60%)",
                "Tarkov — 夜战 (γ 1.55, 暗部 60%)",
                "Tarkov — 夜間レイド (γ 1.55, 暗部 60%)",
                "Tarkov — 야간 레이드 (γ 1.55, 암부 60%)");
            add("TemplateProjectorLamp",
                "Projector — Aging Lamp (γ 1.30, RGB balance)",
                "Проектор — Севшая лампа (γ 1.30, RGB-баланс)",
                "Проектор — Сіла лампа (γ 1.30, RGB-баланс)",
                "Beamer — Alte Lampe (γ 1.30, RGB-Balance)",
                "Projecteur — Lampe fatiguée (γ 1.30, RGB)",
                "Proyector — Lámpara tenue (γ 1.30, RGB)",
                "Projetor — Lâmpada gasta (γ 1.30, RGB)",
                "Projektor — Zużyta lampa (γ 1.30, RGB)",
                "Proiettore — Lampada usata (γ 1.30, RGB)",
                "投影仪 — 老化灯泡 (γ 1.30, RGB 平衡)",
                "プロジェクター — 劣化ランプ (γ 1.30, RGB)",
                "프로젝터 — 노후 램프 (γ 1.30, RGB)");
            add("TemplateNightShield",
                "Night Shield — 4800K Warm",
                "Night Shield — 4800K Тёплый",
                "Night Shield — 4800K Теплий",
                "Night Shield — 4800K Warm",
                "Night Shield — 4800K Chaud",
                "Night Shield — 4800K Cálido",
                "Night Shield — 4800K Quente",
                "Night Shield — 4800K Ciepły",
                "Night Shield — 4800K Caldo",
                "护眼模式 — 4800K 暖色",
                "ナイトシールド — 4800K 暖色",
                "나이트 실드 — 4800K 웜톤");
            add("DiagGammaRangeUnlocked",
                "GdiIcmGammaRange: 256 (Unlocked)",
                "GdiIcmGammaRange: 256 (Разблокирован)",
                "GdiIcmGammaRange: 256 (Розблоковано)",
                "GdiIcmGammaRange: 256 (Entsperrt)",
                "GdiIcmGammaRange: 256 (Débloqué)",
                "GdiIcmGammaRange: 256 (Desbloqueado)",
                "GdiIcmGammaRange: 256 (Desbloqueado)",
                "GdiIcmGammaRange: 256 (Odblokowany)",
                "GdiIcmGammaRange: 256 (Sbloccato)",
                "GdiIcmGammaRange: 256 (已解锁)",
                "GdiIcmGammaRange: 256 (解除済み)",
                "GdiIcmGammaRange: 256 (해제됨)");
            add("DiagGammaRangeDefault",
                "GdiIcmGammaRange: Default (may clamp strong gamma)",
                "GdiIcmGammaRange: По умолчанию (возможен срез гаммы)",
                "GdiIcmGammaRange: За замовч. (можливий зріз гами)",
                "GdiIcmGammaRange: Standard (starke Gamma ev. begrenzt)",
                "GdiIcmGammaRange: Défaut (gamma fort parfois limité)",
                "GdiIcmGammaRange: Predeterminado (puede limitar gamma)",
                "GdiIcmGammaRange: Padrão (pode limitar gama forte)",
                "GdiIcmGammaRange: Domyślny (może ciąć gammę)",
                "GdiIcmGammaRange: Predefinito (limita gamma alta)",
                "GdiIcmGammaRange: 默认（可能限制高伽马）",
                "GdiIcmGammaRange: 既定（強ガンマが制限される場合あり）",
                "GdiIcmGammaRange: 기본값 (고감마 제한 가능)");
            add("DiagUnlockGammaRange",
                "Unlock Gamma Range",
                "Разблокировать диапазон",
                "Розблокувати діапазон",
                "Bereich entsperren",
                "Débloquer la plage",
                "Desbloquear rango",
                "Desbloquear intervalo",
                "Odblokuj zakres",
                "Sblocca intervallo",
                "解锁伽马范围",
                "範囲を解除",
                "감마 범위 해제");
            add("DiagUnlockGammaRangeConfirm",
                "Set HKLM\\...\\ICM\\GdiIcmGammaRange = 256 via Windows UAC so strong gamma curves are not clamped? Reboot or sign-out may be required.",
                "Записать HKLM\\...\\ICM\\GdiIcmGammaRange = 256 через UAC, чтобы Windows не ограничивала сильную гамму? Может потребоваться перезагрузка.",
                "Записати HKLM\\...\\ICM\\GdiIcmGammaRange = 256 через UAC, щоб Windows не обмежувала сильну гаму? Може знадобитись перезавантаження.",
                "HKLM\\...\\ICM\\GdiIcmGammaRange = 256 per UAC setzen, damit starke Gamma-Kurven nicht begrenzt werden? Evtl. Neustart nötig.",
                "Définir HKLM\\...\\ICM\\GdiIcmGammaRange = 256 via UAC pour ne pas limiter les fortes courbes gamma ? Redémarrage parfois requis.",
                "¿Establecer HKLM\\...\\ICM\\GdiIcmGammaRange = 256 mediante UAC para no limitar curvas gamma fuertes? Puede requerir reinicio.",
                "Definir HKLM\\...\\ICM\\GdiIcmGammaRange = 256 via UAC para não limitar curvas gama fortes? Pode requerer reinício.",
                "Ustawić HKLM\\...\\ICM\\GdiIcmGammaRange = 256 przez UAC, aby Windows nie ograniczał silnej gammy? Może wymagać restartu.",
                "Impostare HKLM\\...\\ICM\\GdiIcmGammaRange = 256 tramite UAC per evitare il taglio di gamma elevate? Potrebbe servire il riavvio.",
                "是否通过 UAC 设置 HKLM\\...\\ICM\\GdiIcmGammaRange = 256，防止强伽马被系统截断？可能需要重启。",
                "強いガンマが制限されないよう UAC 経由で HKLM\\...\\ICM\\GdiIcmGammaRange = 256 を設定しますか？再起動が必要な場合があります。",
                "강한 감마 제한을 해제하기 위해 UAC로 HKLM\\...\\ICM\\GdiIcmGammaRange = 256을 설정할까요? 재부팅이 필요할 수 있습니다.");
        }

        public static string Tr(string key)
        {
            string lang = CurrentLanguage;
            if (!Loc.ContainsKey(lang)) lang = "EN";

            Dictionary<string, string> dict = Loc[lang];
            if (dict.ContainsKey(key)) return dict[key];

            // Fallback to EN
            if (Loc["EN"].ContainsKey(key)) return Loc["EN"][key];

            return key;
        }
    }
}
