# RingLock

**RingLock** — мобильная 2D-аркада на Unity: отмычка вращается по кольцу, тап меняет направление, а игрок попадает в успешные дуги и избегает плохих. Есть кампания по уровням и бесконечный режим с очками, комбо и лидербордом.

Проект — pet-project / pre-release. Целевая платформа — WebGL, Yandex Games.

## Скриншоты

| Кампания | Endless |
|---|---|
| <img src="docs/screenshots/gameplay-campaign.png" width="280" alt="Кампания: уровень, таймер и кольцо с зонами"> | <img src="docs/screenshots/gameplay-endless.png" width="280" alt="Endless: волна, время и очки"> |

## Возможности

- **Кампания** — 50 уровней с растущей сложностью, целями по попаданиям и таймером.
- **Endless** — выживание на время: очки, серия, волны, бонусные зоны и рекорд.
- **Perfect-зоны** — маленькая золотая зона внутри успешной даёт бонус к награде.
- **Механики уровней** — движущиеся, мигающие и сужающиеся зоны, ограниченные тапы, боссы.
- **Магазин** — апгрейды отмычки, стартового времени и perfect-бонуса; косметика зон и эффектов.
- **Прогрессия** — монеты, звёзды за уровни, рекорд endless, открытие уровней и режимов.
- **Туториал** — короткое обучение при первом запуске.
- **Локализация** — RU / EN с автоопределением языка и ручным переключателем.
- **Yandex Games** — облачные сохранения, лидерборды, interstitial/rewarded-реклама, auto-pause и Game Ready.
- **Мобильный формат** — портретная ориентация 9/16.

## Стек

- Unity **6000.3.2f1**
- C#
- URP 2D
- TextMeshPro
- Input System + legacy Input Manager
- PluginYourGames 2 (PYG 2.01+) для Yandex Games
- WebGL

## Архитектура

### Сцены

- `Menu` — главное меню, настройки, магазин, выбор уровня.
- `Game` — кампания.
- `Endless` — бесконечный режим.

### Игровой цикл

- `GameManager` — состояние кампании, таймер, очки, зоны, награды, second chance и реклама.
- `EndlessGameManager` — таймер, очки, combo, волны, бонусные зоны и результат.
- `Zone` — дуга на кольце: success/bad, perfect-зона, движение, невидимость, отрисовка через `LineRenderer`.
- `PickController` — вращение отмычки и cooldown после поломки.
- `TapInput` — touch/mouse и проверка попадания по UI.
- `JuiceManager` — партиклы, звуки, тряска камеры и пул эффектов.

### Данные и уровни

- `LevelDatabase` / `LevelConfig` — параметры уровней и волн.
- `SaveData` — монеты, прогресс, звёзды, апгрейды, косметика, рекорд и настройки.
- `SaveService` — загрузка/сохранение через `IPlatformService`; в WebGL единственный источник истины — PYG Storage. Ошибка чтения облака не приводит к перезаписи прогресса.
- `SaveService` различает `Success / Empty / Error / NotReady` и сохраняет через callback.

### Платформа

- `IPlatformService` — контракт платформы.
- `PlatformBootstrap` — инициализация, Game Ready и Gameplay API.
- `MockPlatformService` — редактор и локальный режим.
- `YandexGamesPlatformService` — сохранения, реклама, язык и лидерборды Yandex Games.
- `LeaderboardService` — `endless_score` и `coins`.

### UI

- `MenuManager` — меню, настройки, загрузка и тосты.
- `LevelSelectManager` — выбор уровня.
- `ShopManager` / `ShopService` / `ShopItemView` — магазин.
- `LocalizationService` / `LocalizedText` / `LanguageToggleButton` — RU/EN.
- `MusicManager` — музыка и тики.
- `ButtonJuice` / `ToggleSound` / `ToggleSpriteSwapper` — звук и анимация UI.

### Структура

```text
Assets/
  Scenes/            Menu, Game, Endless
  Scripts/
    Core/            AudioFocusManager
    Data/            SaveData, SaveKeys, SaveService
    Gameplay/        GameManager, EndlessGameManager, Zone, PickController, TapInput,
                     JuiceManager, TutorialOverlay
    Levels/          LevelConfig, LevelDatabase, LevelMechanic, LevelNodeType
    Menu/            MenuManager, LevelSelectManager, LocalizationService,
                     LocalizedText, LanguageToggleButton, MusicManager
    Platform/        IPlatformService, PlatformBootstrap, MockPlatformService,
                     YandexGamesPlatformService, LeaderboardService, SavesYG
    Services/        InterstitialScheduler
    Shop/            ShopDatabase, ShopItem, ShopItemView, ShopManager, ShopService
    UI/              ButtonJuice, ToggleSound, ToggleSpriteSwapper
  Editor/            ProjectValidator, SaveServiceSmokeTest, генераторы уровней
  Data/              LevelDatabase, EndlessWaves
  PluginYourGames/   сторонний Yandex SDK
  WebGLTemplates/    YandexGames
```

## Быстрый старт

1. Установи **Unity 6000.3.2f1**.
2. Открой проект:

```bash
~/Unity/run-editor.sh -projectPath ~/UnityProjects/RingLock-actual
```

3. Дождись импорта ассетов и компиляции.
4. Открой `Assets/Scenes/Menu.unity`.
5. Нажми **Play**.

Если Unity не запускается на Ubuntu из-за `libxml2.so.2`, используй обёртку `~/Unity/run-editor.sh` — она подставляет совместимую библиотеку.

### Управление

- **Тап / левая кнопка мыши** — сменить направление отмычки.
- **UI-кнопки** — меню, настройки, магазин, выбор уровня и рестарт.

## Сборка

- Платформа: **WebGL**.
- Шаблон: **YandexGames** (`Assets/WebGLTemplates/YandexGames`).
- Настройки PYG: `Assets/PluginYourGames/Resources/SettingsYG2.asset`.
- Сборка: `File → Build Settings → WebGL → Build`.
- Для Yandex Games загрузи содержимое `Build/` в черновик игры.

## Автор

Никита Сорокин

- GitHub: [github.com/nokinsddd](https://github.com/nokinsddd)
- Telegram: [@noknsd](https://t.me/noknsd)
- Email: nk.sorokin98@gmail.com
