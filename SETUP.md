# RingLock — актуальный проект

## Что это

- Путь: `~/UnityProjects/RingLock-actual`
- Unity: **6000.3.2f1**
- Ветка: `PYGIntegration`
- Сцены: `Menu`, `Game`, `Endless`
- 38 собственных скриптов; есть магазин, уровни, endless, Yandex-плагин, WebBuild.

Старый клон `~/UnityProjects/RingLock-game` — это минимальная GitHub-версия, она **устарела**. Работаем с `RingLock-actual`.

## MCP

- В проект добавлен `com.unity.pipeline` 1.0.1.
- VS Code / GitHub Copilot:

```text
~/.vscode/mcp.json
```

Сервер `unity` указывает на:

```text
/home/nksdd/UnityProjects/RingLock-actual
```

Запуск Editor:

```bash
~/Unity/run-editor.sh -projectPath ~/UnityProjects/RingLock-actual
```

После запуска Editor в VS Code сделай **MCP: Reload** / перезагрузи окно.

## VS Code Chat

Промпт для оптимизации и удаления нейрокомментариев:

```text
~/UnityProjects/RingLock-actual/VSCODE_CHAT_OPTIMIZATION.md
```

Он учитывает реальные hot path: `GameManager.UpdateHUD`, `Zone.Update/RefreshVisual`, `EndlessGameManager`, `JuiceManager`, `MenuManager`, `ShopManager`, логи Yandex-плагина.

## Известные предупреждения

- `LocalizedText` на `TitleText`: `RequireComponent(TMP_Text)`, но объект использует legacy `Text`.
- `DontDestroyOnLoad` у `PlatformBootstrap`: компонент на дочернем объекте.
- Неиспользуемые поля: `baseCoins`, `brokenPickPenalty`, `pulseDuration`, `pulseWidthMultiplier`, `usePluginAutoPause`.
- `MusicManager.Awake` пишет большой лог.

Они перечислены в промпте; можно исправить отдельной задачей.

## Git

Ветка `PYGIntegration` содержит много изменённых файлов (включая `PluginYourGames`). **Не коммитить и не пушить без review.** Для экспериментов создай отдельную ветку:

```bash
cd ~/UnityProjects/RingLock-actual
git checkout -b optimization-and-cleanup
```
