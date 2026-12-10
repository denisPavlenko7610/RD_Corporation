# Снимок исходного состояния

Проверено 2026-12-09 для выполнения T001. Это снимок текущего checkout, а не утверждение о чистом или опубликованном baseline.

## Git и документация

- `HEAD`: `4e3120d` на ветке `master`, отслеживающей `origin/master`.
- Рабочая копия уже содержала около 4 041 staged-файла. Среди них — изменения игрового прототипа, пакетов и `ProjectSettings`; также `docs/01_GDD.md` и `docs/02_CODEX_ROADMAP.md` добавлены в индекс, а `docs/GDD.md` отмечен `AD` (добавлен в индекс и удалён из рабочей копии). Эти изменения не сбрасывались и не перезаписывались.
- `README.md` всё ещё ссылается на `docs/GDD.md`; текущий новый GDD расположен как `docs/01_GDD.md`. Ссылку и содержимое GDD в рамках аудита не менял.
- Предлагаемая ветка для последующей работы: `codex/t001-baseline-audit`, после согласования и сохранения уже подготовленного набора изменений. Ветку или тег не создавал, ничего не публиковал. Отдельную точку восстановления не создавал, поскольку рабочая копия уже содержит масштабные staged-изменения.

## Unity-проект и зависимости

- `ProjectSettings/ProjectVersion.txt`: Unity `7000.0.0a23` (`44b2333ec962`). Проект был открыт в Editor той же версии.
- Основные прямые зависимости из `Packages/manifest.json` и `Packages/packages-lock.json`: URP `17.7.0`, Input System `7.0.0`, Test Framework `1.9.0`, Addressables `5.0.0`, Pipeline `1.0.1`, VContainer `1.19.0` (Git URL). Lock-файл присутствует.
- Четыре asmdef: `RD.Corporation.Core`, `RD.Corporation.Runtime`, `RD.Corporation.EditModeTests`, `RD.Corporation.PlayModeTests`. Core asmdef задаёт `noEngineReferences: true`. Runtime ссылается на Core, VContainer и RD-сборки Foundation, Save, Localization, Settings, Audio, Tutorials, Timers, MapCamera и Foundation.Spatial.
- `UnityTemplates.txt` перечисляет `Foundation`, Core Audio/Save/SceneFlow/Settings/Startup, Framework Addressables/Attributes/Localization/Tutorials, Presentation Haptics и Strategy MapCamera. Файлы модулей доступны через `Assets/UnityTemplates/Modules` из соседнего checkout `UnityTemplates`; исходники общего checkout не изменялись. `SteamEntryPoint` использует VContainer `LifetimeScope` для регистрации Steam-профиля, настроек и локализации; `OfficePreview` остаётся на ручной композиции.
- В `ProjectSettings/EditorBuildSettings.asset` включена `Assets/_Project/Scenes/OfficePreview.unity`. `Assets/Scenes/SampleScene.unity` существует, но в список Build Settings не включена.
- Сохранение подключено в `Assets/_Project/Runtime/Bootstrap/OfficePreview.cs`: профиль `OfficePreview` внутри `Application.persistentDataPath`; `CompanySave` использует `company.json` и резервную копию `.bak`. Схема состояния — 4.

## Профиль и проверка запуска

- Editor сообщил путь `C:/Users/RDragon/AppData/LocalLow/DefaultCompany/RD_Corporation`. В `OfficePreview` существуют папка, `company.json` и `company.json.bak`. Содержимое файлов не читалось; профиль не менялся.
- Editor был `ready`, `compiling: false`, `playMode: stopped`; в начальном снимке Console — 0 ошибок и 15 предупреждений.
- Unity Test Runner обнаружил тесты проекта для EditMode и PlayMode. Все 37 тестов `RD.Corporation.EditModeTests` прошли.
- PlayMode-прогон: 15 результатов — 13 прошли, 1 пропущен, 1 провалился. `TutorialObservesOfficeActionsResumesAndCanBeSkipped` повторно падает отдельно с `InvalidOperationException: The active tutorial step requires a game action.` Стек указывает на `OfficeTutorial.Observe` (`Assets/_Project/Runtime/UI/OfficeTutorial.cs:67`) и `TutorialService.CompleteCurrentStep` (`Assets/UnityTemplates/Modules/Framework/Tutorials/Runtime/TutorialService.cs:89`). Это воспроизводимый дефект исходного состояния; код и тесты не изменялись.
- После тестов Editor снова был в Edit Mode без незавершённой компиляции. Финальный снимок Console: `compilationFailed: false`, 10 ошибок и 242 предупреждения; все записи не разбирались по отдельности. Полный Player build не запускался.

## Ограничения и следующие действия

- Большой staged-набор не позволяет безопасно создать чистый baseline без решения владельца о его сохранении. Ничего не коммитил, не переключал и не публиковал.
- Содержимое существующего профиля, пользовательские PlayerPrefs и остальные сообщения Console не исследовались. Воспроизводимую ошибку обучения и ссылки README на удалённый `docs/GDD.md` оставил без исправлений: они не относятся к объёму T001.