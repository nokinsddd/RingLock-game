# RingLock

**RingLock** — мобильная 2D-аркада на Unity: вращающаяся отмычка, тап меняет направление, нужно попадать в успешные дуги и не задевать плохие. Есть кампания по уровням и бесконечный режим с очками, комбо и таблицей лидеров.

Проект — пет-проект / pre-release. Публичного релиза нет; WebGL-сборка готовится под Yandex Games.

---

## Содержание

- [Скриншоты](#скриншоты)
- [Геймплей](#геймплей)
- [Режимы](#режимы)
- [Возможности](#возможности)
- [Стек](#стек)
- [Структура проекта](#структура-проекта)
- [Быстрый старт](#быстрый-старт)
- [Сборка под Yandex Games](#сборка-под-yandex-games)
- [Архитектура](#архитектура)
- [Сохранения](#сохранения)
- [Локализация](#локализация)
- [Оптимизация](#оптимизация)
- [Известные ограничения](#известные-ограничения)
- [Разработка](#разработка)
- [Credits](#credits)

---

## Скриншоты

| Кампания | Endless |
|---|---|
| <img src="docs/screenshots/gameplay-campaign.png" width="280" alt="Кампания: уровень, таймер и кольцо с зонами"> | <img src="docs/screenshots/gameplay-endless.png" width="280" alt="Endless: волна, время и очки"> |

---

## Геймплей

- Отмычка вращается по кольцу.
- **Тап / клик** меняет направление вращения.
- На кольце есть **успешные** (зелёные) и **плохие** (красные) дуги.
- Попадание в успешную дугу даёт очко; плохая — штраф.
- Успешные зоны постепенно сужаются, плохие растут.
- В кампании есть **perfect-зоны**: маленькая золотая зона внутри успешной, даёт бонус к награде.
- На части уровней включаются **движущиеся** и **мигающие** зоны, а также ограничение на количество тапов.

## Режимы

### Кампания

- Уровни из `LevelDatabase` / `LevelConfig`.
- Цель — набрать нужное число успешных попаданий за отведённое время.
- Награда — монеты; за perfect-попадания — бонус.
- После победы: следующий уровень, удвоение награды за рекламу, второй шанс после поражения.
- Выбор уровня — через `LevelSelectManager`.

### Endless (выживание)

- Очки, таймер, серия (combo) и волны сложности.
- Бонусные зоны дают дополнительное время.
- Плохая зона отнимает время и сбрасывает серию.
- После забега — результат, рекорд, монеты, таблица лидеров.
- Отдельная сцена `Endless`.

## Возможности

- Кампания и endless-режим.
- Perfect-попадания и бонусы к награде.
- Движущиеся и мигающие зоны.
- Ограниченные тапы на уровнях.
- Магазин:
  - апгрейды: cooldown отмычки, стартовое время, дополнительные тапы, бонус за perfect;
  - косметика: цвета зон и эффекты попаданий.
- Монеты, прогресс, звёзды по уровням.
- Локализация **RU / EN**, переключатель языка.
- Музыка и SFX с сохранением настроек.
- Yandex Games: облачные сохранения, таблицы лидеров, interstitial и rewarded-реклама, auto-pause, Game Ready.
- WebGL-шаблон Yandex Games.
- Портретная ориентация **9/16**.

## Стек

- **Unity 6000.3.2f1**
- **C#**
- **URP 2D**
- **Input System** + legacy Input Manager (проект поддерживает оба пути)
- **TextMeshPro**
- **Yandex Games SDK** через **PluginYourGames (PYG)**
- **WebGL**
- Git / GitHub

## Структура проекта

```text
Assets/
  Scenes/
    Menu.unity
    Game.unity
    Endless.unity
  Scripts/
    Core/          AudioFocusManager
    Data/          SaveData, SaveKeys, SaveService
    Gameplay/      GameManager, EndlessGameManager, Zone, PickController, TapInput, JuiceManager
    Levels/        LevelConfig, LevelDatabase, LevelMechanic, LevelNodeType
    Menu/          MenuManager, LevelSelectManager, LocalizationService, LocalizedText,
                   LanguageToggleButton, MusicManager
    Platform/      IPlatformService, PlatformBootstrap, MockPlatformService,
                   YandexGamesPlatformService, SavesYG, LeaderboardService,
                   InterstitialCounter, YandexSdkWatcher, WebGLContextMenuBlocker
    Services/      InterstitialScheduler
    Shop/          ShopDatabase, ShopItem, ShopItemView, ShopManager, ShopService
    UI/            ButtonJuice, ToggleSound, ToggleSpriteSwapper
  Prefabs/
  PluginYourGames/  сторонний Yandex SDK
  Settings/         URP-настройки
  WebGLTemplates/   YandexGames
ProjectSettings/
Packages/
```

## Быстрый старт

1. Установи **Unity 6000.3.2f1** (через Unity Hub или Unity CLI).
2. Открой проект:

```bash
~/Unity/run-editor.sh -projectPath ~/UnityProjects/RingLock-actual
```

3. Дождись импорта ассетов и компиляции.
4. Открой `Assets/Scenes/Menu.unity`.
5. Нажми **Play**.

Если Unity не стартует на Ubuntu 26.04 из-за `libxml2.so.2`, используй обёртку `~/Unity/run-editor.sh` — она подставляет совместимую библиотеку.

### Управление

- **Тап / левая кнопка мыши** — сменить направление отмычки.
- **UI-кнопки** — меню, настройки, магазин, выбор уровня, рестарт.

## Сборка под Yandex Games

- Платформа: **WebGL**.
- Шаблон: **YandexGames** (`Assets/WebGLTemplates/YandexGames`).
- PYG-настройки: `Assets/PluginYourGames/Resources/SettingsYG2.asset`.
- Платформенные настройки: `Assets/PluginYourGames/Platforms/YandexGames/YandexGames.asset`.

Что настроено:

- **Портретная ориентация**: PlayerSettings — только Portrait; PYG `fixedAspectRatio = true`, `aspectRatio = 9/16`.
- **Cloud saves**: `saveCloud = true`, `saveLocal = false`; проект использует `SaveService` + `SavesYG`.
- **Leaderboards**: `endless_score`, `coins`.
- **Interstitial**: первый показ выключен, интервал 60 секунд; проект дополнительно использует `InterstitialScheduler`.
- **Auto-pause**: включён; `AudioFocusManager` синхронизирован с PYG.
- **WebGL-шаблон Yandex Games** и архивирование сборки.
- **Game Ready** отправляется через `PlatformBootstrap`.

Сборка:

```text
File → Build Settings → WebGL → Build
```

Для Yandex Games используй шаблон `YandexGames` и загружай содержимое `Build/` в черновик игры.

## Архитектура

### Игровой цикл

- `GameManager` — кампания: состояние `Playing / Win / Lose`, таймер, очки, зоны, награды, second chance, реклама, переходы.
- `EndlessGameManager` — endless: таймер, очки, combo, волны, бонусные зоны, результат, лидерборд.
- `Zone` — дуга на кольце: тип, угол, ширина, perfect-зона, движение, невидимость, пульс, отрисовка через `LineRenderer`.
- `PickController` — вращение отмычки и поломка/cooldown.
- `TapInput` — touch/mouse, проверка UI, событие `OnTap`.
- `JuiceManager` — партиклы, звуки, тряска камеры, пул эффектов.

### Данные и прогресс

- `LevelDatabase` / `LevelConfig` — параметры уровней: цель, время, скорость, зоны, механики, награда.
- `SaveData` — монеты, открытые уровни, звёзды, апгрейды, косметика, рекорд, настройки.
- `SaveService` — загрузка/сохранение, облако и локальный fallback.
- `SavesYG` — мост к Yandex Storage.

### Платформа

- `IPlatformService` — контракт платформы.
- `PlatformBootstrap` — инициализация, Game Ready, выбор реализации.
- `MockPlatformService` — редактор/локальный режим.
- `YandexGamesPlatformService` — Yandex SDK: сохранения, реклама, язык, лидерборды.
- `LeaderboardService` — таблицы лидеров.
- `InterstitialScheduler` / `InterstitialCounter` — частота interstitial.

### UI

- `MenuManager` — меню, настройки, магазин, загрузка, тосты.
- `LevelSelectManager` — сетка уровней.
- `ShopManager` / `ShopService` / `ShopItemView` — магазин.
- `LocalizationService` / `LocalizedText` / `LanguageToggleButton` — RU/EN.
- `ButtonJuice` / `ToggleSound` / `ToggleSpriteSwapper` — звук и анимация UI.
- `MusicManager` — музыка и тики.

## Сохранения

`SaveData` версионируется (`version = 1`) и хранит:

- монеты, открытый/выбранный уровень, звёзды;
- апгрейды: cooldown, стартовое время, доп. тапы, perfect-бонус;
- косметику: цвета зон, эффекты попаданий;
- рекорд endless, лучший баланс монет;
- язык, музыку, SFX, туториал.

`SaveService`:

1. Пытается загрузить облако через `IPlatformService`.
2. При ошибке/отсутствии платформы использует `PlayerPrefs`.
3. Сохраняет JSON и обновляет `updatedAt`.

## Локализация

- `LocalizationService` — словари RU/EN и `Format`.
- `LocalizedText` — компонент для TMP и legacy Text.
- `LanguageToggleButton` — ручной выбор языка.
- Язык по умолчанию берётся из платформы; fallback — русский.

## Оптимизация

В рамках оптимизации сделано:

- **HUD не обновляется каждый кадр**: `GameManager` и `EndlessGameManager` обновляют HUD по интервалу (`hudUpdateInterval = 0.1f`) и только при изменении значений.
- **Кэширование строк**: таймер, прогресс, уровень, монеты, тапы не пересобираются, если значение не изменилось.
- **Zone**:
  - кэшируются `SpriteRenderer`, `LineRenderer`, статические свойства;
  - градиент переиспользуется, без `new Gradient` на каждый refresh;
  - `SetArcWidth` имеет early-out при изменении меньше `0.01`;
  - `SetAngle` не перестраивает геометрию, только поворачивает transform.
- **Пулы**: зоны и эффекты переиспользуются; `Instantiate` — только при пустом пуле.
- **Логи**: убраны шумные `Debug.Log` из `MusicManager` и interstitial; `TapInput` использует `debugLogs`.
- **Ориентация**: PlayerSettings — только Portrait; PYG — 9/16.

Осталось на будущее:

- пул UI-элементов для магазина/выбора уровней;
- profiler-замеры GC Alloc на слабых устройствах;
- дальнейшая оптимизация `LineRenderer` при большом числе зон.

## Известные ограничения

- Коммерческого релиза нет; проект в pre-release.
- `YandexGamesPlatformService` и PYG-модули требуют WebGL и Yandex SDK; в редакторе используется `MockPlatformService`.
- Часть эффектов и UI завязана на сцены; при изменении структуры сцен проверяй ссылки в инспекторе.
- В репозитории есть изменения от Windows-сборки (CRLF, PYG-модули); не коммить их без review.
- `usePluginAutoPause` используется только в WebGL-сборке; в редакторе может давать warning.

## Разработка

- Ветка: `PYGIntegration`.
- Для экспериментов создавай отдельную ветку:

```bash
git checkout -b optimization-and-cleanup
```

- Промпт для VS Code Chat по оптимизации и удалению нейрокомментариев:

```text
VSCODE_CHAT_OPTIMIZATION.md
```

- MCP для Unity:

```text
~/.vscode/mcp.json
```

Сервер `unity` указывает на `~/UnityProjects/RingLock-actual`.

## Credits

- Unity 6000.3.2f1, URP, TextMeshPro.
- **PluginYourGames** — Yandex Games SDK.
- Музыка/звуки и сторонние ассеты — согласно лицензиям в проекте.

## Автор

Никита Сорокин

- GitHub: [github.com/nokinsddd](https://github.com/nokinsddd)
- Telegram: [@noknsd](https://t.me/noknsd)
- Email: nk.sorokin98@gmail.com
