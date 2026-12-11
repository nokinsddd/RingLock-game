using System;
using System.Collections.Generic;

public static class LocalizationService
{
    public static readonly string[] SupportedLanguages = { "ru", "en" };
    public const string DefaultLanguage = "ru";
    public const string FallbackLanguage = "en";
    private static string _currentLanguage = DefaultLanguage;

    public static string CurrentLanguage => _currentLanguage;

    private static readonly Dictionary<string, string> NativeNames = new Dictionary<string, string>
    {
        { "ru", "Русский" },
        { "en", "English" }
    };

    public static string CurrentNativeName => GetNativeName(_currentLanguage);

    public static string GetNativeName(string code)
    {
        if (!string.IsNullOrEmpty(code) && NativeNames.TryGetValue(code, out string name))
            return name;
        return code.ToUpperInvariant(); // на случай языка без эндонима
    }

    // Событие смены языка. Подписываются LocalizedText, LanguageToggleButton, MenuManager.
    public static event Action<string> OnLanguageChanged;

    private static readonly Dictionary<string, Dictionary<string, string>> translations =
        new Dictionary<string, Dictionary<string, string>>
        {
            ["ru"] = new Dictionary<string, string>
            {
                // Menu
                ["menu_title"] = "Ring Lock",
                ["menu_progress"] = "Уровень {0}",
                ["coins_counter"] = "{0}",

                ["play"] = "Играть",
                ["settings"] = "Настройки",
                ["shop"] = "Магазин",
                ["quit"] = "Выход",
                ["back"] = "Назад",
                ["language_label"] = "Язык",
                ["platform_offline"] = "Платформа недоступна. Игра работает в локальном режиме.",
                ["game_loading"] = "Игра ещё загружается.",
                ["save_load_error"] = "Не удалось загрузить прогресс. Сохранение временно недоступно.",
                ["tutorial_title"] = "Как играть",
                ["tutorial_body"] = "Тап меняет направление отмычки.\nПопадай в зелёные зоны и не задевай красные.",
                ["tutorial_ok"] = "Понятно",

                ["music"] = "Музыка",
                ["sfx"] = "Звуки",

                ["shop_locked"] = "Магазин откроется после прохождения {0} уровней",
                ["shop_soon"] = "Магазин скоро будет доступен",

                // Level select
                ["level_select_title"] = "Выбор уровня",

                // Game / Result
                ["win_title"] = "Механизм открыт",
                ["lose_title"] = "Механизм не открыт",
                ["lose_message"] = "Попробуй ещё раз",

                ["next_level"] = "Следующий уровень",
                ["all_levels_completed"] = "Все уровни пройдены",
                ["double_reward"] = "x2 награда\nЗа просмотр рекламы",
                ["second_chance"] = "Второй шанс\nЗа просмотр рекламы",
                ["reward_received"] = "Награда получена",
                ["used"] = "Использовано",
                ["restart"] = "Заново",
                ["menu"] = "В меню",
                ["reward_summary"] = "Награда: {0}",
                ["perfect_count"]  = "Отлично: {0}",
                ["selected_level"] = "Уровень {0}",
                ["taps_count"] = "Попытки: {0}",

                //endless
                ["endless"] = "Выживание",
                ["endless_locked"] = "Режим выживания откроется после прохождения {0} уровней",
                ["endless_gameover"] = "Итог",
                ["endless_score"] = "Очки: {0}",
                ["endless_best"] = "Рекорд: {0}",
                ["endless_combo"] = "Лучшая серия: {0}",
                ["endless_wave"] = "Волна {0}",
                ["endless_restart"] = "Заново",
                ["endless_menu"] = "В меню",
                ["endless_time"] = "Время: {0}",
                ["endless_survived"] = "Прожил: {0} сек",
                ["endless_bonus_normal"] = "+{0} сек",
                ["endless_bonus_perfect"] = "+{0} сек!",
                ["endless_coins_reward"] = "+{0} монет",
                ["endless_new_record"] = "Новый рекорд!",
                ["revive"] = "Второй шанс!",

                ["shop_title"] = "Магазин",
                ["tab_upgrades"] = "Улучшения",
                ["tab_colors"] = "Цвета зон",
                ["tab_effects"] = "Эффекты",
                ["shop_buy_price"] = "Купить · {0}",
                ["shop_maxed"] = "Максимум",
                ["shop_equip"] = "Экипировать",
                ["shop_unequip"] = "Снять",
                ["shop_owned"] = "Куплено",
                ["shop_not_enough"] = "Мало монет",
                ["shop_level"] = "Ур. {0}/{1}",

                // апгрейды
                ["upg_cooldown_title"] = "Быстрая отмычка",
                ["upg_cooldown_desc"] = "Сокращает время восстановления отмычки после поломки.",
                ["upg_starttime_title"] = "Запас времени",
                ["upg_starttime_desc"] = "Добавляет секунды к старту уровня.",
                ["upg_extratap_title"] = "Дополнительная попытка",
                ["upg_extratap_desc"] = "Даёт лишнюю попытку на уровнях с ограничением.",
                ["upg_perfect_title"] = "Бонус за точность",
                ["upg_perfect_desc"] = "Увеличивает награду за идеальные попадания.",

                // косметика (примеры; добавь по числу наборов в asset)
                ["cos_neon_title"] = "Неон",
                ["cos_neon_desc"] = "Яркие циан/маджента цвета зон.",
                ["cos_sunset_title"] = "Иней",
                ["cos_sunset_desc"] = "Холодные белоые/синие цвета цон.",
                ["cos_frost_title"] = "Иней",
                ["cos_frost_desc"] = "Ледяные синие искры попаданий.",
                ["cos_ember_title"] = "Неон",
                ["cos_ember_desc"] = "Неоновые искры от попаданий.",

                //juice
                ["hit_success"] = "+1",
                ["hit_perfect"] = "Отлично!",
                ["hit_miss"] = "Мимо",
                ["hit_bad"] = "Плохо!",
                ["hit_bad_time"] = "-{0} сек",
                ["progress_minus_one"] = "-1 прогресс",

                ["hit_points"] = "+{0}",
                ["hit_perfect_points"] = "Отлично! +{0}",

                ["endless_bonus_normal"] = "+{0} сек",
                ["endless_bonus_perfect"] = "+{0} сек!",

                ["win_title"] = "Механизм открыт",
                ["lose_title"] = "Провал",

                ["leaderboard_endless"] = "Рекорды",
                ["leaderboard_coins"]   = "Богачи", 
                
                //ad
                ["interstitial_countdown"] = "Реклама начнётся через {0} сек",

                // Loading
                ["loading"] = "Загрузка..."
            },

            ["en"] = new Dictionary<string, string>
            {
                // Menu
                ["menu_title"] = "Ring Lock",
                ["menu_progress"] = "Level {0}",
                ["coins_counter"] = "{0}",

                ["play"] = "Play",
                ["settings"] = "Settings",
                ["shop"] = "Shop",
                ["quit"] = "Quit",
                ["back"] = "Back",
                ["platform_offline"] = "Platform is unavailable. The game is running in local mode.",
                ["game_loading"] = "The game is still loading.",
                ["save_load_error"] = "Failed to load progress. Saving is temporarily unavailable.",
                ["tutorial_title"] = "How to play",
                ["tutorial_body"] = "Tap to reverse the pick.\nHit the green zones and avoid the red ones.",
                ["tutorial_ok"] = "Got it",
                ["language_label"] = "Язык",

                ["music"] = "Music",
                ["sfx"] = "SFX",

                ["shop_locked"] = "Shop unlocks after completing {0} levels",
                ["shop_soon"] = "Shop will be available soon",

                // Level select
                ["level_select_title"] = "Select Level",

                // Game / Result
                ["win_title"] = "Mechanism opened",
                ["lose_title"] = "Mechanism failed",
                ["lose_message"] = "Try again",

                ["next_level"] = "Next level",
                ["all_levels_completed"] = "All levels completed",
                ["double_reward"] = "x2 reward \n for watching an ad",
                ["second_chance"] = "Second chance\n for watching an ad",
                ["reward_received"] = "Reward received",
                ["used"] = "Used",
                ["restart"] = "Restart",
                ["menu"] = "Menu",
                ["language_label"] = "Language",
                ["selected_level"] = "Level {0}",
                ["taps_count"] = "Taps: {0}",

                ["reward_summary"] = "Reward: {0}",
                ["perfect_count"]  = "Perfect: {0}",

                //endless
                ["endless"] = "Survival",
                ["endless_locked"] = "Survival unlocks after completing {0} levels",
                ["endless_gameover"] = "Run over",
                ["endless_score"] = "Score: {0}",
                ["endless_best"] = "Best: {0}",
                ["endless_combo"] = "Best streak: {0}",
                ["endless_wave"] = "Wave {0}",
                ["endless_restart"] = "Restart",
                ["endless_menu"] = "Menu",
                ["endless_time"] = "Time: {0}",
                ["endless_survived"] = "Survived: {0}s",
                ["endless_bonus_normal"] = "+{0}s",
                ["endless_bonus_perfect"] = "+{0}s!",
                ["endless_coins_reward"] = "+{0} coins",
                ["endless_new_record"] = "New record!",

                //juice
                ["hit_success"] = "+1",
                ["hit_perfect"] = "Perfect!",
                ["hit_miss"] = "Miss",
                ["hit_bad"] = "Bad!",
                ["hit_bad_time"] = "-{0}s",
                ["progress_minus_one"] = "-1 progress",

                ["hit_points"] = "+{0}",
                ["hit_perfect_points"] = "Perfect! +{0}",

                ["endless_bonus_normal"] = "+{0}s",
                ["endless_bonus_perfect"] = "+{0}s!",

                ["win_title"] = "Mechanism opened",
                ["lose_title"] = "Failed",
                ["revive"] = "Second chance!",

                // shop
                ["shop_title"] = "Shop",
                ["tab_upgrades"] = "Upgrades",
                ["tab_colors"] = "Zone colors",
                ["tab_effects"] = "Effects",
                ["shop_buy_price"] = "Buy · {0}",
                ["shop_maxed"] = "Maximum",
                ["shop_equip"] = "Equip",
                ["shop_unequip"] = "Unequip",
                ["shop_owned"] = "Bought",
                ["shop_not_enough"] = "Not enought money",
                ["shop_level"] = "Lvl. {0}/{1}",

                // upgrades
                ["upg_cooldown_title"] = "Fast lockpick",
                ["upg_cooldown_desc"] = "Reduce lockpick cooldown time.",
                ["upg_starttime_title"] = "Time reserve",
                ["upg_starttime_desc"] = "Add start level seconds.",
                ["upg_extratap_title"] = "Additional tap",
                ["upg_extratap_desc"] = "Provides an extra tap on levels with restrictions..",
                ["upg_perfect_title"] = "Accuracy Bonus",
                ["upg_perfect_desc"] = "Increases the reward for perfect hits.",
                
                //cosmetic
                ["cos_neon_title"] = "Neon",
                ["cos_neon_desc"] = "Bright zone colors.",
                ["cos_sunset_title"] = "frost",
                ["cos_sunset_desc"] = "Cold zone colors.",
                ["cos_frost_title"] = "frost",
                ["cos_frost_desc"] = "Cold colors of tap effects.",
                ["cos_ember_title"] = "Neon",
                ["cos_ember_desc"] = "Neon colors of tap effect.",

                ["leaderboard_endless"] = "Records",
                ["leaderboard_coins"]   = "Richest",

                // ad
                ["interstitial_countdown"] = "ad in {0} s",

                // Loading
                ["loading"] = "Loading..."
            }
        };

    public static void SetLanguage(string code)
    {
        string normalized = NormalizeLanguage(code);

        if (normalized == _currentLanguage)
            return;

        _currentLanguage = normalized;

        OnLanguageChanged?.Invoke(_currentLanguage);
    }

    public static void ApplyResolvedLanguage(string savedCode, Func<string> platformLanguageProvider)
    {
        string code = savedCode;

        if (string.IsNullOrEmpty(code) && platformLanguageProvider != null)
            code = platformLanguageProvider();

        SetLanguage(NormalizeLanguage(code)); // Normalize уже даст дефолт, если пусто/неподдерживаемо
    }

    public static string Get(string key)
    {
        if (translations.TryGetValue(_currentLanguage, out var dict) &&
            dict.TryGetValue(key, out var value))
        {
            return value;
        }

        if (translations.TryGetValue("ru", out var fallback) &&
            fallback.TryGetValue(key, out var fallbackValue))
        {
            return fallbackValue;
        }

        return key;
    }

    public static string Format(string key, params object[] args)
    {
        return string.Format(Get(key), args);
    }

    public static bool HasKey(string key, string languageCode)
    {
        string lang = NormalizeLanguage(languageCode);

        return translations.TryGetValue(lang, out var dict) &&
               dict.ContainsKey(key);
    }

    public static System.Collections.Generic.IEnumerable<string> GetKeys(string languageCode)
    {
        string lang = NormalizeLanguage(languageCode);

        if (translations.TryGetValue(lang, out var dict))
            return dict.Keys;

        return Array.Empty<string>();
    }

    public static string NormalizeLanguage(string code)
    {
        if (string.IsNullOrEmpty(code))
            return DefaultLanguage;

        code = code.Trim().ToLowerInvariant();

        for (int i = 0; i < SupportedLanguages.Length; i++)
            if (SupportedLanguages[i] == code)
                return code;

        if (code.StartsWith("ru")) return "ru";
        if (code.StartsWith("en")) return "en";

        return FallbackLanguage;
    }

    public static string GetNextLanguage(string code)
    {
        if (SupportedLanguages.Length == 0)
            return DefaultLanguage;

        int idx = Array.IndexOf(SupportedLanguages, NormalizeLanguage(code));
        if (idx < 0)
            return SupportedLanguages[0];

        return SupportedLanguages[(idx + 1) % SupportedLanguages.Length];
    }
}