# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

「アイリージュ！～あなたが導く恋模様～」 (AILeadYou): a Japanese raising-sim / visual-novel hybrid built in **Unity 6000.3.6f1** with URP. The player is guided through a calendar (starting 2025/04/05), trains parameters on operable days, and hits scripted scenario events with heroines (律花 / 零 / 澄瑠 / なじみ). Code comments, logs and identifiers for scenes/assets are in Japanese.

Design specs live as Excel/Word files under `外部連絡用/仕様関連/`: `仕様書リスト.xlsx` (index), `ゲームシステムまとめ.docx` (overview), and subfolders `全体/` (game overview, title/menu/option/gallery UI), `ゲームシステム/` (parameters, training menu, outings, dates, part-time job, items, characters, system), `シナリオ・テキスト/` (scenario overview + one file per heroine). Consult them for intended behavior; they are binary, so use a script (e.g. `openpyxl`, `python-docx`) to read them. Many specs describe features not yet implemented in code.

## Building / running

There is no CLI build, lint, or test setup — the project is opened and run from the Unity Editor (no Unity install in the cloud container, so C# cannot be compiled here). `com.unity.test-framework` is installed but no tests exist. `Assets/AppMain/100_Test/` is a scratch area, not a test suite. The `.csproj`/`.slnx` files are Unity-generated.

Scenes live next to their scripts: `Assets/AppMain/00_Title`, `01_Home`, `02_Game`, `03_Training` (each `NN_Name/NN_Name.unity` + `Script/`). Scene names are passed as strings to `ChangeScene(...)` (e.g. `"02_Game"`, `"03_Training"`, `"00_Title"`), so renaming a scene requires updating those call sites and Build Settings.

Third-party libraries: UniTask (git package), DOTween (`Assets/Plugins/Demigiant`), UniRx (`Assets/Plugins/UniRx`), TextMesh Pro. Async code uses `UniTask` throughout (`.Forget()` for fire-and-forget); animations use DOTween.

## Architecture

### Scene / View framework (`99_Common/Script/Base`)
- `SceneBase` (MonoBehaviour per scene) owns a serialized `viewList` of `ViewBase`s. It activates `initialViewIndex` on Start; `ChangeView(index)` and `ChangeScene(name)` run the current view's `OnViewClosed` + `UITransition` fade-out before switching.
- `ViewBase` subclasses (`TitleView`, `HomeView`, `GameView`, `TrainingView`, …) override `OnViewOpened`/`OnViewClosed` and reach their scene via `Scene`. `ViewBase` also holds JSON save/load (`Save`/`Load` → `Application.persistentDataPath/savedata/savedata.json`, using `SaveData`).
- `UITransition` (CanvasGroup fade) is fetched by `GetComponent` on the view.

### Day loop (`99_Common/Script/DayManager`)
- `GameCalendar` lives on the `TrainingView` GameObject in `03_Training` (not persistent; it is rebuilt each time the scene loads). `GameCalendar.Instance` is the current scene's instance. State that must survive scene changes goes through `SaveData` (`CurrentDateString`, `HandledEventDateString`) or the static `GameCalendar.CurrentEventScenarioId`. Do not add `DontDestroyOnLoad` / duplicate-destroy logic: the object is not a root, and destroying it would destroy `TrainingView`.
- Weekends/holidays are "operable". `TrainingView.OnViewOpened` loads the save and calls `ResumeProgress()`, which fires a pending event for the day or auto-skips weekdays (calling `TrainingView.ExecuteRandomWeekdayAction()` and waiting for `OnWeekdayActionComplete()`). `AdvanceToNextDay()` moves one day then calls `ResumeProgress()`; both refuse to run while progress is already running.
- Events are registered per date in `RegisterDefaultEvents()` (`RegisterEvent(month, day, name, scenarioId)`), every time the calendar wakes. When one fires, `TriggerEvent` marks the date handled, sets `CurrentEventScenarioId` and loads `02_Game`. `GameView` plays that scenario, or the opening (`OpeningScenarioId`, default `Test_001`) when there is none (new game from Home). `ScenarioManager.OnScenarioEnd` calls `GameCalendar.ClearCurrentEvent()` and returns to `03_Training`.

### Scenario playback (`99_Common/Script/ScenarioManager` + `02_Game/Script`)
- `ScenarioConfig` (ScriptableObject, e.g. `02_Game/Scenarios/OpeningScenario.asset`) maps `scenarioId` → `ScenarioNode { sheetId, sheetName, nextScenarioIds[] }`. Branching: the first choice index made during a node selects `nextScenarioIds[choice]`; with no choice and exactly one next ID it continues linearly.
- Scenario text is **fetched at runtime from Google Sheets** (`SpreadSheetReader.LoadSpreadSheet` → `docs.google.com/spreadsheets/d/{id}/gviz/tq?tqx=out:csv&sheet={name}`), so playback needs network access and edits to dialogue happen in the spreadsheet, not the repo.
- CSV columns map in fixed order to `StoryData`: Place, Name, Talk, Left, Center, Right, Effect, soundEffect, BGM. The parser hand-handles quoting (`<br>` for in-cell newlines, `<c>` for in-cell commas) and replaces `<User>` with the player name (currently hardcoded).
- `TalkWindow` interprets rows: `Name` is a character number resolved via `CharacterData`; `Name == "30"` means a choice row whose `Talk` is a comma-separated option list (shown via `SelectButtonDialog`). Character slots use `"<character>|<variant>"`; `Effect` uses `"<Jump|Shake>|<Left|Center|Right>"` (`EffectData`); SE/BGM/background names resolve via `SoundEffectData`, `BGMData`, `BackgroundData` ScriptableObjects.

### Parameters
- `PlayerParameter` (MonoBehaviour): topic parameters (エンタメ/事件/政治/テクノロジー) that are auto-normalized to **sum to 100**, and base parameters (魅力/度胸/優しさ/器用さ/ストレス/スマホ依存度) clamped to **0–200**. Changes are broadcast via static events `OnParameterChanged(name, before, after)` and `OnTopicParametersChanged` (used by UI/animation such as `ChangedParameter`, `TrainingAnimaition`).
- `GirlsParameter` holds per-heroine state; `SaveData` mirrors player parameters plus `CurrentDateString` (`yyyy/MM/dd`).

### Training scene (`03_Training/Script`)
`TrainingView` drives action selection and weekday actions; `LayerMenuController` manages layered menus; `TalkingWiithGirlsSystem/` (folder name misspelled — keep as-is, Unity `.meta` GUIDs depend on paths) implements the in-game phone chat/mail app (`ChatSystem`, `MailAppWindow`, `TalkNode`/`ChatNode`).

## Gotchas
- `*.asset` and `*.ttf` are stored in **Git LFS** (`.gitattributes`). That covers every ScriptableObject (`ScenarioConfig`, `BGMData`, `SoundEffectData`, `BackgroundData`, `CharacterData` assets) and all of `ProjectSettings/*.asset`, including Build Settings. In the cloud container `git lfs pull` is refused, so these files are only pointer stubs: their contents (e.g. scenario IDs → sheet IDs) can't be read here, and they must never be edited or committed as stubs.
- The only calendar event right now is the test registration in `GameCalendar.RegisterDefaultEvents()` (`RegisterEvent(4, 8, "Test", "Test_001")`). Moving event definitions to data is planned.
- Never add `using UnityEditor...` or `Microsoft.Unity.VisualStudio.Editor` to runtime scripts (IDE auto-import adds them); they break player builds. Wrap editor-only code in `#if UNITY_EDITOR`.
- Always move/rename assets together with their `.meta` files.
