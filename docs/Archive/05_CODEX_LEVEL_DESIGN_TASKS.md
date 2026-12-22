# RD Corporation — Codex Level Design Implementation Backlog

**Версия:** 1.0 proposal · **Статус всех LD-задач:** не начаты / требуют проверки живого репозитория.  
**Связанные документы:** `01_GDD.md`, `02_CODEX_ROADMAP.md`, `03_ASSETS.md`, `04_LEVEL_DESIGN.md`, `GameData/README.md` и CSV.

Этот backlog детализирует level design и связанные механики. **Он не заменяет 153 задачи основного roadmap** и не должен выполняться независимо от него. LD-ID — подзадачи соответствующих T-ID; если T уже реально реализована и проверена, выполнить только недостающую часть LD. Не строить вторую симуляцию, второй каталог или второй scheduler. Каждый acceptance criterion — проверяемая цель, не заявление о готовности.

## 0. Правила работы Codex

1. Перед изменениями прочитать `AGENTS.md` (если есть), инструкции проекта, актуальные GDD, LDD, ADR, GameData schema/README, текущие T/LD и смежный код. Проверить `git status`, не удалять пользовательские изменения. Реальные пути/имена классов из репозитория имеют приоритет над предлагаемыми именами ниже.
2. Одна LD-задача или явно разрешённый небольшой batch за запуск. Если базовая T-задача ещё не готова — сначала она. Проверить реальные tests/compile; если Unity/лицензия недоступны, указать blocker и точный способ проверки, не считать acceptance выполненной.
3. Изменения additive и минимальные: pure C# Core, Application commands/queries, Infrastructure save/content, Gameplay view и UI presenters, Bootstrap DI. RD.* пакеты не форкать без необходимости. Сохранить public API, где возможно. Не вводить универсальный event bus, тяжёлый ECS/DI framework или отдельную NavMesh-систему без измеренной потребности.
4. CSV source of truth для числовых definitions. Новые механические параметры добавлять через ADR + обновление CSV/schema/manifest/validator/tests. Не менять цену/баланс из предположения. Текстовые ключи — localization.csv, EN/UK/RU для демо, десять колонок сохранены. Не выдавать raw key в UI.
5. Команды транзакционны: preview pure; validate на актуальном снимке; mutation + ledger + save одним согласованным commit; UI использует snapshot после успеха. Отказ не меняет state/RNG. Работа и время не зависят от Unity view. Изменения старого Android schema 4 исключить.
6. Для каждой задачи результат: список файлов, описание изменений, тесты и фактические логи, ручные проверки (если выполнены), оставшиеся риски, расхождения с LDD, статус T/LD в Progress. Не коммитить, не пушить, не публиковать Steam без разрешения. Не переходить через gate, если проверка не пройдена.

## 1. Карта текущего кода и предлагаемых границ

Из Runtime dump от 09.12.2026 видно (не проверено в компиляции): `Core/CompanySimulation.cs` + partials `CompanyOffice`, `CompanyOperations`, `Campaign`; `Core/CompanyState.cs`; `Core/OfficeGrid.cs` использует `Width=9`, `Depth=6`, `AnnexWidth=3`, `Entrance=(4,0)`, hardcoded `Price`, `Size`, `CanCross`; BFS и подходы уже есть. `Application/CompanySession.cs` использует UTC `AdvanceTo`, копии state и `AsyncGate`; `Infrastructure/CompanySave.cs`, `Gameplay/OfficeLayoutView.cs`, `UI/OfficeCameraControls.cs`, `OfficeEmployeeMarkers.cs`, `OfficePanels.cs`, `OfficeOrderBoard.cs`, `OfficeTutorial.cs`, `OfficeCityPanel.cs`, `OfficeOperationsPanel.cs`, `Bootstrap/OfficePreview.cs`. Это кандидаты на перенос, не подтверждение работоспособности.

| Слой | Предлагаемая область ответственности | Что переиспользовать |
|---|---|---|
| Core/Office | `OfficeDefinition`, `FurnitureDefinition`, `GridCell`, `Placement`, `LayoutSnapshot`, `GridValidator`, `GridPathfinder`, `OfficeEffects`, `OfficeResources` | BFS/rotation/placement из OfficeGrid, без жёстких annex/price switch |
| Core/Workforce | Employee/Robot instances, team, skill, assignments, scheduler, reservations | Employees/CompanyOffice/CompanyOperations, не отдельный office scheduler |
| Core/Simulation, Projects, Economy | календарь, stages, portfolio, ledger, deterministic event processing | CompanySimulation/State, но новая Steam timeline вместо UTC |
| Application | `BuildCommand`, `MoveCommand`, `SellCommand`, `RelocateOfficeCommand`, preview/read models, transaction/session | CompanySession transaction pattern, без offline advance |
| Infrastructure | typed registry/CSV importer, Steam profile save, settings, prefab registry adapter | CompanySave/RD.Save, RD.Localization, RD.Settings |
| Gameplay | OfficeSceneBuilder, GridWorldMapper, FurnitureView, AgentView, CameraController | OfficeLayoutView, CameraControls; логика чтения snapshot |
| UI | BuildPresenter, OfficeInspector, StaffMarkerPresenter, RelocationDraft, Automation, HUD/deep link | OfficePanels/OrderBoard/Markers/Tutorial, постепенно разделять |
| Bootstrap | composition root, lifetime, subscriptions | OfficePreview, RD.DependencyInjection/RD.Timers |

Предлагаемые типы не обязательны как отдельные классы: предпочесть минимальную структуру, не создавать лишние wrappers/abstractions. Все domain tests в существующих asmdef test assemblies или новых по правилам проекта; Editor-only importer не попадает в Core/runtime assembly.

## 2. Порядок работ и gates

| Gate | Родительский этап | Подзадачи | Что должно существовать |
|---|---|---|---|
| LD-A | T001–T030 | LD001–LD010 | решения/данные/fixtures, active sim и отдельный save |
| LD-B | T031–T044 | LD011–LD026 | headless офис, ресурсы, люди, работа |
| LD-C | T045–T060 | LD027–LD034 | Tiny+контракт+QA+release+patch, общий sim |
| LD-D | T061–T083 | LD035–LD053 | визуальный гараж, build/relocation UX, камера, tutorial |
| LD-E | T084–T095 | LD054–LD059 | демо: полноценный пользовательский loop |
| LD-F | T096–T113 | LD060–LD068 | эпохи, четыре офиса, портфель, команды |
| LD-G | T114–T125 | LD069–LD081 | ИИ, роботы, дефициты, альтернативные стратегии |
| LD-H | T126–T153 | LD082–LD093 | контент, баланс, perf, RC, передача на Steam release |

Группы не отменяют строгие зависимости основного roadmap: например LD035 после T061, а не одновременно с незавершённым T045. Внутри родительских задач допускается порядок по графу зависимостей. Все функции, которым нужен будущий feature, проверять сначала заглушкой **данных/fixture**, а не реализовывать полный feature раньше этапа. Не показывать feature в UI до реальной работоспособности.

## 3. LD-A — аудит и фиксация правил

- [ ] **LD001 — Аудит текущего состояния (T001–T002; dep: —).** Проверить repo, Unity version, asmdef, package manifest, scenes/prefabs/UITK UXML/USS, RD.* integration, save paths и tests; сверить dump. **AC:** `Docs/CurrentState.md` с таблицей implemented/partial/missing и реальными результатами. Runtime не менять.
- [ ] **LD002 — Утверждение LDD и ADR (T003–T007; dep: LD001).** Добавить `04_LEVEL_DESIGN.md`, этот backlog, `ADR/level-design-rules.md`; записать source precedence и все вопросы §12: grid origin, декор, demo, capacity, timing, office billing, undo, comfort, AI. **AC:** решения или явно помеченные блокеры, никакого молчаливого изменения CSV. Не принимать спорный balance как подтверждённый.
- [ ] **LD003 — Разделение профилей и времени (T008–T022; dep: LD002).** Использовать Steam save schema/active calendar из базового T. Не вызвать старый `AdvanceTo` для нового профиля, не трогать Android. **AC:** 1×/4×/pause/closed/reload тесты; старый save не перезаписан.
- [ ] **LD004 — Typed definitions (T028; dep: LD002, T023–T027).** Импорт `offices`, `furniture`, `furniture_effects`, `starting_*`, `work_packages`, `balance`. Явные maps, int/bp, stable ID, prefab_id, approach_side, blocks_walk, demo flag. **AC:** fixture CSV импортируется, нет hardcoded fallback price/size, неизвестная колонка/enum → диагностика по строке.
- [ ] **LD005 — Cross-table validation (T029–T030; dep: LD004).** Проверить ranges, office bounds/entrance, footprint, flags, resource units, references, initial employees/desks, era availability. **AC:** 4 офиса, 24 предмета, 10 demo, 2 человека, 3 вещи; отдельные negative tests с испорченным входом/дубликатом/неверным ref. Повторный импорт идемпотентен.
- [ ] **LD006 — Layout fixtures (T030; dep: LD004).** Из §4 LDD создать test fixtures LD-G0/G1/L1/S1/H1 с координатами и rotations, не выдавать их за runtime starting layouts. **AC:** LD-G0 совпадает со starting_furniture; остальные доступны только тестам/approved preview. Никаких бесплатных новых вещей игроку.
- [ ] **LD007 — Definition of placement result (T030–T031; dep: LD002, LD004).** Зафиксировать error enum, revision, preview result (стоимость, footprint, подход, причины, deltas), правило stale. **AC:** design/API documented, неизвестные ошибки не превращаются в valid, UI-independent result.
- [ ] **LD008 — Схема состояния офиса (T030–T031; dep: LD003, LD004).** OfficeId, layout placements, inventory, instanceId, paidPrice, worker references, nextId, revision, serializable state. **AC:** stable IDs после reload, warehouse item не даёт resource, отсутствует Unity GameObject reference в save.
- [ ] **LD009 — Resolve demo contradictions (T030; dep: LD002, LD004).** Loft demo=0; T088 указывает E01–E08, CSV фактически E01/E02/E03/E06/E07/E08/E13/E15 — согласовать изменение roadmap; E08 в Indie при нулевых rival releases; patch tutorial без багов; milestone и demo week cap. **AC:** ADR с конкретной выбранной семантикой; validator не включает запрещённый контент; не генерировать фиктивного конкурента без решения.
- [ ] **LD010 — Test harness и regression fixture (T030; dep: LD003–LD009).** Завести seeded state builder и snapshot comparison, smoke import headless. **AC:** одна команда запуска доменных тестов (или документированный Unity runner), baseline фактически записан. Если нет окружения — gate blocked.

**Gate LD-A:** источник данных подключён, противоречия явно разрешены для демо, новый clock/save работает, старые данные не уничтожены. Не начинать массовый импорт моделей.

## 4. LD-B — grid, строительство, люди, ресурсы (headless)

- [ ] **LD011 — Parametric grid (T031; dep: LD007–LD010).** GridCell, bounds, entrance из OfficeDefinition; убрать old `AnnexWidth` и `CanCross` из Steam path. **AC:** все 4 размера, (2,1)/(5,1)/(7,1)/(9,1), invalid negatives; старый Android path при наличии не сломан.
- [ ] **LD012 — Footprint & rotation (T031–T032; dep: LD011).** Anchor lower-left, r0..3, swap dims, approach как §3; none не требует подход. **AC:** прямоугольник 1×2/2×1/2×2, 4 rotations, invalid r и edge rejection; тест exact cells.
- [ ] **LD013 — Occupancy map (T031–T032; dep: LD012).** Разделить reserved footprint и walk-blocked cells; entrance неприкосновенен; nonblocking decor проходим, но не допускает overlap. **AC:** проход через poster/decoration, overlap invalid, вход blocked даже nonblocking placement.
- [ ] **LD014 — BFS/pathfinder (T031; dep: LD013).** 4-neighbor stable order, reachability from entrance и путь между подходами; кэш по layout revision. **AC:** no diagonal/corner cuts, все 5 fixtures valid, искусственная перегородка создаёт NoAccess; повторный вызов stable.
- [ ] **LD015 — Full-plan validator (T033; dep: LD011–LD014).** Проверить весь итоговый layout, unlock, cost, capacity/power prerequisites; reason priority. **AC:** invalid mutation tests: outside/overlap/blocked approach/entrance/locked, изменение одного предмета не ломает чужой подход.
- [ ] **LD016 — New-game layout (T033, T036; dep: LD008, LD015).** Spawn из starting_furniture/starting_employees; paidPrice сохраняется, cash не списывается повторно, начальный QA powered. **AC:** cash=6000 standard, 2 workers, 2 desks, 1 QA, power=1/4, entry=(2,1), оба назначения существуют.
- [ ] **LD017 — Resource query (T032, T034; dep: LD015–LD016).** Desk/QA/training/support slots, power/compute/charge capacities из установленной мебели; distinct IDs слотов, inventory excluded. **AC:** sale/store/build изменяют только соответствующие ресурсы; base desk power=0, rack не даёт compute. Robot allocation пока fixture.
- [ ] **LD018 — Build preview/commit (T033; dep: LD015–LD017).** Preview pure, buy validates revision, affordability/nominal power, new ID and paidPrice, one ledger debit. **AC:** на двух одинаковых previews две команды не списывают сверх денег; stale/reject без мутации, restart after commit не дублирует.
- [ ] **LD019 — Move/store/place/sell (T033; dep: LD018).** Move free, identity/paidPrice сохраняются; inventory transitions; sale half actual paidPrice; assigned desk lock; explicit shutdown confirmation для удаляемого active resource. **AC:** no double placement/sale, назначенный desk не продан, work remains, store не даёт capacity, gift price semantics.
- [ ] **LD020 — Scoped undo (T033; dep: LD019).** Только допустимый last build/move/store/place, ревизия и отсутствие tick/другой command; компенсирующая запись purchase refund. **AC:** undo после другого действия/settlement отклонён, ID не переиспользуется, sell не reversible, ledger reconciles.
- [ ] **LD021 — Effect distance/recipient (T034; dep: LD014, LD017).** Approach-to-approach path distance, nearest accessible neighbor for none; targets по фактическому назначению worker/resource. **AC:** QA adjacency 2 vs 3 cells, перегородка меняет path; несколько растений max same effect; один получатель не получает повторный бонус.
- [ ] **LD022 — Effect mapping & caps (T034; dep: LD021, LD002).** Implement согласованные mapping для adjacency/synergy/forecast/comfort/quiet/noise/rest, fixed-point и caps. **AC:** QA+10%, kitchen не даёт прямой WU, zone rate≤25%, synergy≤15%; preview before/after = actual. Если mapping не согласован, оставить blocker, а не придумать коэффициенты.
- [ ] **LD023 — Employee & home desk (T036–T038; dep: LD016–LD017).** Candidate IDs, hire/fire, role/skill, desk assignment и capacity; no desk after relocation. **AC:** 2 разных workers не делят desk, hire fee one, fire frees reservations, salary and compensation reconcile, 6 demo max.
- [ ] **LD024 — Training/rest/traits (T039–T041; dep: LD022–LD023).** Training slot, mentor cost, XP, fatigue/motivation, crunch limit, rest; effects applied once. **AC:** нельзя работать и учиться одновременно, level cap, после rest восстановление, no permanent crunch, reload preserves duration.
- [ ] **LD025 — Single scheduler/resource reservation (T042–T043; dep: LD017, LD023–LD024).** Work packages eligibility, priority/deadline/ID, manual pin, desk/QA/training/support reservations atomic; no double assign; fallback generalist. **AC:** two jobs one QA slot, reassignment сохраняет work; support basic desk valid; locked resource explains reason; same seed+commands same result.
- [ ] **LD026 — Relocation domain draft + query (T035, T044; dep: LD019 для relocation draft; LD023–LD025 для финального query).** Pure draft inventory/placements/expenses, nominal capacity, available resources, blockers/action targets; atomic relocation command, new rent rule. **AC:** cancel equal snapshot, confirm IDs/pay once, invalid small office rejects, missing home desk pauses job, save failure safe. UI позже; полные unlock T109.

**Gate LD-B:** на чистых domain tests проходят все пять fixture layouts (HQ проверяет структуру и номинальные значения, не полную AI-симуляцию), invalid placement, buy/move/sell/undo, slots, эффекты, hire/training и переезд. Ни один тест не требует загрузки Unity scene, except runner itself. При наличии несовпадения API старого кода — точечный адаптер, не mass rewrite.

## 5. LD-C — связанный production loop

- [ ] **LD027 — Project/contract resource requirements (T045–T047, T049; dep: LD025).** Связать work_packages и production stages с ресурсами; contract vs own product. **AC:** `prototype` 4/18/5 WU, Tiny 12/32/12, programming/art split 50/50, ни один этап не получает скрытый slot.
- [ ] **LD028 — Stage scheduling & blockers (T049–T050; dep: LD027).** Concept→Production parallel programming/art→QA→Ready, explicit release, rework. **AC:** QA до завершения обоих пакетов запрещён, generalist закрывает art в Indie, NoQaSlot/Priority/NoWorker доступны query, нет зависания из-за view.
- [ ] **LD029 — Forecast breakdown (T048, T051–T052; dep: LD022, LD027 для базового forecast; LD028 для уточнения после scheduler).** Pure projected rate/ETA/cost from snapshot, compat/skill/equipment/effects/queue. **AC:** недостижимая работа возвращает blocker, не 0, forecast меняется при реальном move/hire, не изменяет state/RNG; board effect уменьшает uncertainty по ADR.
- [ ] **LD030 — Ready/release transaction (T051–T053; dep: LD028–LD029).** Quality/debt/bugs, pinned modules, seeded reviews, explicit confirmation. **AC:** same release result after load, release ID unique, cannot double-release, no sales before agreed boundary, rush consequences visible.
- [ ] **LD031 — Contract economics & monthly reporting (T045–T060; dep: LD027–LD030, базовая Economy).** Проверить аванс/остаток/штрафы, fixed monthly costs and runway, debt. **AC:** пример 6000+1500−950=6550 при оговорённых условиях, payroll/rent once, не списывать стартовую мебель, negative cash prevented.
- [ ] **LD032 — Product sales & patch jobs (T054–T056; dep: LD030).** Продажи из sim; patch/поддержка используют тот же scheduler/QA. **AC:** первая неделя продаж согласно rule, patch competes with new work, QA queue видит оба jobs; reload no duplicates.
- [ ] **LD033 — Module/reuse/migration jobs (T057–T059; dep: LD025, LD030).** Research/WU и pinned versions, reuse и debt, migration if in phase scope. **AC:** созданная версия не меняет старый продукт, при отказе отмены progress не теряется; новый модуль влияет только на свои packages.
- [ ] **LD034 — Demo core loop stress (T060; dep: LD027–LD033).** Headless LS01/04/06/07/16, seeded alternate strategy, zero cash and no workers. **AC:** Tiny release + patch/research + recovery achievable, recorded cash/ETA actual; 1× vs 4× match at equal commands; при проблеме сначала balance fix/ADR, не визуальные обходы.

**Gate LD-C:** основной цикл работает без UI. Не начинать 40 событий, роботов и полный контент до этого gate.

## 6. LD-D — визуальный офис, камера, UI и обучение

- [ ] **LD035 — Art test and reference scale (T061; dep: LD-C).** Импорт только выбранного furniture/character pack из ASSETS.md, лицензии, 1 м/cell hypothesis. Сделать LD-G0 scene test. **AC:** screenshot 1080p, человек/стол читаемы, scale/pivot/rig decisions documented, approval перед массовым импортом.
- [ ] **LD036 — GridWorldMapper (T062; dep: LD011, LD035).** Cell↔world, footprint centers, rotation, ray-plane picking, outside not clamped. **AC:** round-trip всех corners, r0..3, nonzero scene origin, no coordinate shift after camera yaw.
- [ ] **LD037 — Office scene builder (T062; dep: LD036).** Floor/walls/entrance from definition, cutaway visible near walls, logical z=1 entry respected. **AC:** one scene, LD-G0 and test different dimension build, old scene objects cleaned, no state writes, repeated render no duplicates.
- [ ] **LD038 — Furniture prefab registry (T063; dep: LD035–LD037).** 10 demo prefabs/icons, anchor conventions, collider picking, scale/pivot variants, null asset validation. **AC:** each demo ID bound, footprint matches model, no missing refs; preview ghost not solid collider blocking own pick.
- [ ] **LD039 — Snapshot-driven furniture views (T063; dep: LD037–LD038).** Map instance IDs→views, spawn/update/remove, pool/reuse, inventory not visible. **AC:** build/move/store/sell reflected once, repeated snapshot no duplication, view failure can retry without ledger mutation.
- [ ] **LD040 — Camera controller (T064; dep: LD036–LD037).** Orthographic pan/zoom/yaw/reset, layout-derived bounds, wall cutaway, keyboard/mouse and remap integration. **AC:** 4 yaws and 4 office sizes, focus on selected, no UI click-through, no hotkeys in text fields, 720p/1080p/ultrawide test.
- [ ] **LD041 — Build ghost interaction (T065; dep: LD018, LD036, LD038, LD040).** Hover, rotate R/buttons, choose cell, valid/invalid text/icon, draw footprint/approach/reasons, confirm/cancel. **AC:** no command on hover, blocked click no cash mutation, Escape cancels ghost first, mouse/keyboard placement works.
- [ ] **LD042 — Build catalog & preview deltas (T076; dep: LD041, LD022).** Categories, filters/unlocks, price/dims, power/capacity, before/after effects, stale preview and confirmed result. **AC:** all demo objects reachable, disabled reason localized, no hidden debug command, preview equals commit.
- [ ] **LD043 — Move/store/sell/undo UI (T076; dep: LD019–LD020, LD041–LD042).** Selected item inspector, inventory, delete confirmation, in-use locks, capacity shutdown warning, undo availability. **AC:** click-through safe, reject shows reason, IDs/cash correct, no duplicate UI event subscription.
- [ ] **LD044 — Agent prefab and animation adapter (T066; dep: LD035, LD036, LD025).** Character rig, role markers, walk/sit/work/idle/meeting/rest; Animator view only. **AC:** correct pose for assignments, missing animation fallback, simulation unchanged if Animator disabled.
- [ ] **LD045 — Route presentation (T066; dep: LD014, LD039, LD044).** Cached grid paths, waypoint centers, replan on layout revision, shared approach visual offsets/queue, recovery nearest reachable. **AC:** no walk through blockers after furniture move; routes not physics dependency; same state headless/PlayMode after identical commands.
- [ ] **LD046 — Markers & world selection (T067; dep: LD044–LD045, LD040).** Hover/click person/resource, screen-space marker, selected detail, distant aggregate, offscreen hide. **AC:** marker not covering HUD, proper target link, selected survives layout updates, no O(n²) overlap issue at max agents without profiling evidence.
- [ ] **LD047 — Bootstrap & presenters lifecycle (T068–T069; dep: LD-C).** Split OfficePreview composition root, controller, navigation, view adapters, shared UI Toolkit tokens and templates. **AC:** no gameplay decisions in MonoBehaviour; repeated enter/exit subscriptions disposed, error status localized, no new global bus.
- [ ] **LD048 — HUD & inspector (T070, T075; dep: LD047, LD046).** Cash, net, week/era, rep, workers, warnings, speeds, employee/desk/QA inspector. **AC:** pause in all screens, revision-based update, blocker deep-links correct, no duplicate active card; mark selected resource.
- [ ] **LD049 — Project/Games/Tech/Finance screen links (T071–T078; dep: LD028–LD033, LD048).** Reuse actual presenters/commands, QA queue, release reasons, income/chart, research, patch. **AC:** LS04/07/16 playable from UI, no console, back restores context, no raw enum/key.
- [ ] **LD050 — Office selector & relocation draft UI (T076, T109; dep: LD026, LD042–LD043, LD047).** Current layout and locked previews, before/after costs, inventory draft, no payment until confirm, view rebuild once. **AC:** in demo only Garage interactive; full fixture transition cancel/confirm tested separately; small office capacity error. Enable full purchase at T109.
- [ ] **LD051 — Overlay & accessibility pass (T069, T080–T081; dep: LD041–LD048).** Toggle grid/routes/effects/power/comfort, text+icon, keyboard focus, scale, scroll, screen size and localized keys. **AC:** LS15 at 1280×720, no clipping EN/UK/RU, longer strings/glyphs, overlay doesn't change state.
- [ ] **LD052 — Audio/visual feedback (T082; dep: LD039, LD044, LD048).** Build confirm/reject, release once by ID, QA, ambience, mute/music/SFX, reduced motion. **AC:** no repeated release upon reload, settings persist separately, effects no time dependency.
- [ ] **LD053 — State-driven tutorial (T083; dep: LD009, LD049–LD052).** Use tutorial.csv predicates, nonblocking steps, skip/replay, contextual target, clean profile test, no compulsory bad release. **AC:** completed facts recognized after reload, player can take alternative legal path, demo milestone agreed and visible, no softlock due to locked Loft.

**Gate LD-D:** один полноценный гараж в standalone/PlayMode; игрок выполняет найм, стройку, контракт, свою игру, QA, релиз, патч/альтернативу, просмотр финансов. Сцена не управляет симуляцией. Перед расширением контента снять реальный screenshot и пройти smoke test.

## 7. LD-E — события и демо

- [ ] **LD054 — Event target + location link (T084–T088; dep: LD-C, LD048–LD049).** Typed trigger/effect handlers from GameData, captured target, expiry, choice validation, default, saved resolution. **AC:** no duplicate reward, destroyed target safe, marker points to existing card, no hardcoded event-specific UI side effect.
- [ ] **LD055 — Demo event scenarios (T084–T090; dep: LD009, LD054).** E01/E02/E03/E06/E07/E08/E13/E15 as data flags, only eligible triggers, critical autopause. **AC:** each event test positive/negative condition and choices/default, no forced E08 absent rival, E13 grants inventory/paidPrice as specified.
- [ ] **LD056 — Era preview & demo cap (T089–T090, T094; dep: LD009, LD053, LD055).** Coming-next teaser, locked office/tech preview, milestone, Continue vs Exit/wishlist CTA (no forced browser). **AC:** demo stays Indie after week 96, no full-only content, save remains valid; milestone possible without bugged game.
- [ ] **LD057 — First-session pacing tests (T091–T095; dep: LD053–LD056).** Run LS01/04/07/15/16, contract and Tiny timings at different speed, record clicks/idle time/bottlenecks. **AC:** actual 30–45 min target assessed; at least 5 external participants for meaningful validation if available, otherwise blocked, document actual timings and fixes.
- [ ] **LD058 — Demo polish and feedback iteration (T091–T095; dep: LD057).** Fix most frequent blocker, tweak data by ADR, remove unnecessary modal/mandatory waiting, test both new and returning game. **AC:** no known P0/P1 and no essential guidance via developer explanation; regressions run, changes documented.
- [ ] **LD059 — Demo build gate (T095; dep: LD054–LD058).** Demo config, separate saves, clean build, no release-only assets/commands exposed, license audit. **AC:** actual runnable build or explicit missing Unity blocker, owner approval before expanding scope; no publishing here.

## 8. LD-F — четыре эпохи и полный офисный контент

- [ ] **LD060 — Era calendar transition (T096; dep: LD059).** Boundaries 1/97/337/673, independent milestones, unlock/market changes once, preserve IDs/projects. **AC:** near-boundary 1×/4× test, auto-pause stops precisely, old versions intact, democonfig capped.
- [ ] **LD061 — Era goals and legacy (T097; dep: LD060, LD002).** era_goals.csv, agreed profitable_weeks semantics, soft goals, creative/tech/efficient summary, continue. **AC:** human-only eligible, no calendar gate from goals, no automatic profit on expense-free weeks, sandbox after win.
- [ ] **LD062 — Larger production & product portfolio (T098–T106; dep: LD060, LD-C).** Extend existing project and Games queries for scales, roles, ports, marketing, publisher, sequel, DLC; shared QA/support. **AC:** all actual mechanics in corresponding T tasks, office indicators reflect workload, no separate job simulation.
- [ ] **LD063 — Expanded roles and teams (T107–T108; dep: LD023–LD025, LD060).** 8 roles, 12 traits, 3 teams, manual/auto policy, support reserve. **AC:** LS04 with teams, deterministic priority, staff count within cap, no worker double assignment; creator work remains human.
- [ ] **LD064 — Full office catalog and unlock (T109; dep: LD026, LD050, LD060).** 4 definitions, prices/rent/rep/era/capacity/power; office draft and downgrades. **AC:** Garage/Loft/Studio/HQ accessible at valid criteria, LS08/09, failed save/cancel no move cost, new rent at agreed boundary.
- [ ] **LD065 — Full geometry and scene variants (T109–T110; dep: LD037–LD040, LD064).** Load all layout fixtures, visual landmarks, material variants, scaling and camera. **AC:** 4 distinct rooms same scene builder, no hardcoded bounds, validated approach gizmos, render no orphan views.
- [ ] **LD066 — Complete furniture + overlays (T110; dep: LD038, LD065, LD022).** All 24 prefabs/icons, support/quiet/trophy/reception/infra categories, correct roles/effects. **AC:** registry validation, no phantom bonuses, visual nonblocking decor rules, QA/support/training visible; automation locked until era.
- [ ] **LD067 — Tech/license/market integration (T111–T113; dep: LD062–LD066).** Research/version/license jobs share scheduler; new rival cards affect forecast/event eligibility, 15 contracts including rescue rules. **AC:** support and tech visible in office, E08 actual target only, no separate permanent subsidy, 3 max license agreements.
- [ ] **LD068 — Professional/AI-era human-only path (T113; dep: LD060–LD067).** Seeded run through week 337, multiple offices optional, no AI requirement. **AC:** one human-only competitive release possible, valid jobs/ledger across moves; no forced infrastructure; if balance fails record and resolve before robot feature.

**Gate LD-F:** календарь, все офисы и портфель в одной сохраняемой компании. HQ геометрия и номинальные fixtures пройдены. Автоматизация пока недоступна игроку до собственной готовности.

## 9. LD-G — AI, compute, роботы

- [ ] **LD069 — Automation ADR and data validation (T114; dep: LD002, LD068).** Resolve art human requirement vs AI eligibility, compute billing, local/robot eligibility, power allocation, charge reservation, Office Bot service and build work, repair WU precedence. **AC:** exact units and formulas, tests planned, data changes reviewed. Без согласования не выдумывать бонус.
- [ ] **LD070 — Per-project AI policy & actual-use ledger (T114; dep: LD069).** Snapshot human/assisted/automated, eligibility, human requirement, history actual AI WU, disclosure. **AC:** human-only no forced AI costs, creative jobs not autonomous, fallback not counted as AI work, save persists policy/history.
- [ ] **LD071 — Local compute/source identity (T115; dep: LD017, LD066, LD069).** Server furniture supplies capacity 4, power 3, monthly upkeep; one identity/cost, inventory zero capacity. **AC:** place/store/repair changes available compute, no duplicate server from compute_sources, E19 grant inventory and purchase charged once.
- [ ] **LD072 — Cloud capacity and billing (T115; dep: LD069–LD071).** Subscription/trial, agreed monthly billing per policy/source, event modifiers; no real network. **AC:** trial expiry requires confirmation for paid use, no charge for local-only, cost preview=ledger, source limits correct.
- [ ] **LD073 — Power shortage and stable allocation (T115–T120; dep: LD017, LD069–LD072).** Nominal vs effective capacity, event temporary reduction, priorities, per-resource active/inactive, fallback. **AC:** installation rejects nominal excess, event can suspend resources without deletion, zero-draw desk works, deterministic partial outage.
- [ ] **LD074 — AI rate & review jobs (T116–T117; dep: LD070–LD073).** Apply boosts only to allocated eligible WU; review from actual assisted work with remainder; bug/debt/trust/originality mapping; review human-only. **AC:** no duplicate multipliers, no AI QA without eligibility, insufficient compute fallback, release blocked/rework/rush explicit; LS13 and disclosure.
- [ ] **LD075 — Robot instances and lifecycle (T119; dep: LD069, LD073).** 3 archetypes, purchase/deactivate/sell, persistent condition/paidPrice, cap human+robots, compute/power/charge requirements. **AC:** 12 robots max, office max 42, no purchase if required capacity unavailable unless approved inactive inventory policy; resale ledger deterministic, no duplicate robot ID.
- [ ] **LD076 — Charge and maintenance (T120; dep: LD075).** Slots reservation, station availability, condition wear/repair job, cost/restore; no continuous battery simulation. **AC:** condition 0 stops work, repair per-robot WU, human service required, cancel/reload safe, repair cost once, condition≤100.
- [ ] **LD077 — Heterogeneous scheduler (T121; dep: LD025, LD074–LD076).** Human and robot same work queue, explicit eligibility (`qa`, `build`, `office_service`), resource allocation atomic, human fallback. **AC:** no creative robot assignments, QA slots shared, Office Bot bounded actual savings from work, Build Bot idle if no build jobs; no money creation via fabricated jobs.
- [ ] **LD078 — Automation/robot visual presentation (T122; dep: LD044–LD046, LD075–LD077).** One robot rig/mesh, 3 variants, walk/charge/repair/QA states, server markers; routes pure view. **AC:** visual service/charge actual state, deactivated/broken visible, no animation altering work.
- [ ] **LD079 — Automation UI and resource overlay (T123; dep: LD071–LD078, LD051).** Policy selector, source allocation, power/compute/charge capacities and reservations, costs, condition, repair/disable. **AC:** LS11–13, preview costs, direct blocker links, keyboard and 720p accessible, no raw types.
- [ ] **LD080 — AI/robot events (T118, T124; dep: LD054, LD070–LD079).** E18–E28 (and related full events when scope permits), actual effect mapping including cloud change, power outage, robot maintenance. **AC:** choice/expiry/target/ledger exactly once, server grants no placement without command, outages recover, no forced layoffs or AI adoption.
- [ ] **LD081 — Hybrid HQ and strategy test (T125; dep: LD069–LD080).** Instantiate LD-H1, verify 30 humans+12 robots, 46/48 power, 16/16 local compute, 12/12 charge; simulate outage and human/tech/hybrid same seed. **AC:** human fallback, disabled robots free reservations per ADR, no negative cash or duplicate work; one viable run per strategy, balance disparities logged. If max count not performant later, measure and decide with owner, don't silently reduce limit.

**Gate LD-G:** AI and robots meaningful but optional; no free infinite income, no compulsory human replacement. Same production, economy, save and office system used across every strategy. Full feature freeze candidate after balance check.

## 10. LD-H — финальная полировка, QA и релиз

- [ ] **LD082 — Complete content and event spatial hooks (T126–T129; dep: LD081).** 40 events and all allowed choices, late tutorial context, IP cover/poster, UI labels. **AC:** every event mapping implemented/tested, no placeholder effects, all new text keys and legal assets included.
- [ ] **LD083 — Era visual identity and office life (T130–T132; dep: LD065, LD078, LD082).** Materials/monitors/lighting, meeting/coffee/celebrate, music transitions and sound caps. **AC:** four distinct real screenshots, no extra scene per era, motion settings honored, no loop on reload, compare render cost before/after.
- [ ] **LD084 — Difficulty, legacy and achievements (T133–T134; dep: LD061, LD082).** Relaxed/Standard, final summary with office history and portfolio, local achievement IDs, Steam adapter per parent task. **AC:** final result then Continue, relaxed no irreversible quit, unlocks idempotent and local fallback.
- [ ] **LD085 — Accessibility & translation audit (T135–T136; dep: LD082–LD084).** All UI keyboard, contrast, motion, controls, 720p/1080p/1440p/ultrawide; EN/UK/RU + only QA-approved extra locales. **AC:** complete keys/placeholders, glyph and long strings checks, critical actions not color-only, no clipping. Human language QA if unavailable blocked.
- [ ] **LD086 — Long deterministic regression (T137; dep: LD081–LD085).** 10+ seeds, minimum horizon 721+ weeks to include hybrid+48; run further until final/continue when necessary; LS01–18 headless subsets, state comparison 1×/4×, random placement, event expiry. **AC:** zero known duplicate ledger/IDs/assignment/negative cash, actual logs and seeds. 500-week run alone does not cover Hybrid.
- [ ] **LD087 — Performance Core/UI (T138; dep: LD086).** Profile grid rebuild/preview, route cache, per-tick allocations, state copies, UI updates, save size, long history. **AC:** measured baseline and improvement with named hardware; no whole-state serialization per pointer move, no full UI rebuild per frame; don't optimize unmeasured problems blindly.
- [ ] **LD088 — Performance 3D max occupancy (T139; dep: LD083, LD087).** LD-H1, 30+12 agents, 1×/4×, rotate/zoom/build overlay, long session, GPU/CPU profile. **AC:** target 60 FPS assessed with resolution/hardware/quality and actual percentiles; memory/object counts stable after repeated moves; quality fallback if needed.
- [ ] **LD089 — Save/relocation crash & recovery (T140; dep: LD026, LD064, LD081).** Corruption/backup, disk write failure, crash around relocation/repair/release, schema/data migration. **AC:** one committed state and ledger, old valid backup, explicit recovery notice, no silent reset; no UTC accrual after close.
- [ ] **LD090 — Windows standalone matrix (T141; dep: LD085, LD088–LD089).** Resolution/resize/alt-tab/pause/offline, multiple profiles, language changes, input remap, clean install. **AC:** LS15/18 and basic start/load/build/release across target resolutions; no known P0/P1; Deck unclaimed without tests.
- [ ] **LD091 — Full campaign human playtests and balance (T142–T143; dep: LD086–LD090).** Record time to first game, QA bottleneck, first move, office choice, AI policy uptake, full campaign length and failures. **AC:** 5+ external sessions or explicit blocker, viable all strategies, no idle-wait gate, fixes via approved CSV/ADR and revalidation.
- [ ] **LD092 — Asset/build/release candidate handoff (T144–T151; dep: LD091).** License provenance, unused assets cleanup, actual 4-office screenshots for store, demo/full build configs, reproducibility and rollback, release candidate smoke. **AC:** versioned RC build and evidence, known issues list, no debug or paid test assets, owner reviews current Steam release requirements separately. No publish/payment automation.
- [ ] **LD093 — Release approval and feedback loop (T152–T153; dep: LD092).** Handoff owner checklist, save compatibility, support instructions, triage office/QA/AI issues; actual Steam actions owner-authorized only. **AC:** release status verified only after owner action; post-launch hotfix procedure, no false claims of successful publication.

## 11. Test matrix: обязательная трассировка

| Сценарий LDD | Основные LD | Тип проверки |
|---|---|---|
| LS01 старт/контракт | LD016, LD027–034, LD053 | EditMode + standalone |
| LS02 rotation/entry | LD012–015, LD041 | EditMode + PlayMode |
| LS03 full reachability | LD014–015 | EditMode |
| LS04 QA bottleneck | LD025, LD028, LD032, LD049, LD063 | EditMode + PlayMode |
| LS05 in-use sell | LD019, LD043 | EditMode + PlayMode |
| LS06 effects | LD021–022, LD029, LD042 | EditMode + UI preview |
| LS07 release/reload | LD030, LD032, LD052, LD089 | EditMode + standalone |
| LS08/09 move/capacity | LD026, LD050, LD064, LD089 | EditMode + PlayMode |
| LS10 era | LD056, LD060 | EditMode + PlayMode |
| LS11 server inventory | LD071, LD079, LD080 | EditMode + PlayMode |
| LS12 outage/broken | LD073, LD076–081 | EditMode + PlayMode |
| LS13 AI fallback | LD074, LD077–079 | EditMode + PlayMode |
| LS14 path/reload | LD045, LD089 | PlayMode |
| LS15 keyboard/localization | LD051, LD085, LD090 | Manual/PlayMode |
| LS16 crisis | LD031, LD034, LD049, LD091 | EditMode + standalone |
| LS17 strategies | LD068, LD081, LD086, LD091 | Headless + human sessions |
| LS18 max office | LD081, LD088, LD090 | Profiler + standalone |

Tests должны уметь различать failed/blocked/not-run/pass. Сохранять логи под `Logs/` по существующим правилам проекта; не коммитить огромные generated logs без надобности. Нельзя считать отсутствие падения за проверку correctness: сравнивать snapshot, ledger, IDs, remaining WU, resource allocation, report. UI проверяет конкретный видимый результат, а не просто существование VisualElement.

## 12. Definition of Done по типу задачи

**Domain:** deterministic, pure Core; validates inputs, no mutation on reject; invariant tests, overflow/range; serialized state/registry version; no duplicate money/time; no unrelated redesign. **Data:** stable IDs, references, units, import idempotence, full locale columns, schema/manifest updated, no silent fallback. **Gameplay view:** snapshot-driven, correct mapping and cleanup, no mechanics from Animator/physics, FPS and settings unaffected. **UI:** visible controls and disabled reason, one primary action, localization, keyboard/focus, resize, no click-through, stale previews rejected, no raw key. **Release:** real standalone test evidence, no known P0/P1, owner approval before publishing.

Suggested progress entry (не заполнять без фактов):

```md
### LDxxx / Txxx — short title
- Status: Pending | In progress | Blocked | Done
- Changed: <files>
- Acceptance: <AC passed/failed/not-run>
- Tests: <actual command, exit code, log path>
- Manual: <resolution, profile, actual result>
- ADR/data changes: <decision or none>
- Remaining blockers: <what/why>
- Next eligible task: <LD-ID + T-ID>
```

## 13. Готовые запросы для Codex

### Первый запуск — LD001–LD002 (только аудит)

```text
Работаем над RD Corporation Steam. Прочитай Docs/01_GDD.md,
Docs/02_CODEX_ROADMAP.md, Docs/03_ASSETS.md, Docs/04_LEVEL_DESIGN.md,
Docs/05_CODEX_LEVEL_DESIGN_TASKS.md и Docs/GameData/README.md + CSV.
Если в репозитории имена уже переименованы, найди актуальные документы.
Сначала выполни LD001–LD002 как детализацию T001–T007, только аудит и docs.
Проверь git status, AGENTS.md, Unity version, packages, asmdef, Runtime,
сцены, UXML/USS, prefabs, save paths, RD-модули, тесты и запуск доступных проверок.
Сверь текущий проект с code dump, не считай старую реализацию Steam-ready.
Зафиксируй в ADR правила §12 LDD: entrance/rotation/decor, demo milestone/E08,
undo/relocation, resources/effects, календарь/legacy, AI billing/robot work.
Не изменяй Runtime, цены, CSV, старые сохранения или пользовательские изменения.
Отдельно перечисли решения, которые требуют моего подтверждения.
Обнови Docs/CurrentState.md и Docs/Progress.md, сохрани T/LD связи.
Выведи реальные результаты тестов/компиляции, blockers и следующий eligible task.
Остановись после аудита. Не коммить и не публикуй.
```

### Следующие задачи — один LD-ID

```text
Выполни только LDxxx из Docs/05_CODEX_LEVEL_DESIGN_TASKS.md в рамках
соответствующего Txxx из основного roadmap. Перед кодом проверь, выполнены ли
зависимости и нет ли уже эквивалентной реализации. Если да, доработай только
недостающую часть; если нет, зафиксируй blocker, не обходи его дублем системы.
Используй Docs/04_LEVEL_DESIGN.md и GameData как спецификацию; спорные решения
бери из утверждённых ADR, без самовольного изменения баланса.
Core pure C#, UI Toolkit/URP/RD packages как в проекте. Preview pure,
transactional commands, stable IDs, deterministic time, no offline accrual.
Добавь целевые EditMode/PlayMode tests для конкретных AC и negative cases.
Запусти доступные проверки, не выдумывай результаты. Если Unity недоступна,
запиши что проверено статически, что не запущено и точную команду/ручной сценарий.
Обнови Progress.md и соответствующие LD/T статусы. В конце: changed files,
AC results, tests/logs, ADR/data changes, blockers, next eligible LD-ID.
Не реализуй соседний milestone заранее, не коммить без разрешения.
```

### Отдельный запуск проверки gate

```text
Не добавляй новые механики. Проверь Gate LD-A/LD-B/... по списку из backlog и LDD.
Сверь фактически закрытые задачи с AC, запусти минимальные и regression tests,
запиши failed/not-run отдельно от pass. Проверь чистый save, deterministic
snapshot/ledger, required fixtures, локализацию и standalone там, где это нужно.
Сформируй список блокеров P0/P1/P2, точные пути к логам и рекомендации.
Не отмечай gate пройденным при непроверенных обязательных критериях.
```

## 14. Scope и ограничения этого backlog

93 LD-подзадачи — детализация T001–T153, не дополнительные 93 независимые features. Цель — не объём выполненных тикетов, а вертикальный срез с интересным loop. Сначала реальный гараж и проверенный релиз игры, только потом Loft/Studio/HQ и automation. Сохранить одну URP-сцену, один Core, одну экономику, один scheduler. Механики шума, office-service, оплаты compute, legacy и demo-цели имеют предложенные уточнения, требующие ADR. Планы проверены внешним Python по исходным CSV, но Unity scenes, prefabs, реальные сборки, лицензии и баланс в этом документе не проверялись. Никакая задача не помечена Done.
