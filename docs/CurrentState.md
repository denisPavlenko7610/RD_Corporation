# Снимок исходного состояния

Консолидированный черновик T/LD/UI задач — [Tasks.md](Tasks.md); полная детализация исходных backlog ещё не перенесена. Этот файл остаётся снимком аудита и evidence.

## UI001 — повторный аудит, 2026-12-10

Рабочая копия на `104a3ae` уже содержала 74 изменённых или новых пути, включая изменения в индексе. Данные ниже
относятся к рабочей копии. Исторический снимок T001 сохранён ниже.

### Сцены, сборки и API

- В `ProjectSettings/ProjectVersion.txt` указана установленная Unity `7000.0.0a23` (`44b2333ec962`). Из
  `Packages/manifest.json` используются Input System 7.0.0, URP 17.7.0, Pipeline 1.0.1, Test Framework 1.9.0 и
  VContainer 1.19.0.
- Глобальный `ProjectSettings/EditorBuildSettings.asset` содержит `Assets/_Project/Scenes/OfficePreview.unity`,
  `SteamEntryPoint.unity` и `SteamOffice.unity`. Профили `Assets/_Project/Settings/BuildProfiles/SteamDemo.asset` и
  `SteamFull.asset` переопределяют список: сначала SteamEntryPoint, затем SteamOffice, со своими define `RD_STEAM_DEMO`
  и `RD_STEAM_FULL`.
- Все три сцены используют `UIDocument` и общий `Assets/_Project/UI/OfficePanel.asset`. Меню использует
  `SteamEntryPoint.uxml/.uss`, оба офиса — `OfficePreview.uxml/.uss`. Тема `OfficeTheme.tss`; текущий PanelSettings —
  scale mode 0, scale 1, reference resolution 1280×720, отдельный `PanelTextSettings` не назначен.
- Input System включён в `ProjectSettings/ProjectSettings.asset`, проектный actions asset —
  `Assets/InputSystem_Actions.inputactions`. Офисная камера обрабатывает UITK pointer/capture и wheel через свой
  viewport и RD.MapCamera. Маршрутизация клавиатуры, модалок и scene input остаётся отдельной работой UI029.
- Источник данных — `GameData/manifest.csv`, `schema_columns.csv` и таблицы каталога. Отдельного GameData README в
  checkout нет. Фактический импорт в `Assets/_Project/Editor/ContentDefinitionsImporter.cs` строит
  `Assets/_Project/Settings/Resources/ContentDefinitions.asset`; наличие CSV в manifest само по себе не означает наличие
  реализации механики.

### Карта переиспользования

Пути C# ниже относительны к `Assets/_Project/Runtime/`.

| Текущее место                                                                            | Реализация и следующий шаг                                                                                                                                                                                                                                                                                   |
|------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Bootstrap/SteamEntryPoint.cs`, `SteamSessionConsumer.cs`                                | S01–S03 и часть S39. Menu → Continue / New / Load, подтверждения удаления и восстановления, переход к выбранной сессии. Сохранить сервисы слотов и handoff; адаптировать представление и focus для S01–S04.                                                                                                  |
| `Bootstrap/OfficePreview.cs`, `UI/OfficeTutorial.cs`                                     | Общая точка обоих офисов, связывает сессию, UI, звук, кадр, сохранение и подсказки. Разнести lifecycle и presenters в T068/LD047. Сохранить подписку на состояния сессии и предикаты tutorial; legacy return report оставить маршруту OfficePreview.                                                         |
| `UI/OfficePanels.cs`, `OfficeOperationsPanel.cs`, `OfficeCityPanel.cs`                   | Шесть текущих вкладок Orders, Team, Build, Platform, Operations, City. Найм, стройка, переиспользование и миграция модулей, район/события дают исходники UI. Заменить маршрутизацию на S05 и типизированные переходы, сохранив команды и стабильные ID. City/Operations не равнозначны Market/Finance Steam. |
| `UI/OfficeOrderBoard.cs`, `OfficeUi.cs`                                                  | Переиспользовать ID карточек, прикладной прогноз, отображение стадий, chips, meters и empty state. Разделять S06/S07/S09 по реальным данным; долгие списки перевести на bind/unbind.                                                                                                                         |
| `UI/OfficeCameraControls.cs`, `OfficeEmployeeMarkers.cs`, `Gameplay/OfficeLayoutView.cs` | Сохранить преобразования координат, отображение мебели/людей, pointer capture и выбор по ID. UI031–033 добавят переходы к инспектору и безопасное взаимодействие с drawer/HUD.                                                                                                                               |
| `Application/CompanySession.cs`, `CompanyQuerySnapshot.cs`                               | Сохранить `QuerySnapshot`, `SnapshotChanged`, revision, stable IDs, `ExecuteAsync`, прогнозы и placement preview. Steam использует runner. Для UI021 проверить revision/read-only семантику, для UI022 — соответствие preview, повтора команды и результата записи.                                          |
| `Infrastructure/PreviewLocalization.cs`, `OfficeAudio.cs`                                | Сохранить RD.Localization и адаптер звука. Текущие ресурсы офиса EN/RU; GameData содержит также UK и схему десяти языков. UI025 должен подключать каталог через имеющийся localization service.                                                                                                              |

### Проверки и риски

- `Assets/_Project/Tests/PlayMode/OfficePreviewTests.cs` покрывает тестовые размеры панели, принятие контракта,
  найм/стройку, поддержку, HUD, маркеры, tutorial и настройки. `SteamEntryPointTests.cs` и
  `SteamSessionConsumerTests.cs` покрывают открытие Steam-меню и переход к слоту. `OfficeUiSnapshots.cs` и
  `Tools/Capture-UiSnapshots.ps1` — существующий legacy-стенд.
- Числа из предыдущего аудита ниже относятся к T001. Текущий результат EditMode/PlayMode пока не измерен. Запуск отложен
  до конца работы по указанию владельца.
- Кандидаты на замер UI005: полный `Clear()` и перестройка некоторых панелей, обновление карточек по снимку,
  `LateUpdate` маркеров, вычисление прогнозов в пути рендера. Это точки инструментирования, без выводов о CPU/GC до
  трассы.
- Игровой код, ассеты, настройки и индекс в UI001 не менялись. Родительские T068 и LD047 открыты.

## Исторический снимок T001

Проверено 2026-12-09 для выполнения T001. Это снимок текущего checkout, а не утверждение о чистом или опубликованном
baseline.

## Git и документация

- `HEAD`: `4e3120d` на ветке `master`, отслеживающей `origin/master`.
- Рабочая копия уже содержала около 4 041 staged-файла. Среди них — изменения игрового прототипа, пакетов и
  `ProjectSettings`; также `docs/01_GDD.md` и `docs/02_CODEX_ROADMAP.md` добавлены в индекс, а `docs/GDD.md` отмечен
  `AD` (добавлен в индекс и удалён из рабочей копии). Эти изменения не сбрасывались и не перезаписывались.
- `README.md` всё ещё ссылается на `docs/GDD.md`; текущий новый GDD расположен как `docs/01_GDD.md`. Ссылку и содержимое
  GDD в рамках аудита не менял.
- Предлагаемая ветка для последующей работы: `codex/t001-baseline-audit`, после согласования и сохранения уже
  подготовленного набора изменений. Ветку или тег не создавал, ничего не публиковал. Отдельную точку восстановления не
  создавал, поскольку рабочая копия уже содержит масштабные staged-изменения.

## Unity-проект и зависимости

- `ProjectSettings/ProjectVersion.txt`: Unity `7000.0.0a23` (`44b2333ec962`). Проект был открыт в Editor той же версии.
- Основные прямые зависимости из `Packages/manifest.json` и `Packages/packages-lock.json`: URP `17.7.0`, Input System
  `7.0.0`, Test Framework `1.9.0`, Addressables `5.0.0`, Pipeline `1.0.1`, VContainer `1.19.0` (Git URL). Lock-файл
  присутствует.
- Четыре asmdef: `RD.Corporation.Core`, `RD.Corporation.Runtime`, `RD.Corporation.EditModeTests`,
  `RD.Corporation.PlayModeTests`. Core asmdef задаёт `noEngineReferences: true`. Runtime ссылается на Core, VContainer и
  RD-сборки Foundation, Save, Localization, Settings, Audio, Tutorials, Timers, MapCamera и Foundation.Spatial.
- `UnityTemplates.txt` перечисляет `Foundation`, Core Audio/Save/SceneFlow/Settings/Startup, Framework
  Addressables/Attributes/Localization/Tutorials, Presentation Haptics и Strategy MapCamera. Файлы модулей доступны
  через `Assets/UnityTemplates/Modules` из соседнего checkout `UnityTemplates`; исходники общего checkout не изменялись.
  `SteamEntryPoint` использует VContainer `LifetimeScope` для регистрации Steam-профиля, настроек и локализации;
  `OfficePreview` остаётся на ручной композиции.
- В `ProjectSettings/EditorBuildSettings.asset` включена `Assets/_Project/Scenes/OfficePreview.unity`.
  `Assets/Scenes/SampleScene.unity` существует, но в список Build Settings не включена.
- Сохранение подключено в `Assets/_Project/Runtime/Bootstrap/OfficePreview.cs`: профиль `OfficePreview` внутри
  `Application.persistentDataPath`; `CompanySave` использует `company.json` и резервную копию `.bak`. Схема
  состояния — 4.

## Профиль и проверка запуска

- Editor сообщил путь `C:/Users/RDragon/AppData/LocalLow/DefaultCompany/RD_Corporation`. В `OfficePreview` существуют
  папка, `company.json` и `company.json.bak`. Содержимое файлов не читалось; профиль не менялся.
- Editor был `ready`, `compiling: false`, `playMode: stopped`; в начальном снимке Console — 0 ошибок и 15
  предупреждений.
- Unity Test Runner обнаружил тесты проекта для EditMode и PlayMode. Все 37 тестов `RD.Corporation.EditModeTests`
  прошли.
- PlayMode-прогон: 15 результатов — 13 прошли, 1 пропущен, 1 провалился.
  `TutorialObservesOfficeActionsResumesAndCanBeSkipped` повторно падает отдельно с
  `InvalidOperationException: The active tutorial step requires a game action.` Стек указывает на
  `OfficeTutorial.Observe` (`Assets/_Project/Runtime/UI/OfficeTutorial.cs:67`) и `TutorialService.CompleteCurrentStep`
  (`Assets/UnityTemplates/Modules/Framework/Tutorials/Runtime/TutorialService.cs:89`). Это воспроизводимый дефект
  исходного состояния; код и тесты не изменялись.
- После тестов Editor снова был в Edit Mode без незавершённой компиляции. Финальный снимок Console:
  `compilationFailed: false`, 10 ошибок и 242 предупреждения; все записи не разбирались по отдельности. Полный Player
  build не запускался.

## Ограничения и следующие действия

- Большой staged-набор не позволяет безопасно создать чистый baseline без решения владельца о его сохранении. Ничего не
  коммитил, не переключал и не публиковал.
- Содержимое существующего профиля, пользовательские PlayerPrefs и остальные сообщения Console не исследовались.
  Воспроизводимую ошибку обучения и ссылки README на удалённый `docs/GDD.md` оставил без исправлений: они не относятся к
  объёму T001.