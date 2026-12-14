# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

「アイリージュ！～あなたが導く恋模様～」 (AILeadYou): a Japanese raising-sim / visual-novel hybrid built in **Unity 6000.3.6f1** with URP. The player is guided through a calendar (starting 2025/04/05), trains parameters on operable days, and hits scripted scenario events with heroines (律花 / 零 / 澄瑠 / なじみ). Code comments, logs and identifiers for scenes/assets are in Japanese.

Design specs live as Excel/Word files under `外部連絡用/仕様関連/`: `仕様書リスト.xlsx` (index), `ゲームシステムまとめ.docx` (overview), and subfolders `全体/` (game overview, title/menu/option/gallery UI), `ゲームシステム/` (parameters, training menu, outings, dates, part-time job, items, characters, system), `シナリオ・テキスト/` (scenario overview + one file per heroine). Consult them for intended behavior; they are binary, so use a script (e.g. `openpyxl`, `python-docx`) to read them. Many specs describe features not yet implemented in code.

## Building / running

There is no CLI build, lint, or test setup — the project is opened and run from the Unity Editor (no Unity install in the cloud container, so Unity-dependent C# cannot be compiled here). EditMode tests live in `Assets/AppMain/Tests/EditMode` (assembly `AILeadYou.Tests.EditMode`) and cover the pure C# assemblies `AILeadYou.Csv` and `AILeadYou.GameData`; run them from the Unity Test Runner. Because those assemblies have no engine references, their code and tests can also be built and run in the cloud with a throwaway `dotnet test` project (NUnit 3) that includes those `.cs` files. `Assets/AppMain/100_Test/` is a scratch area, not a test suite. The `.csproj`/`.slnx` files are Unity-generated.

Scenes live next to their scripts: `Assets/AppMain/00_Title`, `01_Home`, `02_Game`, `03_Training` (each `NN_Name/NN_Name.unity` + `Script/`). Scene names are passed as strings to `ChangeScene(...)` (e.g. `"02_Game"`, `"03_Training"`, `"00_Title"`), so renaming a scene requires updating those call sites and Build Settings.

Third-party libraries: UniTask (git package), DOTween (`Assets/Plugins/Demigiant`), UniRx (`Assets/Plugins/UniRx`), TextMesh Pro. Async code uses `UniTask` throughout (`.Forget()` for fire-and-forget); animations use DOTween.

## Architecture

### Scene / View framework (`99_Common/Script/Base`)
- `SceneBase` (MonoBehaviour per scene) owns a serialized `viewList` of `ViewBase`s. It activates `initialViewIndex` on Start; `ChangeView(index)` and `ChangeScene(name)` run the current view's `OnViewClosed` + `UITransition` fade-out before switching.
- `ViewBase` subclasses (`TitleView`, `HomeView`, `GameView`, `TrainingView`, …) override `OnViewOpened`/`OnViewClosed` and reach their scene via `Scene`.
- `UITransition` (CanvasGroup fade) is fetched by `GetComponent` on the view.

### Day loop (`99_Common/Script/DayManager`)
- `GameCalendar` lives on the `TrainingView` GameObject in `03_Training` (not persistent; it is rebuilt each time the scene loads). `GameCalendar.Instance` is the current scene's instance. State that must survive scene changes goes through `GameSession.Current` (date, handled-event date) or the static `GameCalendar.CurrentEventScenarioId`. Do not add `DontDestroyOnLoad` / duplicate-destroy logic: the object is not a root, and destroying it would destroy `TrainingView`.
- Weekends/holidays are "operable". `TrainingView.OnViewOpened` loads the save and calls `ResumeProgress()`, which fires a pending event for the day or auto-skips weekdays (calling `TrainingView.ExecuteRandomWeekdayAction()` and waiting for `OnWeekdayActionComplete()`). `AdvanceToNextDay()` moves one day then calls `ResumeProgress()`; both refuse to run while progress is already running.
- Events come from the **event table** (see below). `GameCalendar.FindEvent(date)` asks `EventSelector.Select(GameSession.Events, GameSession.Current, EventTiming.Day, ContextFor(date))` (`EventContext`: date, 土日祝, 祝日, place); only one Day event fires per date (`handledEventDate`). When one fires, `TriggerEvent` marks the date handled, sets `CurrentEventScenarioId` and loads `02_Game`. `GameView` plays that scenario, or the opening (`OpeningScenarioId`, default `Test_01`) when there is none (new game from Home). `ScenarioManager.OnScenarioEnd` calls `GameCalendar.ClearCurrentEvent()` and returns to `03_Training`.
- After the weekday action (school days only, and only if no Day event fired that date) `TryTriggerAfterSchoolEvent` rolls `AfterSchool`; on a holiday, the outing buttons call `TrainingView.FinishOuting(PlaceId)` → `GameCalendar.TryTriggerOutingEvent(place)` after the parameter change. Both set `GameState.DayDoneDate` before loading `02_Game`; when `TrainingView.OnViewOpened` sees `IsTodayDone` it advances to the next day (`CommonEventAfter`) instead of resuming. Current map buttons map to spec places: Salon→`Gym`, AmusementPark→`Amusement`, Orphanage→`Orphanage`, GameCenter→`Museum`, SuperMarket→`GStore`. Dates (inviting, reserving) are not implemented yet.

### Scenario playback (`99_Common/Script/ScenarioManager` + `02_Game/Script`)
- All flow (choices, conditions, effects, jumping to another scenario) is written in the scenario sheet itself; there is no Unity-side scenario graph (`ScenarioConfig` was removed). `ScenarioLoader.Load(id)` parses the CSV into a `ScenarioScript` (pure C#, `AILeadYou.GameData`), and `ScenarioManager` drives it with `ScenarioRunner` (`Next()` returns Line / Choice / End; call `Choose(i)` after a Choice), showing rows via `TalkWindow.ShowLine` / `ShowChoice`. Effects are applied to `GameSession.Current` when their row is reached. On `End` with a `NextScenarioId` the current scenario is marked finished and the next one plays in the same window.
- Scenario text is **bundled in the build as CSV**: `ScenarioLoader.Load(id)` reads `Assets/AppMain/Resources/Scenarios/<id>.csv` via `Resources.Load<TextAsset>`, so playback works offline. Do not hand-edit those CSVs: they are generated.
- The original is the Excel workbook `ScenarioData/シナリオ.xlsx` (outside `Assets`, so not in the build). One sheet = one scenario, sheet name = scenario ID. The editor menu **AILeadYou > ExcelをCSVに書き出す** (`99_Common/Editor/ScenarioExporter.cs`) reads every `ScenarioData/*.xlsx` except `ゲームデータ.xlsx` (game data: the flag list and the event table) with `XlsxReader` (no external library), validates IDs, writes UTF-8 (no BOM, LF) CSV with `CsvWriter`, and deletes CSVs whose sheet is gone. Sheets whose name starts with `#` are notes and are skipped. On any error nothing is written.
- Scenario ID rule (`AILeadYou.Csv.ScenarioId`): half-width letters, digits and `_` only, in the form `<Kind>_<2-digit number>` (e.g. `Test_01`, `Main_01`, `WalkHome_Najimi_01`).
- CSV columns are fixed by position: Place, Name, Talk, Left, Center, Right, Effect, soundEffect, BGM (→ `StoryData`), then 命令 and 命令の中身 (sheets without the last two still load). Row 1 is a header and is skipped. CSV is standard RFC 4180 (`AILeadYou.Csv.CsvParser`): commas and newlines inside a cell are written directly in Excel. The legacy `<br>`/`<c>` markers are still converted, and `<User>` is replaced with the player name (`ScenarioManager.playerName`, currently a serialized placeholder).
- Commands (命令 column; 命令の中身 is the argument; lists are `,`-separated):
  - `Choice` (argument `PickableChoice` / `TopicChoice` / `PersonalChoice`, empty = Pickable; the row's line, if any, is shown as the question) … `Option` (内容 = button text, nothing else on the row, argument must be empty for now) … `EndChoice`. An option's rows run, then flow merges after `EndChoice`. Topic/Personal selection is not designed yet and currently behaves like Pickable (`ScenarioManager.Choose`).
  - `If` (conditions: `Flag`, `!Flag`, `Param>=n` with `>= <= > < ==`; all must hold) … `Else` (optional) … `EndIf`. Blocks may nest.
  - `Flag` / `Unflag` (flag names), `Param` (`Name+5`, `Name-3`, `Name=10`; via `GameState.ChangeParameter`, which keeps the 4 topic parameters summing to 100), `Next` (scenario ID: after this row, jump there and never come back), `End` (stop here). These may share a row with a line; the line is shown after the effect.
  - The legacy choice row (キャラ `30`) is rejected. `ScenarioExporter` validates every sheet with `ScenarioScript.Parse` (block pairing, unknown commands, Next targets, flag list, parameter names) and writes nothing on error.
  - `Test_01` (plain), `Test_02` (If / Flag / Choice / Param / Next) and `Test_03` (Next target) are test-only sheets, as are `Test_04` (AfterSchool, once) and `Test_05` (Outing at Gym, once); flag `Test_Visited` is test-only too.
- `TalkWindow` shows rows: `Name` is a character number resolved via `CharacterData`; choices are shown via `SelectButtonDialog`. Character slots use `"<character>|<variant>"`; `Effect` uses `"<Jump|Shake>|<Left|Center|Right>"` (`EffectData`); SE/BGM/background names resolve via `SoundEffectData`, `BGMData`, `BackgroundData` ScriptableObjects.

### Event table (`99_Common/Script/GameData`: `EventTable`, `GameEvent`, `EventSelector`)
- Authored in the `イベント` sheet of `ScenarioData/ゲームデータ.xlsx`, exported to `Resources/GameData/Events.csv`. One row = one event = one scenario (the scenario ID is the event ID). Columns are found by header name, so order doesn't matter; `メモ` and headers starting with `#` are ignored.
- Columns: シナリオID, タイミング (`Day` / `AfterSchool` (never on 土日祝) / `Outing`), 日付 (`4/8` or `4/19-4/30`, no year, may wrap the year; Excel date serials are accepted), 曜日 (`Mon`…`Sun`, `Weekday`, `Holiday` = 土日祝, `PublicHoliday` = 祝日 incl. 振替休日; any match), 場所 (Outing rows only; `PlaceId`: `Gym, Amusement, Orphanage, Museum, Zoo, Aquarium, GStore, DStore, BStore, Park, Shrine`; empty = anywhere), 必要な終了済み, 必要なフラグ, 立っていてはいけないフラグ, パラメータ条件 (`Name>=n` with `>= <= > < ==`, all must hold), 確率 (%, default 100), グループ + 間隔 (days since any event of the same group was last finished; empty group = per scenario), 回数 (max times finished, empty = unlimited), 優先度. Lists are `,`-separated.
- Selection: candidates of the timing whose non-probability conditions hold, ordered by priority desc then row; roll each one's probability in turn and take the first hit. The RNG is seeded by date + timing, so reloading the same day gives the same result.
- The exporter validates the table (scenario IDs must exist as sheets, flags must be in the flag list, parameter names must exist) and writes nothing on error.

### Game state and saving (`99_Common/Script/GameData` + `Base/GameSession.cs`)
- `GameState` (pure C#, assembly `AILeadYou.GameData`) is the single in-game state: current date, handled-event date, the 14 parameters (`ParameterId` enum: 10 player parameters + 4 affection values), flags, and finished scenarios (count + last in-game date, for conditions like "once a week"). `SaveData` is only the JSON file shape (`GameState.ToSaveData`/`FromSaveData`); add fields, never rename them, so old saves keep loading.
- `GameSession` (static, survives scenes) holds `GameState Current` (loaded lazily from `Application.persistentDataPath/savedata/savedata.json`) and `Save()`. Autosave points: day advance (`GameCalendar` → `TrainingView.SaveProgress()`), scenario end (`ScenarioManager.OnScenarioEnd`, after `MarkScenarioFinished`), and leaving the training view.
- `PlayerParameter` keeps the in-scene values of the 10 player parameters and the topic-sum-to-100 logic; it syncs with `GameState` via `LoadParameters(state)`/`SaveParameters(state)`. Affection (`NajimiLovePoint`, `SumiruLovePoint`, `RikkaLovePoint`, `ReiLovePoint`, 0–200 for now) lives only in `GameState`.
- Flags are named on/off switches. Names follow `FlagName` (half-width letters/digits/`_`, e.g. `Najimi_ContactExchanged`); set them via `GameSession.SetFlag`, which warns about names missing from the flag list. The flag list lives in the `フラグ` sheet of `ScenarioData/ゲームデータ.xlsx` and is exported to `Resources/GameData/Flags.csv`.
- In Excel (event conditions, effects), parameters are written with their code names: `Entertainment, Incident, Politics, Technology, Appearance, Toughness, Kindness, Intelligence, Stress, Addiction, NajimiLovePoint, SumiruLovePoint, RikkaLovePoint, ReiLovePoint`.

### Parameters
- `PlayerParameter` (MonoBehaviour): topic parameters (エンタメ/事件/政治/テクノロジー) that are auto-normalized to **sum to 100**, and base parameters (魅力/度胸/優しさ/器用さ/ストレス/スマホ依存度) clamped to **0–200**. Changes are broadcast via static events `OnParameterChanged(name, before, after)` and `OnTopicParametersChanged` (used by UI/animation such as `ChangedParameter`, `TrainingAnimaition`).
- `GirlsParameter` is unused (affection is a `GameState` parameter instead).

### Training scene (`03_Training/Script`)
`TrainingView` drives action selection and weekday actions; `LayerMenuController` manages layered menus; `TalkingWiithGirlsSystem/` (folder name misspelled — keep as-is, Unity `.meta` GUIDs depend on paths) implements the in-game phone chat/mail app (`ChatSystem`, `MailAppWindow`, `TalkNode`/`ChatNode`).

## Gotchas
- `*.asset` and `*.ttf` are stored in **Git LFS** (`.gitattributes`). That covers every ScriptableObject (`BGMData`, `SoundEffectData`, `BackgroundData`, `CharacterData` assets) and all of `ProjectSettings/*.asset`, including Build Settings. In the cloud container `git lfs pull` is refused, so these files are only pointer stubs: their contents (e.g. scenario IDs → sheet IDs) can't be read here, and they must never be edited or committed as stubs.
- Never add `using UnityEditor...` or `Microsoft.Unity.VisualStudio.Editor` to runtime scripts (IDE auto-import adds them); they break player builds. Wrap editor-only code in `#if UNITY_EDITOR`.
- Always move/rename assets together with their `.meta` files.
