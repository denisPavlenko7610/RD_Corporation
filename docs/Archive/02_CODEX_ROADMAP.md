# RD Corporation — последовательный backlog Codex до Steam 1.0

Обязательные источники: `01_GDD.md`, `03_ASSETS.md`, текущий репозиторий. Это задачи для последовательного исполнения, не один гигантский запрос. Номер — порядок по умолчанию; каждая следующая задача предполагает принятые предыдущие. Оценка выполненности только по репозиторию и запущенным тестам, не по тексту отчёта. Изменения GDD фиксировать ADR. `[ ]` означает запланировано, не проверено. Для каждой задачи: изучить текущий код, реализовать минимальный законченный вертикальный функционал, добавить тесты, обновить документацию и сообщить изменённые файлы/проверки/непроверенное. Не писать заглушки, не менять unrelated код, не дублировать существующие RD-модули. Не запускать массовое форматирование, не коммитить/публиковать без разрешения, не использовать платные ассеты.

## Аудит исходного состояния (по предоставленному Runtime dump)

- `Core/CompanySimulation.cs` — partial-класс с работой по границам событий, `Schema=4`, `PeriodSeconds=600`, `OfflineLimitSeconds=28800`, старые заказы, дедлайны и ledger. Сохраняем алгоритм распределения и advancement, но не UTC idle-семантику.
- `Core/CompanyOffice.cs`, `OfficeGrid.cs` — найм, обучение, мебель, назначение, сетка 9×6 с annex +3, проверка проходов. Сохраняем логику footprint/approach/reachability, обобщаем размер и layout definition.
- `Core/Employees.cs` — фиксированный каталог из 7 кандидатов, instance ID сейчас связан с определением. Разделить identity и definition; иначе случайные новые сотрудники невозможны.
- `Core/CompanyOperations.cs`, `Platform.cs` — закреплённые версии, миграции, support, события. Переносить в продуктовый и технологический контексты, а не переименовывать вслепую. `OrderState` сочетает заказ и выпущенного клиента; разделить игру, контракт, work items и released product.
- `Core/Campaign.cs`, `DistrictEvents.cs`, `OrderCatalog.cs` — районные главы и hard-coded контент. Районы заменить эпохами и рынком; часть контрактов сохранить как подработки. `CompanyState.Notice` фактически хранит первый элемент списка и setter очищает список; не использовать как многособытийный inbox.
- `Application/CompanySession.cs` — AsyncGate, копирование состояния через serializer, прогноз симуляцией, запись перед заменой состояния. `Preview()` вычисляет состояние заново по UTC, `ExecuteAsync` тоже offline-advance. В новой игре авторитетный simulation clock, query DTO и ревизии, save отдельно от каждого кадра. Учитывать race: checkpoint читает utc до входа в gate; перепроверить при миграции. Не объявлять это доказанным багом без теста.
- `Bootstrap/OfficePreview.cs` (около 660 строк) одновременно DI, жизненный цикл, UI, звук, загрузка, settings и refresh. Разделить composition root, game session controller, screen navigation, presenters; не делать новый god-object. `UI/OfficePanels.cs` (около 700 строк) и `OfficeOrderBoard.cs` (~420) — разделить по экрану; сейчас UI создаёт `CompanySimulation` для запросов, убрать это из нового UI.
- `Gameplay/OfficeLayoutView.cs`, `UI/OfficeCameraControls.cs`, `OfficeEmployeeMarkers.cs` — использовать после отделения grid transform/camera bounds от 9×6. Утвердить масштаб, assets, animation. `CompanySave.cs` содержит validation, backup, reset, JSON copy — сохранить принципы, не старый save slot.
- Дамп только `Runtime`. Сцены, prefabs, assets, пакеты, editor tooling, тесты, UXML/USS, состояние Git и фактическая работоспособность не проверены. GDD указывает Unity 7000.0.0a16; сначала проверить ProjectVersion и совместимость. Не обновлять движок автоматически.

## Архитектура — обязательное направление

```
Assets/_Project/
  Runtime/
    Core/                 # pure C#, asmdef без UnityEngine references
      Simulation/         # clock, ordering, seeded random, work scheduler
      Company/            # aggregate/state, IDs, invariants
      Economy/            # ledger, budget, debt, expenses
      Projects/           # contracts, game production, work items
      Products/           # releases, sales, IP, patch/DLC/port
      Workforce/          # staff, team, training, fatigue
      Office/             # grid, layout, resource capacity
      Technology/         # modules, engine, research, versions, automation
      Market/             # era, trends, competitors, events
    Application/          # session, commands, query DTO, forecasts, save ports
    Infrastructure/       # save adapter, clock adapter, catalogs, platform, audio
    Gameplay/             # camera, office views, character visuals
    UI/                   # screens, presenters, reusable controls, bindings
    Bootstrap/            # composition root / lifecycle only
  Content/                # ScriptableObjects, localized catalogs, balance
  Art/ Audio/ Prefabs/ Scenes/ Localization/
  Tests/EditMode/ Tests/PlayMode/ Editor/
Docs/
  GDD.md Architecture.md Simulation.md SaveFormat.md ContentGuide.md
  Balance.md AssetManifest.md TestPlan.md ReleaseChecklist.md ADR/ Progress.md
```

Зависимости: Core ни от чего внешнего; Application → Core; Infrastructure реализует Application ports; Gameplay/UI → Application (+ view models), Bootstrap → все конкретные реализации. Разделять папки, asmdef только где реально нужна граница (Core/Application/Runtime/Tests достаточно сначала). Никаких глобальных service locator/event bus; runtime-композицию Steam собирать в project-owned Bootstrap явным созданием сервисов. `RD.DependencyInjection` в доступном checkout UnityTemplates отсутствует, поэтому проект не подключает сторонний DI-контейнер; Steam и legacy composition roots создают adapters/services явно. Core не должен зависеть от контейнера, MonoBehaviour, ScriptableObject или Unity types. Не создавать по интерфейсу на каждый класс. Typed command/result со стабильным error code и локализуемыми аргументами; read-only DTO для UI; save state не возвращать изменяемым наружу. Одно авторитетное состояние, игровые команды на одном потоке, дисковая запись сериализованного снимка с revision и atomic/backup; при ошибке не терять прогресс и показывать unsaved warning. Один scheduler, deterministic order и фиксированные расчёты, отдельные RNG streams (market, people, events), без реального wall clock. UI не симулирует игру. События домена локальны для session, не связаны с Unity animation. Content definitions immutable в Core, stable string IDs, instances — monotonic numeric IDs. Save plain DTO + версия, migration, validation. No real LLM, backend, networking, live services.

## 0. Безопасный pivot и документация

- [ ] **T002** Записать GDD 1.0 и ADR-001: Steam active time вместо idle, сохранение механик, граница демо/1.0. Готово: новые документы в Docs, старый GDD архивирован; несогласованные решения отмечены.
- Результат T003: [инвентаризация API модулей RD](../03_RD_MODULE_INVENTORY.md). `RD.DependencyInjection` отсутствует в доступном UnityTemplates source tree; Steam и legacy entrypoints используют project-owned composition roots без стороннего DI-контейнера.
- Результат T004: архитектурные папки и asmdef Core/Runtime/EditModeTests/PlayModeTests уже присутствуют; Core не ссылается на Unity API и задаёт `noEngineReferences`, граф asmdef ацикличен. В Unity Editor 7000.0.0a23 `script recompile` вернул `up_to_date` (`compilationFailed: false`); отдельный Player build не запускался. Сохранённые Console errors проверены и оставлены вне объёма T004.
- Результат T005: добавлен `SteamBuildProfile` с schema v1, раздельными `Demo`/`Full` namespaces, save folders и settings prefixes; `OfficePreview` явно остаётся legacy-профилем. Созданы Windows Build Profiles `SteamDemo` (`RD_STEAM_DEMO`) и `SteamFull` (`RD_STEAM_FULL`) с лимитами 1/4 эпохи; их Steam-only scene lists настроены в T007. Три новых EditMode tests прошли; legacy JSON не загружается и не перезаписывается, импорт не реализован. См. [GDD, §17](../01_GDD.md#17-технический-переход).
- Результат T006: [матрица regression-тестов текущего прототипа](../04_REGRESSION_TESTS.md) фиксирует долг, выплаты, сетку, назначения и закреплённые версии; полный EditMode набор прошёл 40/40 тестов, 0 ошибок Console. Новые тесты не потребовались, границы покрытия Steam active-time и финансового settlement отмечены отдельно.
- Результат T007 (2026-12-10): созданы отдельные UI Toolkit scenes `SteamEntryPoint` и `SteamOffice`; EntryPoint содержит New/Continue/Load/Exit, EN/RU локализацию, валидные `UIDocument` references и project-owned explicit composition. Профили `SteamDemo`/`SteamFull` переопределяют глобальный список двумя Steam scenes и сохраняют edition-specific scripting defines; `OfficePreview` исключена из Steam builds. `SteamSessionConsumer` открывает выбранный slot и передаёт runner-backed `CompanySession` в `SteamOffice`; Steam simulation использует fixed steps, speed/pause control, active-time-only clock и focus pause, без начисления за закрытое время. VContainer package и asmdef dependencies удалены; legacy `OfficePreview`/session путь оставлен отдельно. Unity Editor 7000.0.0a23: `CompanySaveTests` 29/29, `SteamBuildProfileTests` 5/5, menu PlayMode 1/1, selected-slot handoff PlayMode 1/1; реальная EntryPoint сцена запущена в Play Mode, Console ground truth — 0 ошибок.

## 1. Симуляция, приложение, сохранение

- Результат T008: добавлены чистые Core-типы `SimulationClock` и `GameCalendar`; параметры длительности недели и календаря передаются через конструкторы, а числа для них берутся из `GameData/balance.csv` (загрузчик конфигурации в T008 не добавлялся). Календарь обрабатывает месяцы и годы по числу прошедших недель, часы используют целочисленные тики и сохраняют остаток времени; разные разбиения одного интервала дают одинаковый результат. EditMode: 47/47 passed; Console: 0 ошибок.
- Результат T009: чистый Core `SimulationControl` поддерживает скорости 0/1/2/4, независимые причины `User`/`Menu`/`Event`/`Focus` и terminal `Stop()` для выхода; изменение скорости и управление причинами не блокируются другими паузами. Целевое покрытие и полный EditMode набор прошли (54/54), включая отсутствие начисления тиков при потере фокуса и после остановки. В T007 speed/pause control подключён к runner-backed Steam `CompanySession`; focus pause связывается с жизненным циклом `OfficePreview`, а UI controls остаются в T070.
- Результат T010: чистый Core `SimulationRunner` масштабирует прошедшее время по эффективной скорости, выдаёт не более заданного количества фиксированных шагов за кадр и сохраняет backlog без потери времени; пауза не накапливает новое время. EditMode проверяет совпадение hash детерминированного тестового состояния для эквивалентного времени при разных frame delta и скоростях 1×/2×/4×, ограничение catch-up, паузу и overflow; полный набор прошёл 58/58, Console: 0 ошибок. В T007 runner подключён к Steam `CompanySession`; regression подтверждает speed multipliers, независимые pause reasons, active-time clock и save/reopen.
- Результат T011: `CompanySimulation.Advance` выполняет фиксированный deterministic pipeline: completion → release → recurring revenue/support → expenses → market/events; выпуск отделён от завершения работы, периодические поступления/поддержка — от расходов. EditMode подтверждает отсутствие settlement до точной границы, порядок release → subscription → payroll → rent и последующее обновление событий; полный набор 58/58 passed. В legacy-модели пока нет продаж продуктов и рынка, поэтому последняя фаза обновляет только существующие события; PlayMode: 13 passed, 2 failed из-за ранее известного tutorial API mismatch в T007, 1 skipped.
- Результат T012: чистый Core `SeededRandom` использует стабильный seed и отдельные сохранённые курсоры потоков `Market`/`People`/`Events`; генерация контрактов расходует только поток рынка, UI не вызывает RNG, а `CompanySession.Forecast` работает с копией состояния. Save schema повышена до v5, миграция v4 сохраняет seed и инициализирует курсоры без повторного пересчёта кампании; round-trip load продолжает последовательности. Полный EditMode набор прошёл 63/63; Editor compilation успешна, Console: 0 активных ошибок.
- Результат T013 (2026-12-10): DTO состояния отделяет employee instance ID от `DefinitionId`; миграция schema v5→v6 назначает стабильные ID, а новые ID не переиспользуются после удаления. Save validation отклоняет дубли ID, неизвестное определение, отсутствующий desk/order reference и ID за пределом `NextEmployeeId`. Регрессии migration, duplicate IDs, broken references, повторного найма и повторных экземпляров archetype прошли; полный `CompanySaveTests` в Unity Editor — 29/29 passed. После тестов Console ground truth: 0 ошибок, `compilationFailed=false`, новых error entries нет.
- Результат T014 (2026-12-10): Core-действия представлены typed commands с `CommandResult`, стабильными error codes и аргументами; `CompanySession` коммитит только успешные команды, UI callbacks используют этот API, а ручное сохранение выделено в `SaveNowAsync`. Runtime больше не содержит `Func<CompanySimulation,bool>`. В Unity Editor `CompanyOperationsTests` прошёл 2/2 (успешная команда, причины отказа и отсутствие мутации), `FailedCommandSaveKeepsTheActionForRetry` — 1/1; после проверок Console: 0 новых ошибок, `compilationFailed=false`.
- Результат T015 (2026-12-10): `CompanySession` владеет состоянием preview и публикует immutable `CompanyQuerySnapshot`/`CompanyAdvanceSnapshot` с revision-based notifications; вложенные коллекции read-only, повторное чтение не создаёт лишнюю ревизию, а UI-панели и tutorial используют snapshots вместо mutable simulation state. Unity Editor: `QueryProjectionIsImmutableAndChangesRevisionAfterCommands` — 1/1 passed; PlayMode `SceneRendersOfficeAndAcceptsAnOrderThroughUiToolkit` — 1/1 passed. Console ground truth после проверок: 0 ошибок, `compilationFailed=false`.
- [ ] **T016** Обновить `CompanySession` под session ownership и lifecycle, cancellation/dispose. Готово: повторный load закрывает предыдущую сессию, отсутствие double subscriptions и async race.
  - Частичный результат 2026-12-09: `CompanySession` владеет lifetime cancellation token и реализует `IDisposable`; повторный `OpenAsync` заменяет прежний загруженный snapshot, dispose отменяет активные операции, очищает состояние/подписчиков, а `OfficePreview.OnDestroy` освобождает сессию. Добавлены EditMode-регрессии на повторное открытие без дублирования уведомлений и отмену открытия при dispose. Generated EditMode assembly собрался без ошибок; полный тестовый verdict не получен, поскольку Unity Editor 7000.0.0a23 для этого проекта остаётся `unreachable`, поэтому T016 оставлена открытой.
- [ ] **T017** Реализовать forecast на глубокой копии чистого Core-state с горизонтом и диапазоном неопределённости. Готово: не меняет оригинал и RNG, объясняет blockers и предположения.
  - Частичный результат 2026-12-09: добавлен чистый Core `CompanyForecaster`, который клонирует состояние вместе с вложенными коллекциями и моделирует два сценария приоритета (0/2) в заданном горизонте; результат содержит диапазон ETA, причины блокировки, rejection codes и assumptions. `CompanySession` и UI карточки заказа переведены на новый результат, допущения локализованы EN/RU, GDD §5 обновлён. Добавлены EditMode-регрессии на неизменность полного состояния/RNG, диапазон при конкурирующих заказах, горизонт и отсутствие QA-стенда. Generated EditMode assembly собирается (`dotnet build`, 0 ошибок; предупреждения о Plastic SCM assemblies), `git diff --check` прошёл; Unity `editor status` превысил 60 секунд, поэтому тестовый verdict не получен и T017 остаётся открытой до прогона в Editor.
- [ ] **T018** Адаптировать `CompanySave`: атомарный snapshot revision, backup, serialized writer. Готово: прерывание записи сохраняет предыдущий valid snapshot; устаревшая ревизия не перезаписывает новую.
  - Частичный результат 2026-12-09: `CompanyStateDto` хранит durable `SnapshotRevision` (legacy saves читаются как revision 0); `CompanySave` сериализует чтение/запись через `AsyncGate`, отклоняет stale revisions и продвигает revision только после успешной записи. `CompanySession` передаёт следующую revision для commit и reset. Atomic temp-file replacement и `.bak` уже обеспечивает linked `RD.Save.FileSaveStorage`, его исходники не менялись. Добавлены EditMode-регрессии на отказ замены при заблокированном primary с сохранением/повторной записью, а также на устаревшую конкурентную revision. Generated EditMode assembly собрался (`dotnet build`, 0 ошибок; предупреждения о недоступных Plastic SCM DLL); Unity `test run --mode editor --filter CompanySaveTests --async-tests true` не вернул результата за 120 секунд. T018 остаётся открытой до прогона в отзывчивом Editor.
- [ ] **T019** Слоты New/Continue/Load, имена, timestamps metadata, delete с confirmation. Готово: минимум 3 слота, независимые settings, corrupted save не заменяется молча.
  - Частичный результат 2026-12-09: добавлены три независимых profile-scoped slot directories со стабильными ID, именем (1–32 символа), UTC-временем создания/последнего открытия и отдельными snapshots/backups; Demo/Full продолжают использовать разные папки и settings prefixes. `CompanySaveSlots` различает пустые, готовые, восстанавливаемые, повреждённые и несовместимые слоты; восстановление backup и удаление требуют явного подтверждения, файлы без валидной копии не перезаписываются. `SteamEntryPoint` получил UI Toolkit New/Continue/Load, даты/статусы, delete/recovery confirmation и EN/RU локализацию; добавлены проверки слотов, имени и изоляции Demo/Full. `SteamSessionConsumer` теперь открывает выбранный слот и передаёт session в офисную сцену; добавлена PlayMode-регрессия на выбранный save. Runtime, EditMode и PlayMode generated projects собираются без ошибок, но Unity Editor `7000.0.0a23` сейчас `unreachable`, поэтому Unity тесты не запускались. T019 остаётся открытой до Editor-verdict и завершения новой Steam-сцены/профилей из T007.
  - Follow-up 2026-12-10: зависимость T019 от Steam-сцены/профилей закрыта в T007; selected-slot handoff PlayMode test прошёл 1/1. Остальные проверки T019 (slot-specific EditMode/backup recovery) не повторялись в этой задаче и остаются для отдельного завершения.
- Результат T020 (2026-12-10): `CompanySession` сохраняет изменения на границе игровой недели из `SimulationTimeConfig` (20 секунд, соответствует `GameData/balance.csv`), команды сохраняются немедленно, а офис проверяет границу каждую секунду. Сохранены unsaved/saving/failed статусы, retry после ошибки, flush при pause/quit и active-time-only поведение Steam без продвижения продаж за закрытое время; shutdown cancellation не логируется как ошибка. Валидация конфигурации и недельной границы добавлена в EditMode; `CompanySaveTests`: 28/28 passed. PlayMode: `SceneRendersOfficeAndAcceptsAnOrderThroughUiToolkit` 1/1 и `SettingsSaveImmediatelyAndRequireConfirmationToResetProgress` 1/1 passed; устранён сбой UI при отсутствии blocker в ещё не обновлённом отчёте. Unity compilation успешна, свежий Console ground truth: 0 ошибок, `compilationFailed=false`.
- Результат T021: versioning и миграции сохранений покрыты для существующих payload schemas 1–5; схема новее текущей отклоняется без перезаписи исходного файла, повреждённый primary восстанавливается из валидного backup. Полный `CompanySaveTests` в Unity Editor: 26/26 passed; Console: 0 ошибок, `compilationFailed=false`. Предыдущих выпущенных Steam save schemas пока нет, поэтому Steam-specific migration fixtures не добавлялись.
- [ ] **T022** Headless simulation harness: фиксированный seed, команды, advance N weeks, state hash и JSON summary. Готово: запуск 10 seeded cases, baseline воспроизводим.

## 2. Экономика и контент

- [ ] **T023** Перенести ledger и cash/debt в Finance subsystem с checked arithmetic, transaction reason/project/period ID. Готово: reconciliation cash, no negative cash, no duplicate transactions.
- [ ] **T024** Реализовать стартовый бюджет, recurring expenses, monthly settlement. Готово: расчёт на 4-й неделе ровно один раз, unpaid debt виден.
- [ ] **T025** Реализовать debt repayment 25%, affordability и purchase/refund. Готово: поступление распределяется корректно, округление и 0 cash проверены.
- [ ] **T026** Finance forecast на 4/12 недель и runway, actual vs projected. Готово: объясняет неизвестную будущую выручку, не обещает точные продажи.
- [ ] **T027** Rescue contract и реструктуризация. Готово: восстановление из 0 cash без циклической фермы денег, отсутствует softlock при отсутствии персонала.
- [ ] **T028** Content definitions loader SO → immutable Core records, registry stable IDs. Готово: duplicate/missing ID fail validation в Editor; save не хранит prefab refs.
- [ ] **T029** Balance config: time, prices, work, sales, expenses, traits; убрать hard-coded tuning только в изменяемых подсистемах. Готово: значения меняются из content, тестовый catalog не зависит от Unity.
- [ ] **T030** Editor validation всех content references, ranges и localization keys. Готово: build preflight падает с конкретным ID на невалидных данных.

## 3. Офис, люди и планирование

- [ ] **T031** Обобщить OfficeGrid на layout definition, entrance и размеры. Готово: существующая 9×6 валидируется, разные размеры/rotation tests.
- [ ] **T032** FurnitureDefinition: footprint, approach, category, capacity, price, prefab ID, unlock. Готово: отсутствует ценовой switch в новом grid; 10 demo objects.
- [ ] **T033** Build/move/sell preview, validation reachability; lock assigned desks. Готово: invalid placement no mutation; sale refund 50%, undo строит через отдельную команду.
- [ ] **T034** Furniture effects: adjacency, comfort, noise, QA slots, cap 25%. Готово: preview совпадает с actual, бонусы не складываются повторно.
- [ ] **T035** Office progression и inventory, transactional relocation. Готово: сохраняются IDs, персонажи/проект, имущество не теряется при отмене/ошибке.
- [ ] **T036** Employee instances и генерация кандидатов: name, avatar ID, role, skill, salary. Готово: несколько одинаковых archetypes не конфликтуют, save/load сохраняет рынок.
- [ ] **T037** Hire/fire, desk assignment, fee и компенсация. Готово: при увольнении work released, double hire невозможен, невалидный desk rejected.
- [ ] **T038** Roles Generalist/Programmer/Designer/QA для демо, skill per role. Готово: роль влияет на работу, generalist позволяет пройти раннюю игру без обязательного artist.
- [ ] **T039** Training jobs и experience. Готово: worker занят обучением, нет double work, после срока skill grows до cap.
- [ ] **T040** Traits и mentorship. Готово: 6 demo traits, объяснение effects, mentor тратит часть capacity.
- [ ] **T041** Motivation/fatigue, rest, bounded crunch. Готово: 0–100 bounds, восстановление, crunch имеет цену и duration; no permanent buff.
- [ ] **T042** Work scheduler общий для jobs: priority, eligibility, resources, stable order. Готово: 1 worker/1 assignment, QA capacity, work remains при reassignment.
- [ ] **T043** Teams and assignment policies (сначала один team, full до 3). Готово: manual pin или auto pool, никто не работает в двух teams.
- [ ] **T044** Office query: idle/busy/training/rest, blockers, work rate breakdown. Готово: UI получает готовую причину и action target.

## 4. Основной игровой цикл — vertical slice

- [ ] **T045** Projects vs Products vs Contracts: независимые states и IDs, lifecycle. Готово: один released product связан с проектом, повторный release rejected.
- [ ] **T046** Контракты игровых прототипов: offer, accept, advance, deadline, finish, cancel. Готово: 5 шаблонов демо, аванс/остаток один раз, просрочка 20% остатка.
- [ ] **T047** Game design recipe: title, genre/topic/platform/size/audience/priorities/price. Готово: 4 жанра/8 тем/PC, проверка диапазонов и расходов; draft отдельно от active project.
- [ ] **T048** Game project forecast: cost, work, ETA, blockers и quality range. Готово: игрок понимает, почему проект невозможен/дорогой; preview не списывает деньги.
- [ ] **T049** Start production: зафиксировать recipe и бюджет, создать work packages. Готово: повторный start не списывает деньги; cancel освобождает assignments.
- [ ] **T050** Concept → Production → QA → Ready → Released. Готово: каждое состояние имеет next action; parallel art/programming join; переход на Ready не выпускает игру автоматически.
- [ ] **T051** Quality scores Design/Tech/Art/Stability и bugs; фиксированный seed оценки. Готово: review breakdown, reload unchanged, low QA ухудшает Stability.
- [ ] **T052** Rework, scope cut, postpone и rush. Готово: изменения уменьшают/увеличивают конкретные work packages; confirm показывает consequences.
- [ ] **T053** Release command, immutable release data, product lifecycle. Готово: review, metrics, ledger/cash, unlocks exactly once.
- [ ] **T054** Weekly sales basic demand, age, price, quality, platform fees, refunds. Готово: числовые fixtures и отсутствие дубликатов при reload/4×.
- [ ] **T055** Sales chart data, fan growth, reputation, historical metrics. Готово: graph reconciles ledger, bounded history сохраняет агрегаты.
- [ ] **T056** Bugs/support queue и patch project. Готово: исправление уменьшает backlog, patch не создаёт новую игру и не повторяет первую выплату.
- [ ] **T057** Система технологий: module definitions, research queue и unlock. Готово: 6 demo tech, оплачиваемый work, reuse после unlock.
- [ ] **T058** EngineVersion, module pins и экономия work. Готово: старый продукт не меняется после обновления, 10–40% только на подходящем пакете.
- [ ] **T059** Debt, rush, refactor и version migration. Готово: сохраняется старая версия, migration требует QA; прогноз support объясняет эффект.
- [ ] **T060** Minimal end-to-end play loop: contract → first game → sales → patch → second game. Готово: fresh save проходит без cheats; тесты 3 seeds, 1×/4× equality.

## 5. Визуальная основа и Steam UI

- [ ] **T061** Сделать art test room на Kenney+Quaternius, проверить лицензии, palette/scale/pivot. Готово: один screenshot целевого вида в 1080p, approved direction до массового импорта.
- [ ] **T062** Office scene builder и reusable grid coordinate conversion. Готово: layout model создаёт floor/walls/doors, view не пишет state.
- [ ] **T063** Furniture prefab catalog, pooled placement preview и material variants. Готово: 10 предметов, без missing refs, footprint совпадает с collider/mesh.
- [ ] **T064** Camera pan/zoom/rotate/reset и bounds per layout. Готово: UI не пропускает clicks в сцену, клавиши/мышь работают на 720p и ultrawide.
- [ ] **T065** Grid highlight, ghost, rotate, confirm/cancel, tooltip blocker. Готово: все операции T033 выполняются из UI; не нужно вводить координаты руками.
- [ ] **T066** Character prefab rig, walk/sit/idle/work, deterministic route visualization. Готово: staff position/animation меняются, задержка не меняет simulation tick.
- [ ] **T067** Staff marker, click selection, inspector, camera focus. Готово: маркеры не заслоняют критический UI, показывают blocker, hidden offscreen.
- [ ] **T068** Разделить `OfficePreview` на bootstrap, session controller, screen navigation, presenters. Готово: lifecycle subscriptions освобождаются; никаких gameplay decisions в bootstrap.
- [ ] **T069** Design system UI Toolkit: tokens, reusable buttons/cards/list/tooltip/modal, focus. Готово: 1 consistent UI theme, не дублировать USS по экрану.
- [ ] **T070** HUD и speed/pause controls, cash/date/era/status. Готово: обновляется по revision, pause работает из любого экрана.
- [ ] **T071** Contract screen и active projects queue. Готово: accept, cancel, priority, assignment, deadline, blocker links, no dead buttons.
- [ ] **T072** Game creation wizard с draft сохранением при переходе и forecast. Готово: create/edit/cancel/confirm, ошибки локализованы, keyboard focus.
- [ ] **T073** Production screen: progress, staff, QA/rework/rush/release. Готово: can release, reasons and consequences, UI не вызывает Core directly.
- [ ] **T074** Games catalog и release review UI, sales chart/patch. Готово: review breakdown и cash chart соответствуют state, game cards selection.
- [ ] **T075** Team UI: candidates, roles, train, assign, fire, rest. Готово: свободное место/affordability видны до команды, modal confirmation.
- [ ] **T076** Build UI: catalog, tabs, move, sell, inventory, office move preview. Готово: keyboard shortcuts, отказ и undo работают.
- [ ] **T077** Tech UI: modules, engine, research, version/debt, pinned products. Готово: выбрать рефакторинг и миграцию без dev console.
- [ ] **T078** Finance UI: ledger, monthly net, runway, debt, receipts/spending chart. Готово: numbers reconcile; отрицательные тренды объяснены.
- [ ] **T079** Main menu и pause menu, load slot, confirmation, exit. Готово: reset/continue не путают слоты, app shutdown сохраняет или предупреждает.
- [ ] **T080** Настройки: video, UI scale, audio mixer, motion, controls. Готово: settings persist отдельно, resolution revert/confirmation, restore defaults.
- [ ] **T081** Localization EN/UK/RU (demo). Готово: complete keys, missing key report, placeholders, Cyrillic, no clipping на 720p.
- [ ] **T082** SFX/music, office ambience, click/build/release/QA. Готово: separate music/SFX/master, mute persists, нет повторного release sound после load.
- [ ] **T083** Tutorial state-driven, skip/replay, pause prompts. Готово: свежая игра проходится с guidance, не блокирует альтернативное допустимое действие.

## 6. Демо: рынок, события, сборка

- [ ] **T084** Market trends seeded, platform demand, bounded trend movement. Готово: 4 genres, forecast, history, cannot reroll by reload.
- [ ] **T085** Competitors abstract catalog, release announcements, saturation. Готово: 3 competitors, no real office simulations, saturation fades.
- [ ] **T086** Event system conditions/cooldown/expiry/default/choice. Готово: два независимых открытых события, resolution exactly once, save/load and pause tests.
- [ ] **T087** News feed vs decisions inbox, action links, history. Готово: info news не ждёт решения; choices show cost/effect before click.
- [ ] **T088** 8 demo events (E01–E08) и их localized choice/effect tests. Готово: разные seeds, no event on missing target.
- [ ] **T089** Demo progression goals: 2 releases or release+patch, office upgrade, next era teaser. Готово: цель не ломается при альтернативном порядке, end card read-only access.
- [ ] **T090** Demo build configuration: allowlist content, cap after milestone, separate AppID/save. Готово: full-only unlocks не доступны, единый source core, нет scattered demo flags.
- [ ] **T091** Playtest tutorial and balance: 5+ внешних тестеров, время первого релиза, comprehension, blockers. Готово: зафиксированы результаты и исправления; если тестеры недоступны, задача не закрыта.
- [ ] **T092** Standalone QA: clean install, alt-tab, exit/crash/backup, 720p/1080p/1440p, locales. Готово: test matrix, no known P0/P1 issues.
- [ ] **T093** Steamworks setup (владелец вручную): onboarding, fee, app, Coming Soon page, assets. Готово: подтверждён owner; не отправлять платежи и не публиковать без его действия.
- [ ] **T094** Demo depot/build/launch options, store page, wishlist link; offline launch without Steam SDK for local dev. Готово: owner verifies demo build, correct AppID and separate profile.
- [ ] **T095** Demo release candidate and store review. Готово: reviewed package; публикация только по подтверждению владельца. Сохранить Git revision и build hash.

## 7. Полная игра — эпохи и расширение рынка

- [ ] **T096** Era calendar/data, transition news, unlock rules and market coefficients. Готово: 4 eras and 3 transitions independent from player milestones, no forced AI adoption.
- [ ] **T097** Era soft goals, progression and final legacy score. Готово: continue sandbox after final, player not trapped behind one strategy.
- [ ] **T098** Platforms PocketOS, HomeStation, StreamGrid: demand, fees, license, tech. Готово: 4 distinct platforms, locked/incompatible previews.
- [ ] **T099** Expand genre/topic/audience catalog to 10/16/3 with compatibility data. Готово: all combos have valid values; no guaranteed winning combination.
- [ ] **T100** Add Small/Medium/Large project packages, artist and role-specific tasks. Готово: scope/cost/work scales, missing art has outsourcing/generalist alternative.
- [ ] **T101** Marketing budget, campaign effects and diminishing returns. Готово: actual spend, bounded awareness, marketing cannot guarantee success.
- [ ] **T102** Publisher offers and agreements. Готово: advance, revenue share, deadline/platform constraints, contract termination explicit.
- [ ] **T103** IP/franchise models and sequel project. Готово: fans inheritance capped, franchise fatigue; no duplicate original sales.
- [ ] **T104** DLC lifecycle and cap 2 significant DLC. Готово: separate work/release and sales without double counting parent.
- [ ] **T105** Port projects and platform product relation. Готово: new license+QA, product sales separated by platform, aggregate correct.
- [ ] **T106** Product legacy/archive policy, bounded support and historical aggregation. Готово: long-run save grows within profiled limits; archive explicit.
- [ ] **T107** Expanded roles Producer/Marketing/Support/Artist and complete skill progression. Готово: 8 roles, 12 traits, training and mentor tests.
- [ ] **T108** Three teams and producer automation. Готово: support reserve, priorities, no duplicate work; UI preview staffing plan.
- [ ] **T109** Four office layouts, rent/upgrades, furniture inventory and relocation UI. Готово: clean transition, retained IDs, every layout can fit required capacity.
- [ ] **T110** Complete 24 furniture catalog with prefab and icon validation. Готово: all functional items have capacity/effects, decor does not block necessary access.
- [ ] **T111** 16 tech modules, research progression, platform compatibility, engine licensing. Готово: licensing max 3 contracts, bounded recurring income and support.
- [ ] **T112** Extend competitor templates to 8, era-dependent behavior and release diversity. Готово: forecasts reflect saturation, rivals not fully simulated.
- [ ] **T113** 15 contract templates incl. outsourcing/engine license. Готово: content validation, realistic within game balance, repeat rescue restrictions.

## 8. ИИ и роботы (реализовывать только после хорошего demo loop)

- [ ] **T114** AI policy per project Human-only/Assisted/Automated, task eligibility matrix. Готово: policy snapshot, human creative tasks remain required where specified.
- [ ] **T115** Cloud compute subscription and local server capacity. Готово: recurring costs, capacity bottleneck, no real network calls, no infinite power.
- [ ] **T116** AI productivity/review work/debt/bug consequences. Готово: cost vs saved work breakdown; benefits capped, tests for all policies.
- [ ] **T117** AI market trust, disclosure and originality modifiers. Готово: audience specific and bounded, human-only viable at equivalent investment.
- [ ] **T118** AI events E18–E23 with predictable choices, expiry, effect. Готово: no mandatory AI adoption, rollback/reload exactly once.
- [ ] **T119** RobotInstance definitions, purchase/sell, capacity, condition. Готово: QA/Office/Build archetypes, cost/upkeep ledger.
- [ ] **T120** Charge stations/power/compute resources and maintenance jobs. Готово: robots cannot work while broken or resource-starved; human fallback.
- [ ] **T121** Extend work scheduler for heterogeneous workers, no duplicate assignment. Готово: robot eligibility, no creative replacement, actual productivity.
- [ ] **T122** Robot prefab + three color/role variants, charge/work/repair animations. Готово: same art style, visual model never drives simulation, performance budget.
- [ ] **T123** Automation UI: policies, costs, capacity, predicted productivity, maintenance. Готово: explain why bot idle, sell/decommission confirmation.
- [ ] **T124** Robot events E24–E28 and hybrid era news. Готово: recovery path after outage, no unavoidable bankruptcy from one event.
- [ ] **T125** Simulate three viable play styles (human/tech/hybrid) over same seeded market. Готово: at least one successful run each, document balance disparities; iterate until no automatic dominant path.

## 9. Полировка полного контента

- [ ] **T126** Complete event set E09–E17, E29–E30 + 10 extras; total 40. Готово: each has localization, condition, choices/default and tests; no placeholder effects.
- [ ] **T127** Expand tutorials/context help for era transitions, tech, AI, robots, migration, advanced finance. Готово: players learn at unlock, skip/replay safe.
- [ ] **T128** Full UI for marketing, publisher, IP/DLC/port, platform details. Готово: every implemented command reachable, no hidden debug requirements.
- [ ] **T129** Complete news/feedback writing, game cover templates and fictional brand icons. Готово: EN/UK/RU, asset provenance and no borrowed logos.
- [ ] **T130** Era visual variants, wall/floor materials, office lighting and decorations, monitor displays. Готово: 4 screenshots clearly distinct but cohesive, no new scene per era.
- [ ] **T131** Office life polish: meetings, coffee, idle movement, celebrations, accessibility reduced motion. Готово: stable routes, no repeated celebration on load.
- [ ] **T132** Music 3–4 loops and transitions, SFX coverage and volume balance. Готово: no clipping, source/license files included, user mute honored.
- [ ] **T133** Difficulty Relaxed/Standard; win/continue/legacy recap. Готово: no irreversible employee departure in relaxed, standard mechanics documented.
- [ ] **T134** 15 achievements domain milestones, optional Steam adapter. Готово: idempotent local unlocks, offline fallback, integration test on Steam branch.
- [ ] **T135** Accessibility/keyboard navigation, text contrast, motion, UI scale, tooltips. Готово: no essential information color-only; test all screens.
- [ ] **T136** Complete translation QA for full catalog and dynamic formatting. Готово: no missing keys, English reviewed by human before store, no clipping.

## 10. Production readiness and release

- [ ] **T137** Full seeded simulation and invariant stress suite (10+ seeds, 500+ weeks). Готово: no double ledger, negative cash, broken references, scheduler deadlock; record failures and fix.
- [ ] **T138** Performance profiling Core tick, UI queries, save serialization, GC. Готово: baseline and measured results for typical/maximum office, eliminate hot-path repeated serialization and full UI rebuilds if demonstrated bottleneck.
- [ ] **T139** Render profiling 30 humans+12 robots, camera, shadows, UI Toolkit. Готово: 60 FPS target assessed with named hardware, documented quality presets; no blanket claim without measurement.
- [ ] **T140** Save fuzz/backup/crash tests, migrations, disk full/permission failure. Готово: recovery visible, no silent reset, old valid save preserved.
- [ ] **T141** Platform test matrix Windows standalone incl. low resolution, ultrawide, alt-tab, resize, keyboard layout, fullscreen, offline Steam. Готово: no P0/P1; Deck compatibility not advertised unless tested.
- [ ] **T142** Balance long sessions and 3 play styles, publisher/AI/robot economics. Готово: measured completion time, no infinite money exploits, recovery paths; tune data not code.
- [ ] **T143** Full campaign human playtest; identify repetition, unclear choices, bottlenecks. Готово: at least 5 external sessions and fixes; if no testers, explicitly blocked.
- [ ] **T144** Asset cleanup and build contents audit, licenses/credits, third-party notices. Готово: only used content, source metadata retained; no paid/pirated assets or copyrighted music.
- [ ] **T145** Steamworks integration: AppID, overlay, achievements, optional Cloud after save tests, store localization. Готово: no hard dependency on Steam offline, proper depot/profile paths; Cloud optional, no false claims.
- [ ] **T146** Steam store assets: capsule graphics per current requirements, 6–8 screenshots of actual game, trailer 45–75s, description EN/UK/RU. Готово: real screenshots, clear gameplay and AI/robot hook, owner approved.
- [ ] **T147** Steam Content Survey and privacy/AI asset audit, age ratings and legal checklist. Готово: accurately disclose shipped AI-generated content when required; simulated AI mechanics alone not live-generated AI. Owner handles declarations.
- [ ] **T148** Build pipeline versioned reproducible Windows x64 builds, demo/full configs, logs, symbols archive. Готово: clean checkout build or documented manual procedure; compare revision and hash.
- [ ] **T149** Store and build review, Coming Soon minimum, Steam Direct waiting requirements, pricing/regional settings. Готово: owner verifies current Steamworks checklist, no automatic spending/publish.
- [ ] **T150** Release candidate regression, clean install/upgrade, no cheats/debug menus, credits/settings/exit. Готово: zero known P0/P1, accepted P2 issues documented.
- [ ] **T151** Freeze release branch, record version 1.0.0, changelog, backup, previous depot rollback instructions. Готово: reproducible artifact and tested rollback with non-destructive save handling.
- [ ] **T152** Owner-approved release checklist and release day smoke test; announcement, demo link, support contact. Готово: release only with explicit owner action; verify live installation and game launch.
- [ ] **T153** Post-release 1.0.1 triage procedure: crash/save blockers first, feedback, hotfix branch, migration regression, patch notes. Готово: documented workflow; actual patches are separate tasks based on reported issues.

## Gates (stop and verify)
- G0 after T007: project builds, design and architecture fixed.
- G1 after T060: core loop works headless and game economy has meaningful choices; do not expand content until it works.
- G2 after T083: polished playable slice with office UI and tutorial.
- G3 after T095: publishable demo; owner decides if extending scope is justified by playtests. Not a sales guarantee.
- G4 after T125: full feature complete, all 3 strategies viable.
- G5 after T136: content complete, feature freeze.
- G6 after T152: reviewed 1.0 release, no release-blocking known defects.

## Общий запрос для Codex на каждую задачу

```
Работай над задачей TXXX из Docs/CodeXRoadmap.md. Прочитай Docs/GDD.md,
Architecture.md, соответствующие ADR и существующий код. Не реализуй следующие
задачи заранее. Сохраняй RD-модули и актуальные публичные API, если изменение
не требуется. Используй production-ready C#, простую архитектуру и локальные
зависимости; не вводи глобальный event bus. Core без Unity types. Новые правила
должны проверяться детерминированными EditMode tests, UI — PlayMode/manual checks.
Проверь сохранение, отказ команды без мутации, повторное выполнение и reload там,
где это имеет смысл. Обнови документы и Progress.md. В конце перечисли файлы,
изменённые правила, фактические тесты и их результаты, непроверенные пункты и
следующую задачу. Не выдумывай результаты компиляции/тестов. Не публикуй и не
коммить без явного разрешения. Если обнаружен конфликт GDD с репозиторием,
зафиксируй его и выбери минимальное обратимое решение, не расширяя scope.
```

## Первый запрос (T001–T002, документация и аудит; без реализации)

```
Мы меняем направление RD_Corporation: вместо Android idle-тайкуна делаем Steam
3D симулятор игровой студии. Прочитай приложенные 01_GDD.md, 02_CODEX_ROADMAP.md,
03_ASSETS.md и весь текущий проект. На этом шаге не переписывай Runtime.
1. Проверь Git status, версию Unity, manifest, asmdef, сцены, тесты, RD-модули,
   локализацию, сторонние assets и save paths. Не стирай изменения.
2. Найди, что реально уже реализовано и работает. Сверь с аудитом в roadmap;
   отличай наблюдаемый код от предположений. Запусти доступные проверки.
3. Архивируй старый GDD, создай Docs/GDD.md с новым GDD, Docs/CodeXRoadmap.md,
   Docs/Assets.md, Docs/Architecture.md, Docs/CurrentState.md, Docs/Progress.md,
   Docs/ADR/001-steam-pivot.md. Не копируй устаревшие Android требования в новый GDD.
4. Зафиксируй границы: Core pure C#, Application session/commands/queries,
   Infrastructure adapters, Gameplay views, UI presenters, Bootstrap DI;
   активный simulation clock, отсутствие офлайн-начисления, отдельный Steam save.
5. Предложи точную карту переносимых/заменяемых классов и рисков. Запиши
   найденные расхождения, зависимости и минимальные изменения для T003–T007.
6. Отчёт: результаты компиляции и тестов (только фактически выполненные),
   список документов и нерешённых вопросов. Остановись после аудита и docs.
```

Не переводить все 153 задачи в один агентский run. Каждую закрывать по Definition of Done и ревью. При обнаружении технической проблемы добавить подзадачу, не считать весь этап готовым из-за прохождения компиляции.
