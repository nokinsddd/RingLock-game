# Задача для VS Code Chat: оптимизация RingLock (актуальный билд) и удаление нейрокомментариев

## Контекст

- Проект: `~/UnityProjects/RingLock-actual`
- Unity: **6000.3.2f1**, ветка `PYGIntegration`, 38 собственных скриптов.
- Сцены: `Menu`, `Game`, `Endless`.
- Правим только `Assets/Scripts/**/*.cs`.
- **Не трогать:** `Assets/PluginYourGames/**`, `Assets/TextMesh Pro/**`, `Assets/Settings/**`, сцены и префабы без необходимости.
- Проект — пет-проект, коммерческого релиза нет; цель — чище и быстрее, без изменения поведения.

## Главное правило

**Не менять поведение, публичные API, имена `[SerializeField]`-полей, сцены и префабы.** Если для фикса нужно менять сцену/префаб — остановись и объясни.

---

## Цель 1. Оптимизация

Сначала просканируй (в системе нет `rg`, используй `grep`):

```bash
grep -R -n --include='*.cs' -E 'void Update|UpdateHUD|string\.Format|\$"|GetComponent|GameObject\.Find|Camera\.main|Instantiate|Destroy\(|new Gradient|Resources\.Load|PlayerPrefs|Debug\.Log' Assets/Scripts
```

### 1. `GameManager` — HUD и Update

Файл: `Assets/Scripts/Gameplay/GameManager.cs`

- `Update()` (≈ строка 279) каждый кадр вызывает `UpdateHUD()`.
- `UpdateHUD()` (≈ 1693) каждый кадр:
  - `timerText.text = Mathf.CeilToInt(timeLeft).ToString();` — строка + `ToString`;
  - `progressText.text = $"{successCount}/{targetSuccess}";` — интерполяция;
  - `LevelText.text = LocalizationService.Format("selected_level", selectedLevel);` — `string.Format` + `params object[]` (boxing);
  - `coinsText.text = save.coins.ToString();`
  - `tapsText.text = LocalizationService.Format("taps_count", ...)` и `SetActive` каждый кадр.
- `UpdateInterstitialCountdownText()` (≈ 1681) вызывает `LocalizationService.Format` при каждом тике.

**Что сделать:**
- Обновлять HUD не каждый кадр, а по таймеру (например, 10 раз в секунду) и/или только при изменении значений.
- Кэшировать последние `timeLeft`, `successCount`, `coins`, `tapsLeft`, `selectedLevel`; не пересобирать строку, если значение не изменилось.
- Для TMP использовать `SetText("{0}", value)` / `SetText("{0}/{1}", a, b)`, чтобы уменьшить аллокации.
- `tapsText.gameObject.SetActive` вызывать только при смене состояния.
- `LocalizationService.Format` не трогать глобально (меню), но в HUD заменить на кэш/прямой текст.

### 2. `Zone` — визуал, LineRenderer, градиенты

Файл: `Assets/Scripts/Gameplay/Zone.cs`

- `Update()` (≈ 152) каждый кадр: `UpdatePulse`, `UpdateMovement`, `UpdateInvisibility`.
- `RefreshVisual()`/`ApplyVisual()`:
  - `visual.GetComponent<SpriteRenderer>()` вызывается на каждый refresh (≈ 417);
  - `lineRenderer = visual.GetComponent<LineRenderer>()` (≈ 426) — закэшировать;
  - `lineRenderer.useWorldSpace`, `alignment`, `startWidth`, `endWidth`, `sortingOrder` и т.п. выставляются каждый refresh — выставить один раз;
  - `new Gradient()` в `SetSolidGradient` — закэшировать готовые градиенты (success/bad/perfect/bonus), не создавать каждый раз;
  - `transform.localPosition/localScale`, `visual.local...` — выставлять только при изменении.
- `SetArcWidth()` вызывается каждый кадр при сужении/росте; добавить early-out, если ширина изменилась меньше чем на `0.01f`.
- `SetAngle()` вызывает `RefreshVisual()`; для чистого поворота достаточно `ApplyAngle()` — проверить, не ломает ли это perfect/bonus визуал.
- `ApplyInvisibilityAlpha()` каждый кадр меняет прозрачность; кэшировать материал/градиент, не создавать массивы/градиенты.
- `GetSegmentCount`/`GetArcPoint` не должны аллоцировать.

### 3. `EndlessGameManager` — 1200+ строк

Файл: `Assets/Scripts/Gameplay/EndlessGameManager.cs`

- Проверить те же паттерны: HUD-строки, `LocalizationService.Format`, `ToString`, `GetComponent`, `new`, `Instantiate`, `Debug.Log`.
- Пул зон: `Instantiate` (≈ 1210) только при пустом пуле; **prewarm** в старте/сбросе забега.
- `List`/`Queue` инициализировать с capacity.
- Не запускать несколько корутин респавна одновременно; проверить флаги.
- Валидация углов и динамика зон — не добавлять LINQ, не создавать массивы в цикле.

### 4. `JuiceManager` — эффекты и камера

Файл: `Assets/Scripts/Gameplay/JuiceManager.cs`

- `Camera.main` уже кэшируется (≈ 86) — сохранить.
- `Instantiate` (≈ 627) только при пустом пуле эффектов; **prewarm** популярных эффектов.
- `LateUpdate`/`UpdateCameraShake` — без `new` и LINQ в кадре.
- Проверить `Release`/`Destroy` (≈ 645): не destroy'ить объекты, которые должны остаться в пуле.

### 5. Меню и магазин

- `MenuManager`, `LevelSelectManager` (≈ 136), `ShopManager` (≈ 199) создают UI-элементы через `Instantiate`.
- Для меню это не hot path, но можно **prewarm** пул кнопок/карточек и переиспользовать.
- `LocalizationService.Format` в меню — ок, но не вызывать в `Update`.

### 6. Логи и платформа

- `GameManager` (≈ 542/544) — `Debug.Log` про interstitial; убрать или закрыть `debugLogs`/`#if UNITY_EDITOR`.
- `YandexGamesPlatformService` (≈ 118/155/190/221) — логи на каждый save/load; закрыть `debugLogs` или `#if UNITY_EDITOR`.
- `TapInput` уже имеет `debugLogs` — не трогать.
- `Zone` `Debug.LogWarning` — оставить только для реальных ошибок конфигурации.

### 7. Уже исправлено в optimization

- `LocalizedText` на `TitleText`: убран `[RequireComponent(typeof(TMP_Text))]` — компонент поддерживает и TMP, и legacy `Text`.
- `DontDestroyOnLoad` у `PlatformBootstrap`: вызов только для root-объекта, warning ушёл.
- Удалены неиспользуемые поля: `GameManager.baseCoins`, `GameManager.brokenPickPenalty`, `Zone.pulseDuration`, `Zone.pulseWidthMultiplier`.
- `MusicManager.Awake` больше не пишет большой `Debug.Log`.
- `TapInput` использует `debugLogs` — не трогать.

### 8. Осталось проверить

- `MusicManager.PlayGameplay: gameplayClip == null` — это предупреждение о незаполненном клипе, не ошибка компиляции. Если клип не нужен, warning можно оставить или убрать.
- Убедись, что после изменений нет новых `CS`-ошибок и `MissingReferenceException`.

### 9. Проверка

- Открой проект в Unity, дождись компиляции, проверь Console.
- Пройди `Menu → Game → Endless`: win, lose, restart, second chance, double reward, магазин, настройки.
- Если доступен Profiler — сними `GC Alloc` до/после, покажи цифры.
- Если тесты есть — запусти; если нет, опиши ручной чек-лист.
- В Console не должно быть ошибок компиляции; предупреждение о `gameplayClip` допустимо.

---

## Цель 2. Удалить нейрокомментарии

**Нейрокомментарий** — это `//`-комментарий, который:
- пересказывает код («проверяем пересечение», «спавним зону», «возвращаем в пул»);
- объясняет очевидное;
- рассказывает историю («раньше отсюда и был вылет», «как в кампании», «намеренно»);
- содержит разговорные вставки, «ВАЖНО», «НОВОЕ», «1) … 2) …»;
- является баннером-разделителем `// ============================================================`;
- закомментированный код.

### Что делать

- Удалить такие комментарии в `Assets/Scripts/**/*.cs`.
- **Не трогать** `[Tooltip]`, `[Header]`, `[SerializeField]`, `[Range]` — это метаданные инспектора.
- **Не трогать** `Assets/PluginYourGames/**`.
- Если комментарий фиксирует **неочевидный инвариант** (радиус от кончика отмычки, окно невидимости, приоритет bad-зоны), оставь короткий `// why: ...` **только если без него код можно понять неправильно**. Если сомневаешься — удали и опиши в отчёте.
- `TODO`/`FIXME` оставить только с конкретным действием; иначе удалить.

### Где особенно много

- `EndlessGameManager.cs` — ~62 комментария.
- `JuiceManager.cs` — ~22.
- `LocalizationService.cs` — ~20.
- `GameManager.cs` — ~15.
- `LanguageToggleButton.cs` — ~12.
- `Zone.cs` — ~10.
- `MusicManager.cs` — ~9.
- `ShopManager.cs` — ~7, `ShopService.cs` — ~6.
- `ShopItem.cs`, `SaveData.cs`, `MockPlatformService.cs`, `MenuManager.cs` — по 3–4.

### Отчёт

- Сколько комментариев удалено.
- Какие файлы изменены.
- Какие комментарии оставлены и почему.
- Изменения поведения — **должно быть ноль**.

---

## Порядок работы

1. Просканируй проект `grep`-командами выше.
2. Прочитай `GameManager.cs`, `EndlessGameManager.cs`, `Zone.cs`, `JuiceManager.cs`, `MenuManager.cs`.
3. Делай маленькими партиями:
   - HUD/строки;
   - `Zone`/LineRenderer/градиенты;
   - пулы/prewarm;
   - логи;
   - комментарии.
4. После каждой партии — компиляция/Console.
5. В конце — `git diff --stat` и краткий отчёт.

## Критерии приёмки

- В `Update`/`UpdateHUD` нет создания строк каждый кадр.
- В per-frame коде нет `GetComponent`, `Camera.main`, LINQ, `new` массивов/градиентов.
- Пулы прогреты; во время игры нет `Instantiate` после старта (кроме крайних случаев).
- `Menu → Game → Endless` работает; win/lose/restart/second chance/double reward не сломаны.
- В собственных скриптах не осталось нейрокомментариев и закомментированного кода.
- Изменения reviewable: без массовых переименований и переформатирования.

## Чего не делать

- Не переписывать архитектуру «на чистовик».
- Не менять `[SerializeField]`-имена и структуру сцен/префабов.
- Не трогать сторонние плагины.
- Не добавлять новые пакеты без необходимости.
- Не «оптимизировать» то, что не в hot path, если это не даёт измеримого эффекта.
