# Tasks — RD Corporation

Единый реестр задач RD Corporation: основной roadmap T001–T153, его подзадачи LD001–LD093 и связанные задачи интерфейса UI001–UI115. Этот документ задаёт порядок, зависимости, статусы и критерии приёмки; подробные игровые и интерфейсные правила остаются в проектных спецификациях и данных ниже. LD/UI уточняют родительские T-задачи и не образуют параллельные наборы функций.

## Навигация и источники

- [GDD](01_GDD.md) — продуктовые и игровые правила, границы демо и технические решения.
- [Level Design](04_LEVEL_DESIGN.md) — пространственная, игровая и level-design спецификация для LD-задач.
- [UI/UX Design](06_UI_UX_DESIGN.md) и [ADR-002](ADR-002-steam-ui-contract.md) — спецификация экранов и контракт интерфейса для UI-задач.
- [ADR-001](ADR-001-steam-active-time-and-scope.md) — активное игровое время и границы продукта.
- [GameData manifest](../GameData/manifest.csv), [balance](../GameData/balance.csv), [offices](../GameData/offices.csv), [furniture](../GameData/furniture.csv), [events](../GameData/events.csv), [localization](../GameData/localization.csv) — источники игровых данных; перед реализацией проверять также связанные таблицы.
- [CurrentState](CurrentState.md) и [Regression Tests](04_REGRESSION_TESTS.md) — фактическое состояние и результаты проверок; UI-артефакты перечислены в соответствующих задачах.
- [UI assets](UIAssets.md) и [UI visibility](UIVisibility.md) — инвентарь UI-ресурсов и матрица доступности функций.

Статусы, зависимости и критерии задач ведутся только здесь. Спецификации задают дизайн и ограничения, а GameData — значения и игровой контент; при расхождении зафиксировать решение в ADR, не разрешать конфликт неявным изменением данных или кода.

## Правила исполнения

- Сначала сверить `AGENTS.md`, Git status, текущий код, GameData и фактические тесты. Одна задача за проход; не реализовывать следующие этапы заранее.
- LD/UI ID детализируют родительские T-ID. Если родитель уже реализован, проверить acceptance и делать только недостающую часть; не создавать параллельную симуляцию, UI, save или scheduler.
- Отмечать DONE только по репозиторию и реальным проверкам. Неизвестный статус — NOT VERIFIED, а не автоматически NOT STARTED; фиксировать BLOCKED/DEFERRED отдельно.
- Сохранять design decisions в [GDD](01_GDD.md)/ADR, фактическое состояние и проверки — в [CurrentState](CurrentState.md) и evidence. Этот файл владеет task-статусами и acceptance.
- Не коммитить/публиковать без разрешения; не менять Unity/packages, стабильные IDs, сохранения или правила без подтверждения.

<a id="core-roadmap"></a>

## Основной roadmap — T001–T153

Правила и продуктовый scope: [GDD](01_GDD.md); технические решения: [ADR-001](ADR-001-steam-active-time-and-scope.md) и [ADR-002](ADR-002-steam-ui-contract.md). Проверки и фактические статусы: [CurrentState](CurrentState.md) и [Regression Tests](04_REGRESSION_TESTS.md).

### Статусы T001–T028

| ID | Результат |
|---|---|
| T001 | DONE — baseline-аудит репозитория в [CurrentState](CurrentState.md); рабочие изменения сохранены. |
| T002 | PARTIAL — GDD 1.0 и [ADR-001](ADR-001-steam-active-time-and-scope.md) зафиксированы; архив исходного GDD v0.8 заблокирован, пока владелец не предоставит файл. |
| T003 | DONE — инвентаризация RD API в [RD module inventory](03_RD_MODULE_INVENTORY.md); DI-модуль отсутствует, используются project-owned composition roots. |
| T004 | DONE — Core/Runtime/Test asmdef и ацикличный граф проверены; Editor recompile прошёл, Player build не запускался. |
| T005 | DONE — SteamBuildProfile v1, отдельные Demo/Full namespace, save paths и settings prefixes. |
| T006 | DONE — regression baseline и EditMode 40/40; offline-прототипные инварианты не считаются Steam-контрактом. |
| T007 | DONE — Steam EntryPoint/Office scenes, edition profiles, slot handoff и PlayMode проверки. |
| T008 | DONE — deterministic SimulationClock/GameCalendar; EditMode 47/47. |
| T009 | DONE — SimulationControl, скорости и независимые pause reasons; EditMode 54/54. |
| T010 | DONE — fixed-step SimulationRunner и детерминированность разных frame deltas; EditMode 58/58. |
| T011 | DONE — порядок settlement и разделение release/income/expenses; фактические regressions записаны в GDD. |
| T012 | DONE — SeededRandom с отдельными сохранёнными потоками и прогнозами на копиях; EditMode 63/63. |
| T013 | DONE — employee instance IDs отделены от definition IDs, schema v6 migration/validation; tests прошли. |
| T014 | DONE — typed commands/results и transactional session; targeted EditMode прошли. |
| T015 | DONE — immutable query snapshots и revision notifications; EditMode/PlayMode прошли. |
| T016 | DONE — CompanySession lifetime cancellation/disposal и save/reopen regressions; EditMode 30/30. |
| T017 | DONE — seeded forecast на независимых копиях; EditMode 2/2. |
| T018 | DONE — revisioned atomic save, backup и stale-write rejection; EditMode 30/30. |
| T019 | DONE — три изолированных campaign slots, metadata/recovery/delete confirmation; EditMode 6/6, PlayMode 1/1. |
| T020 | DONE — active-time weekly autosave, retry/status/flush и profile separation; focused tests прошли. |
| T021 | DONE — save schema migrations 1–5, backup recovery и newer-schema rejection; tests 26/26. |
| T022 | DONE — headless SimulationHarness и deterministic baseline 10 seeds × 48 weeks; EditMode 93/93. |
| T023 | DONE — FinanceState/System, checked arithmetic, transactional ledger, schema v7; EditMode 99/99. |
| T024 | DONE — стартовый бюджет/settlement/debt и schema v8 migration; EditMode 102/102. |
| T025 | DONE — CanSpend/receipts/debt repayment/refunds и финансовые regressions; EditMode 105/105. |
| T026 | DONE — 4/12-week finance forecast с assumption limits; EditMode 109/109. |
| T027 | DONE — rescue/restructuring/cooldown and crisis recovery; EditMode 113/113, targeted PlayMode 1/1; full PlayMode not run. |
| T028 | DONE — CSV ContentDefinitions importer/registry and validators; counts match manifest, EditMode 120/120. |

Evidence, exact commands and limitations for T001–T028 remain in [GDD §17](01_GDD.md#17-технический-переход), [CurrentState](CurrentState.md), and [Regression Tests](04_REGRESSION_TESTS.md); the DONE labels above do not replace those reports.

### Открытые и требующие актуальной проверки

- [ ] **T029 — Balance configuration.** Time, prices, work, sales, expenses and traits; move tuning from code only in affected systems. AC: values adjustable through content; tests independent from Unity.
- [ ] **T030 — Editor content validation.** References, ranges and localization keys. AC: build preflight reports invalid stable ID precisely.
- [ ] **T031 — Parametric OfficeGrid.** Layout definition, entrance, dimensions and rotation; retain validated 9×6 layout.
- [ ] **T032 — Furniture definitions.** Footprint, approach, category, capacity, price, prefab ID and unlock; remove price switches; demo catalog covers 10 objects.
- [ ] **T033 — Build/move/sell.** Preview, reachability, validation, transactional placement, 50% sale refund and undo as a separate command.
- [ ] **T034 — Furniture effects.** Adjacency, comfort, noise, QA slots and 25% cap; preview matches committed result and bonuses do not stack twice.
- [ ] **T035 — Office progression/inventory.** Transactional relocation; retain IDs, characters, projects and property on cancel/error.
- [ ] **T036 — Employee instances/candidates.** Name, avatar ID, role, skill and salary; duplicate archetypes remain distinct in save/load.
- [ ] **T037 — Hire/fire/assignment.** Fee, desk, compensation and work release; reject double hire and invalid desks.
- [ ] **T038 — Demo roles.** Generalist/Programmer/Designer/QA; role affects work, generalist supports early game without mandatory artist.
- [ ] **T039 — Training/experience.** Training occupies worker, prevents double work and grows skill to cap.
- [ ] **T040 — Traits/mentorship.** Six demo traits, visible effects and mentor capacity cost.
- [ ] **T041 — Motivation/fatigue/rest/crunch.** Bounded 0–100, recovery and temporary crunch with cost; no permanent buff.
- [ ] **T042 — Shared work scheduler.** Priority, eligibility, resources and stable order; preserve work on reassignment.
- [ ] **T043 — Teams/assignment policy.** Start with one team, later up to three; manual pin or auto pool, no duplicate assignments.
- [ ] **T044 — Office query model.** Idle/busy/training/rest, blockers and work-rate breakdown; UI receives localized reason/action target.
- [ ] **T045 — Projects/products/contracts.** Independent states and IDs/lifecycles; released product linked to project, duplicate release rejected.
- [ ] **T046 — Prototype contracts.** Offer/accept/advance/deadline/finish/cancel; five demo templates, one-time payments and 20% overdue remainder penalty.
- [ ] **T047 — Game design recipe.** Title/genre/topic/platform/size/audience/priorities/price; validate ranges/costs and separate draft from active project.
- [ ] **T048 — Project forecast.** Cost, work, ETA, blockers and quality range; preview never spends cash.
- [ ] **T049 — Start production.** Freeze recipe/budget and create work packages; repeated start does not charge, cancel releases assignments.
- [ ] **T050 — Production lifecycle.** Concept→Production→QA→Ready→Released; parallel art/programming join, no automatic release at Ready.
- [ ] **T051 — Quality/bugs.** Design/Tech/Art/Stability and fixed-seed evaluation; breakdown shown, reload stable, poor QA affects stability.
- [ ] **T052 — Rework/scope/rush.** Change specific work packages; confirmation previews consequences.
- [ ] **T053 — Release transaction.** Immutable release data, review, metrics, ledger and unlocks exactly once.
- [ ] **T054 — Weekly sales.** Demand, age, price, quality, fees and refunds; fixtures and no duplicate settlement after reload/4×.
- [ ] **T055 — Sales/history/fans.** Chart, fan growth, reputation and bounded history reconcile with ledger.
- [ ] **T056 — Bugs/support/patch.** Patch reduces backlog, is not a new game, and does not repeat first payment.
- [ ] **T057 — Technology system.** Module definitions/research/unlock; six demo technologies and paid work.
- [ ] **T058 — EngineVersion/pins.** Old product unchanged by update; 10–40% reuse only for eligible packages.
- [ ] **T059 — Debt/rush/refactor/migration.** Preserve old version and require QA for migration; support forecast explains impact.
- [ ] **T060 — Headless vertical slice.** Contract→first game→sales→patch→second game; fresh save/no cheats, three seeds and 1×/4× equality.
- [ ] **T061 — Art test room.** Kenney/Quaternius licensing, palette/scale/pivot; one approved 1080p direction before bulk import.
- [ ] **T062 — Scene builder/grid mapping.** Reusable coordinate conversion; view does not write state.
- [ ] **T063 — Furniture prefab catalog.** Ten demo objects, pooled previews, references and footprint/collider alignment.
- [ ] **T064 — Camera controls.** Pan/zoom/rotate/reset/bounds; UI captures input; test 720p and ultrawide.
- [ ] **T065 — Build interaction.** Grid highlight/ghost/rotate/confirm/cancel/blocker tooltip; no manual coordinate entry.
- [ ] **T066 — Character presentation.** Rig/walk/sit/idle/work; animation delay does not affect simulation tick.
- [ ] **T067 — Staff markers.** Selection/inspector/focus/blockers; do not obscure critical UI.
- [ ] **T068 — Bootstrap decomposition.** Separate composition root, session controller, navigation and presenters; dispose subscriptions.
- [ ] **T069 — UI Toolkit design system.** Shared tokens/components/focus and consistent theme.
- [ ] **T070 — HUD/speed/pause.** Cash/date/era/status from revisions; pause works from every screen.
- [ ] **T071 — Contract/active project UI.** Accept/cancel/priority/assignment/deadline/blocker links, no dead buttons.
- [ ] **T072 — Game wizard.** Draft preservation, forecast, localized errors, keyboard focus and confirm/cancel.
- [ ] **T073 — Production screen.** Progress/staff/QA/rework/rush/release, real reasons/consequences, no direct Core calls.
- [ ] **T074 — Games/release review.** Review, sales chart, patch actions and state-matching cards.
- [ ] **T075 — Team UI.** Candidates/roles/train/assign/fire/rest; affordability and capacity visible before command.
- [ ] **T076 — Build UI.** Catalog/tabs/move/sell/inventory/relocation, keyboard and undo.
- [ ] **T077 — Tech UI.** Modules/engine/research/version/debt/pins without dev console.
- [ ] **T078 — Finance UI.** Ledger/monthly net/runway/debt/receipts/spending; reconcile and explain negative trend.
- [ ] **T079 — Main/pause/load/exit.** Slot-safe Continue/Reset and save/shutdown warning.
- [ ] **T080 — Settings.** Video/UI scale/audio/motion/controls, separate persistence and display rollback.
- [ ] **T081 — Demo localization.** EN/UK/RU keys/placeholders/Cyrillic and no clipping at 720p.
- [ ] **T082 — Audio.** Music/SFX/ambience and release/QA/build sounds; mute persists, no repeated release sound after load.
- [ ] **T083 — Tutorial.** State-driven, skip/replay, nonblocking and accepts alternative legal actions.
- [ ] **T084 — Market trends.** Seeded trends/demand/bounded movement; four genres, forecast/history and no reload reroll.
- [ ] **T085 — Competitors.** Three abstract competitors, announcements/releases/saturation; no office simulation.
- [ ] **T086 — Events.** Conditions/cooldown/expiry/default/choice, two independent decisions, resolve once and save/load.
- [ ] **T087 — News/inbox.** Separate information and decisions, action links/history; news does not block.
- [ ] **T088 — Demo events.** E01–E08 content/localization/choice effects; test seeds and missing target; reconcile actual CSV event IDs before marking done.
- [ ] **T089 — Demo milestones.** Two releases or release+patch, office upgrade and era teaser; alternate order works.
- [ ] **T090 — Demo config.** Content allowlist/cap/separate AppID/save; Full-only unlocks unavailable without scattered flags.
- [ ] **T091 — Tutorial/balance playtest.** Five external testers target; record timing/comprehension/blockers; if unavailable, BLOCKED.
- [ ] **T092 — Standalone QA.** Clean install, alt-tab, exit/crash/backup, locales and resolutions; no known P0/P1.
- [ ] **T093 — Steamworks owner setup.** App/page/assets only by owner; no payment/publication without explicit action.
- [ ] **T094 — Demo depot/page.** Correct AppID/profile, wishlist action, offline local launch.
- [ ] **T095 — Demo release candidate.** Reviewed package, evidence and owner approval; no automatic publication.
- [ ] **T096 — Era calendar.** Four eras/transitions and coefficients independent of player milestones.
- [ ] **T097 — Era goals/legacy.** Soft progression and final score; sandbox continues after final.
- [ ] **T098 — Platforms.** Four distinct platforms, demand/fees/license/tech and locked previews.
- [ ] **T099 — Genre/topic/audience catalog.** 10/16/3 compatibility values, no guaranteed winner.
- [ ] **T100 — Project sizes/roles.** Small/Medium/Large work/cost scaling and an art/outsourcing alternative.
- [ ] **T101 — Marketing.** Budget/effects/diminishing returns; bounded awareness, no guaranteed sales.
- [ ] **T102 — Publishers.** Advance/share/deadline/platform terms and explicit termination.
- [ ] **T103 — IP/franchise.** Sequel/fan inheritance capped, fatigue and no duplicate sales.
- [ ] **T104 — DLC lifecycle.** At most two meaningful DLC, separate work/release/sales.
- [ ] **T105 — Ports.** Platform product relation, QA/license and separated platform sales.
- [ ] **T106 — Product archive/support.** Bounded support/history for long-run saves.
- [ ] **T107 — Expanded workforce.** Eight roles/twelve traits, skill progression and mentor tests.
- [ ] **T108 — Teams/automation.** Three teams, producer policy/support reserve and staffing preview.
- [ ] **T109 — Offices/relocation.** Four layouts, rent/upgrades/inventory/UI, retained IDs and required capacity.
- [ ] **T110 — Full furniture.** 24 catalog entries with prefab/icon/functional capacity validation.
- [ ] **T111 — Technology full catalog.** 16 modules, research/platform compatibility and bounded engine licensing.
- [ ] **T112 — Competitors.** Eight templates, era behavior and release diversity.
- [ ] **T113 — Contracts.** Fifteen templates including outsourcing/engine license; validation and rescue restrictions.
- [ ] **T114 — Per-project AI policy.** Human-only/assisted/automated eligibility, human creative work preserved.
- [ ] **T115 — Compute.** Cloud/local capacity and recurring cost without network calls or infinite power.
- [ ] **T116 — AI productivity/review.** Saved work, review/debt/bug consequences and cost breakdown; capped benefits.
- [ ] **T117 — AI trust/disclosure.** Audience-specific bounded modifiers; human-only remains viable.
- [ ] **T118 — AI events.** E18–E23 choices/expiry/effects; no mandatory adoption, idempotent resolution.
- [ ] **T119 — Robots.** Three archetypes, buy/sell/capacity/condition and upkeep ledger.
- [ ] **T120 — Charging/maintenance.** Capacity, repair and resource shortages; broken/starved bots stop, humans can substitute.
- [ ] **T121 — Heterogeneous scheduler.** Human/robot eligibility and no duplicate assignment; actual productivity.
- [ ] **T122 — Robot presentation.** One rig/three role variants; view never drives simulation.
- [ ] **T123 — Automation UI.** Policies/cost/capacity/productivity/maintenance and clear idle reasons.
- [ ] **T124 — Robot events.** E24–E28 and recovery after outage; no unavoidable bankruptcy from one event.
- [ ] **T125 — Strategy viability.** Same seeded market for human/tech/hybrid; record and resolve balance disparities.
- [ ] **T126 — Full events.** E09–E17, E29–E30 and ten extras; localized conditions/defaults/effects/tests, no placeholders.
- [ ] **T127 — Tutorials/context help.** Era/tech/AI/robots/migration/finance; skip/replay safe.
- [ ] **T128 — Full management UI.** Marketing/publisher/IP/DLC/port/platform details; all actions reachable.
- [ ] **T129 — News/feedback/content art.** EN/UK/RU text and fictional assets with provenance.
- [ ] **T130 — Era visuals.** Four cohesive office variants, no scene per era.
- [ ] **T131 — Office life/accessibility.** Meetings/coffee/idle/celebration/reduced motion with stable routes.
- [ ] **T132 — Music/SFX.** Three-four loops/transitions, balanced levels and license records.
- [ ] **T133 — Difficulty/legacy.** Relaxed/Standard, win/continue/legacy recap; no irreversible departures in Relaxed.
- [ ] **T134 — Achievements.** Fifteen stable milestones, idempotent offline unlock and optional Steam adapter.
- [ ] **T135 — Accessibility.** Keyboard/contrast/motion/UI scale/tooltips; no essential color-only information.
- [ ] **T136 — Full localization QA.** All keys/placeholders reviewed by human before store; no clipping.
- [ ] **T137 — Deterministic stress suite.** Ten seeds, 500+ weeks; ledger/IDs/cash/scheduler invariants.
- [ ] **T138 — Core/UI/save profiling.** Record baseline and measured results; optimize demonstrated hot paths.
- [ ] **T139 — Render profiling.** 30 humans + 12 robots and named hardware; no blanket FPS claim.
- [ ] **T140 — Save fuzz/crash.** Backups, migrations, disk/permission failures; visible recovery, no silent reset.
- [ ] **T141 — Windows matrix.** Resolutions/ultrawide/alt-tab/resize/keyboard/fullscreen/offline; Deck only if tested.
- [ ] **T142 — Long-session balance.** Three strategies, no infinite-money exploit and viable recovery.
- [ ] **T143 — External campaign playtest.** Five sessions target; record repetitions/bottlenecks/fixes, or BLOCKED.
- [ ] **T144 — Asset/build audit.** Licenses, credits, used content and third-party notices.
- [ ] **T145 — Steam integration.** Owner-provided AppID/overlay/achievements; Cloud only after save tests, offline fallback.
- [ ] **T146 — Store materials.** Actual-game screenshots/trailer/localized description, owner approval.
- [ ] **T147 — Steam/legal/AI audit.** Accurate content survey, privacy, ratings and disclosures; owner handles declarations.
- [ ] **T148 — Reproducible build pipeline.** Versioned Demo/Full Windows builds, logs/symbols and clean checkout procedure.
- [ ] **T149 — Store review setup.** Current Steam requirements/pricing/depot, owner verifies; no auto-spend/publish.
- [ ] **T150 — Release candidate regression.** Clean install/upgrade/settings/credits/exit, no debug, P0/P1 closed.
- [ ] **T151 — Release freeze.** 1.0.0, changelog, backup and tested non-destructive rollback.
- [ ] **T152 — Owner-approved release.** Checklist/smoke test/support contact; publish only via owner action.
- [ ] **T153 — Post-release triage.** 1.0.1 crash/save priorities, hotfix/migration regression/notes procedure; actual patches are separate tasks.

### Основные gates

G0 after T007: project builds and design/architecture fixed. G1 after T060: headless core loop and meaningful economy. G2 after T083: playable slice/UI/tutorial. G3 after T095: publishable demo and owner scope decision. G4 after T125: full feature complete and strategies viable. G5 after T136: content complete/feature freeze. G6 after T152: reviewed 1.0 release with no known release blockers. Gates do not pass on compilation alone.

<a id="level-design"></a>

## Level Design — LD001–LD093

All LD IDs detail parent T tasks and are not an independent set of features. The inherited LD backlog marked its items unstarted/unverified, so no LD item is marked DONE here. Follow the parent gate; use [Level Design](04_LEVEL_DESIGN.md), the relevant [GameData tables](../GameData/manifest.csv), and the [regression scenarios](04_REGRESSION_TESTS.md) as design/data/verification references. Preserve existing save IDs, scenes and user changes.

| Gate | Parent tasks | LD range | Required result |
|---|---|---|---|
| LD-A | T001–T030 | LD001–010 | audit, approved rules/fixtures, active sim/save |
| LD-B | T031–T044 | LD011–026 | headless office, resources, workforce and work |
| LD-C | T045–T060 | LD027–034 | production/contract/QA/release/patch loop |
| LD-D | T061–T083 | LD035–053 | office art/build/relocation/UI/tutorial |
| LD-E | T084–T095 | LD054–059 | playable demo and release gate |
| LD-F | T096–T113 | LD060–068 | eras, offices, portfolio and teams |
| LD-G | T114–T125 | LD069–081 | optional AI/robots and strategy balance |
| LD-H | T126–T153 | LD082–093 | content, performance, regression and release |

### LD-A — аудит и фиксация правил

- [ ] **LD001 (T001–T002).** Audit repo/Unity/packages/scenes/UXML/USS/RD modules/saves/tests against the dump. AC: CurrentState table of implemented/partial/missing and actual checks; no Runtime edits.
- [ ] **LD002 (T003–T007).** Approve LDD/ADR, source precedence, grid origin, demo, capacity, timing, billing, undo, effects and AI questions. AC: decisions or explicit blockers; no silent CSV changes.
- [ ] **LD003 (T008–T022).** Separate Steam profile/active-time calendar from legacy UTC path. AC: 1×/4×/pause/closed/reload checks; old save untouched.
- [ ] **LD004 (T028).** Typed import of office/furniture/effects/starting/work/balance definitions with stable IDs and diagnostics. AC: fixture import, no hardcoded price/size fallback, bad columns/enums identify source row.
- [ ] **LD005 (T029–T030).** Validate ranges/references/layouts/initial desks/era/demo/localization. AC: catalog counts match current CSV; negative duplicate/bad-reference tests; idempotent import.
- [ ] **LD006 (T030).** Add LD-G0/G1/L1/S1/H1 fixtures without treating them as runtime layouts. AC: only approved starting layout enters a new save.
- [ ] **LD007 (T030–T031).** Define placement result/error/revision/stale-preview API. AC: invalid results never become valid through unknown errors.
- [ ] **LD008 (T030–T031).** Define serializable office state, stable IDs, paidPrice, assignments, nextId and revision. AC: no Unity references in save; reload retains IDs.
- [ ] **LD009 (T030).** Resolve contradictions in demo milestone/event set/tutorial/office rules via ADR. AC: explicit chosen semantics; no fabricated competitor event.
- [ ] **LD010 (T030).** Seeded headless state builder/snapshot comparison/import smoke test. AC: documented runnable command/baseline or explicit blocked gate.

### LD-B — grid, construction, people and resources

- [ ] **LD011 (T031).** Parametric grid from OfficeDefinition; remove annex hardcoding from Steam path. AC: all four sizes/entrances and invalid bounds tested; legacy path remains separate.
- [ ] **LD012 (T031–T032).** Footprint anchor, dimensions and four rotations/approach cells. AC: rectangular fixtures and invalid rotation/edge tests.
- [ ] **LD013 (T031–T032).** Separate reserved footprint from walk-blocked cells; entry protected. AC: decor remains traversable but cannot overlap another placement.
- [ ] **LD014 (T031).** Stable four-neighbor BFS/pathfinding with revision cache. AC: no diagonals/corner cuts; reachable layouts pass, partition fails deterministically.
- [ ] **LD015 (T033).** Validate full future layout, unlock/cost/capacity/power and stable rejection reasons. AC: each invalid placement rejects without mutation.
- [ ] **LD016 (T033,T036).** Create starting layout/employees from data and charge initial assets once. AC: expected cash/staff/desks/QA/entry verified from current config.
- [ ] **LD017 (T032,T034).** Query desks/QA/training/support/power/compute/charge from placed definitions. AC: inventory grants no capacity; each placement changes only its own resource.
- [ ] **LD018 (T033).** Pure build preview and revision-checked transactional commit. AC: duplicate/stale/insufficient-cash commands cannot double-charge.
- [ ] **LD019 (T033).** Move/store/place/sell with preserved identity/paidPrice, locks and refunds. AC: no duplicate placement/sale; assignments/work survive.
- [ ] **LD020 (T033).** Scoped undo only before subsequent command/tick; compensating ledger operation. AC: stale undo rejects, IDs never reused, sell not silently reversible.
- [ ] **LD021 (T034).** Compute effect distance/recipient from accessible approaches. AC: barriers change adjacency and one recipient gets a bonus once.
- [ ] **LD022 (T034).** Implement approved adjacency/synergy/comfort/quiet/noise/rest fixed-point effects and caps. AC: preview equals commit; unresolved coefficients remain blocked, not guessed.
- [ ] **LD023 (T036–T038).** Employee instances, candidates, hire/fire, roles/skills/desks and capacity. AC: unique instances, fee/payroll correct, no double-booked desk.
- [ ] **LD024 (T039–T041).** Training/rest/traits/mentor/crunch. AC: no simultaneous training/work, capped growth and persisted duration; no permanent crunch.
- [ ] **LD025 (T042–T043).** One scheduler for work, QA/training/support reservations, pin/priority and fallback. AC: reassignment preserves work; one worker cannot do two jobs.
- [ ] **LD026 (T035,T044).** Pure relocation draft/query, blocker/action targets and atomic commit. AC: cancel preserves snapshot; save failure safe; invalid smaller office rejected.

### LD-C — production loop

- [ ] **LD027 (T045–T049).** Connect contract/project work packages to resources and stages. AC: prototype/Tiny costs and work split match approved definitions.
- [ ] **LD028 (T049–T050).** Schedule Concept→Production→QA→Ready with parallel art/programming and explicit release. AC: QA before both packages complete is blocked with reason.
- [ ] **LD029 (T048,T051–T052).** Pure forecast using snapshot/skill/effects/queue and blockers. AC: no completion beyond horizon or mutation of state/RNG.
- [ ] **LD030 (T051–T053).** Seeded quality/review and release transaction. AC: reload-stable unique release, explicit confirmation and no sales before boundary.
- [ ] **LD031 (T045–T060).** Verify contract cash, monthly expenses, debt and runway. AC: example ledger reconciles under stated terms; furniture not charged twice.
- [ ] **LD032 (T054–T056).** Sales, support and patch share scheduler/QA. AC: patch competes with new work and reload cannot duplicate settlement.
- [ ] **LD033 (T057–T059).** Research/modules/pinned versions/migration jobs use shared scheduler. AC: old products unchanged until approved migration/QA.
- [ ] **LD034 (T060).** Headless end-to-end loop and crisis/alternate seed tests. AC: fresh save can release, patch/recover and match 1×/4× at equal commands.

### LD-D — office visuals, camera, UI and tutorial

- [ ] **LD035 (T061).** Licensed art test and scale/rig approval. AC: real 1080p screenshot and owner approval before bulk import.
- [ ] **LD036 (T062).** Grid/world mapping, picking and rotations with nonzero origin. AC: round-trip corners without clamping outside cells.
- [ ] **LD037 (T062).** Snapshot-driven office scene builder for floor/walls/entry. AC: repeated render has no duplicates and never mutates state.
- [ ] **LD038 (T063).** Prefab/icon registry, anchors/colliders/pivots. AC: ten demo IDs validated and preview collider does not block selection.
- [ ] **LD039 (T063).** Map instance IDs to furniture views/pool; update from snapshots. AC: build/move/store/sell renders once; view failure can retry.
- [ ] **LD040 (T064).** Orthographic camera pan/zoom/yaw/reset/bounds and input. AC: all rotations/sizes and resolutions; no UI click-through.
- [ ] **LD041 (T065).** Build ghost/cell/rotation/reason/confirm/cancel interaction. AC: hover has no command; invalid click costs nothing; Esc cancels first.
- [ ] **LD042 (T076).** Catalog and preview deltas from real definitions. AC: every demo item reachable and preview matches commit.
- [ ] **LD043 (T076).** Move/store/sell/undo UI with locks, capacity warning and selection. AC: exact IDs/cash and no duplicate subscriptions.
- [ ] **LD044 (T066).** Character rig/role animation adapter, view-only. AC: missing animation fallback and no simulation change if Animator disabled.
- [ ] **LD045 (T066).** Cached grid routes/waypoints/replan and queue visuals. AC: agents never cross blockers; headless and view results match.
- [ ] **LD046 (T067).** Staff/resource markers, selection/inspector/offscreen behavior. AC: correct IDs, no HUD overlap, bounded max-agent display.
- [ ] **LD047 (T068–T069).** Split bootstrap/session/navigation/presenters and shared UI Toolkit tokens. AC: lifecycle subscriptions dispose on repeated enter/exit.
- [ ] **LD048 (T070,T075).** HUD/inspector with cash/date/workers/warnings/actions. AC: revision updates and blocker links route correctly.
- [ ] **LD049 (T071–T078).** Link project/games/tech/finance screens to real presenters/commands. AC: demo workflows available without console or raw enums.
- [ ] **LD050 (T076,T109).** Office selector/relocation draft and resource/capacity preview. AC: draft/cancel free; full purchase remains gated until T109.
- [ ] **LD051 (T069,T080–T081).** Overlay/accessibility/keyboard/focus/scale/localization. AC: 720p/long strings and no state change from overlays.
- [ ] **LD052 (T082).** Audio/visual feedback from committed actions with mute/reduced motion. AC: no repeated release sound after reload.
- [ ] **LD053 (T083).** State-driven tutorial/skip/replay/alternate paths. AC: fresh save can progress without forced bad release or softlock.

### LD-E — events and demo

- [ ] **LD054 (T084–T088).** Typed event target/effects/expiry/default/history and deep links. AC: missing target safe, resolution/reward once.
- [ ] **LD055 (T084–T090).** Demo event scenarios and CSV eligibility. AC: positive/negative conditions, no guaranteed E08 without a real rival.
- [ ] **LD056 (T089–T090,T094).** Era preview/demo cap/milestone/explicit wishlist. AC: no Full content after demo cap; no forced browser.
- [ ] **LD057 (T091–T095).** Measure first-session timing/clicks/idle/bottlenecks. AC: actual findings, five external testers target; otherwise BLOCKED.
- [ ] **LD058 (T091–T095).** Iterate on most common demo blocker and regress. AC: no known P0/P1 and no essential developer explanation.
- [ ] **LD059 (T095).** Demo standalone/build-content/save/license gate. AC: actual build evidence or explicit Unity blocker; owner approval before scope expansion.

### LD-F — eras and full office

- [ ] **LD060 (T096).** Calendar boundaries/unlocks/market transition once, preserving IDs/projects. AC: 1×/4× near-boundary and demo cap tests.
- [ ] **LD061 (T097).** Era soft goals/legacy summary and agreed profitability semantics. AC: human-only viable; calendar not locked to goals.
- [ ] **LD062 (T098–T106).** Larger projects/ports/marketing/publisher/IP/DLC share existing systems. AC: no second job simulation.
- [ ] **LD063 (T107–T108).** Expanded roles/traits/teams/producer policy. AC: deterministic assignment, no worker double-booking, creative roles retained.
- [ ] **LD064 (T109).** Four office definitions, prices/rent/rep/capacity/power and relocation. AC: all unlocks and cancel/save failure preserve state.
- [ ] **LD065 (T109–T110).** Four office geometries and camera variants through one scene builder. AC: no hardcoded bounds/orphan views.
- [ ] **LD066 (T110).** Full furniture prefabs/icons/effects/overlays. AC: validated registry and no phantom capacity/bonus.
- [ ] **LD067 (T111–T113).** Tech/licensing/competitors/contracts use shared scheduler and actual targets. AC: no duplicate revenue or forced subsidy.
- [ ] **LD068 (T113).** Seeded human-only strategy through week 337. AC: viable release and office without AI/robot requirement.

### LD-G — optional AI and robots

- [ ] **LD069 (T114).** ADR for AI eligibility/billing/compute/power/repair semantics. AC: explicit units/formulas and tests before implementation.
- [ ] **LD070 (T114).** Per-project policy and actual-use ledger/disclosure. AC: human-only no forced cost; creative tasks remain human.
- [ ] **LD071 (T115).** Local server identity/cost/capacity and inventory semantics. AC: no duplicate capacity or grants.
- [ ] **LD072 (T115).** Cloud capacity/trial/billing without real network. AC: exact preview/ledger, no unintended paid usage.
- [ ] **LD073 (T115–T120).** Nominal/effective power allocation and outages. AC: deterministic fallback without deleting installed items.
- [ ] **LD074 (T116–T117).** AI rate/review/bug/debt/trust effects from actual eligible work. AC: no double multipliers or AI QA without eligibility.
- [ ] **LD075 (T119).** Robot instances/buy/deactivate/sell/capacity/condition. AC: stable IDs, approved cap and deterministic ledger.
- [ ] **LD076 (T120).** Charge/maintenance/repair reservations and condition. AC: broken bots stop; cancel/reload safe; repair charged once.
- [ ] **LD077 (T121).** Human/robot heterogeneous scheduler with shared resources and fallback. AC: creative work not automated; no duplicate assignment.
- [ ] **LD078 (T122).** Robot prefab/role variants/charge/work animations as view-only. AC: model never drives simulation.
- [ ] **LD079 (T123).** Automation UI for policy/cost/capacity/maintenance/blockers. AC: keyboard/720p and real reasons.
- [ ] **LD080 (T118,T124).** AI/robot event effects and recovery. AC: idempotent, no forced adoption or unavoidable bankruptcy.
- [ ] **LD081 (T125).** Seeded human/tech/hybrid strategy and max-capacity/outage tests. AC: record disparities, do not claim all paths viable without runs.

### LD-H — polish, QA and release

- [ ] **LD082 (T126–T129).** Complete event/content/localization and fictional assets. AC: every effect/key/license validated.
- [ ] **LD083 (T130–T132).** Era visuals, office life, music and SFX. AC: four distinct real screenshots; reduced motion and reload verified.
- [ ] **LD084 (T133–T134).** Difficulty/legacy/achievement state. AC: final summary then continue; unlocks idempotent and offline-safe.
- [ ] **LD085 (T135–T136).** Full accessibility/localization audit across screens/resolutions. AC: no clipping/missing glyphs; unverified screen reader/Deck not claimed.
- [ ] **LD086 (T137).** Long deterministic regression, 10+ seeds and 721+ weeks for hybrid. AC: ledger/IDs/cash/assignment invariants with logs.
- [ ] **LD087 (T138).** Profile Core/UI/save costs and optimize only measured hotspots. AC: baseline, hardware and measured improvement.
- [ ] **LD088 (T139).** Profile 30 humans +12 robots, camera/build/overlays and long sessions. AC: actual CPU/GPU/frame-percentiles and stable memory.
- [ ] **LD089 (T140).** Save/relocation crash/recovery/disk failure. AC: old valid snapshot retained, visible recovery, no offline accrual.
- [ ] **LD090 (T141).** Windows standalone input/display/offline matrix. AC: real evidence and no unsupported Deck claims.
- [ ] **LD091 (T142–T143).** Full-campaign balance and external playtest. AC: five sessions target or BLOCKED; all strategies measured.
- [ ] **LD092 (T144–T151).** Asset/build/release candidate/license/rollback handoff. AC: reproducible RC, known issues and owner review.
- [ ] **LD093 (T152–T153).** Owner-authorized release and post-release triage. AC: no automatic publishing; crash/save reports include repro/tests.

**Level-design regression scenarios:** LS01 start/contract; LS02 rotation/entry; LS03 reachability; LS04 QA bottleneck; LS05 in-use sale; LS06 effects; LS07 release/reload; LS08–09 move/capacity; LS10 era; LS11 server; LS12 outage; LS13 AI fallback; LS14 paths/reload; LS15 keyboard/localization; LS16 crisis; LS17 strategy viability; LS18 maximum office. The source mapping is to the LD IDs above; use real snapshot/ledger/resource evidence, not absence of exceptions alone.

<a id="ui-ux"></a>

## UI/UX — UI001–UI115

UI-ID details the parent T/LD contracts and screen/component IDs in [UI/UX Design](06_UI_UX_DESIGN.md); route, focus and command ownership follow [ADR-002](ADR-002-steam-ui-contract.md). Use UI Toolkit, immutable snapshots and typed application commands; no second UI/session/localization framework, no gameplay rules in presenters, and no demo-only fake controls. DONE requires compile/tests and the applicable localization, keyboard/focus, resolution, stale-state and evidence checks. UI001–UI007 statuses below are carried from the 2026-12-10 progress snapshot; UI008 is verified in this pass, while UI009 onward remain open unless newly verified.

| Gate | UI range | Parent gate | Result |
|---|---|---|---|
| U0 | UI001–006 | T068/069, LD047 | audit, contract, visibility, visual spike and assets |
| U1 | UI007–035 | T067–070, LD040/046–048 | design system, shell, input and 3D interaction |
| U2 | UI036–073 | T071–083, LD049–053 | projects, release, team, build, menu and settings |
| U3 | UI074–081 | T084–095, LD054–059 | market/events and demo UX gate |
| U4 | UI082–098 | T096–125, LD060–081 | full management, AI and robots |
| U5 | UI099–106 | T126–136, LD082–090 | full content/accessibility/localization |
| U6 | UI107–115 | T137–153, LD091–093 | regression, release and handoff |

### Completed UI work confirmed by the 2026-12-10 status snapshot

- [x] **UI001 (T068; LD047) — Audit sources/resources.** Inventory OfficePreview, panels/order board/UI/markers/camera/UXML/USS/assets/routes/tests. DONE per [CurrentState UI001](CurrentState.md#ui001--повторный-аудит-2026-12-10); no production changes in audit.
- [x] **UI002 (T068–069; LD047) — UI contract.** ADR fixes route/focus/draft/pause ownership; remaining gameplay decisions are explicit.
- [x] **UI003 (T089–090; LD056) — Feature visibility.** [UIVisibility](UIVisibility.md) maps S01–S39 to edition/era/catalog/eligibility; selector integration remains in UI023/026/090.
- [x] **UI004 (T069; LD035/047) — Art-direction spike.** 720p/1080p legacy/fixture/modal evidence in `evidence/UI004/`; PlayMode snapshot 1/1 passed; reviewed contrast and typography.
- [x] **UI005 (T138; LD047) — Baseline profiling.** [Baseline evidence](evidence/UI005/Baseline.md) and raw CPU/GC/hierarchy files; hardware/build recorded; full EditMode+PlayMode 142 passed, 0 failed, 3 capture-only skipped. Editor results are not Player performance claims.
- [x] **UI006 (T061/069; LD035/038) — UI asset inventory.** [UIAssets](UIAssets.md): 26 owned glyphs, active bindings, CC0 licenses and fallbacks; missing role/genre/prefab bindings documented.
- [x] **UI007 (T069; LD047) — Theme tokens.** Shared `Tokens.uss`/`Base.uss`, semantic states and 1920×1080 reference; [review evidence](evidence/UI007/Review.md), contrast and four viewport PlayMode checks passed. PNG snapshots not saved.

### B — Design system and presentation infrastructure

- [x] **UI008 (T069; LD047) — Button/IconButton.** Shared secondary/primary/destructive/compact and icon-only action buttons; busy and eligibility gate submissions with reason tooltips, stable focus/name and one attach-safe click subscription. Rebinding/detach/reattach/dedup tests and 1280×720/1920×1080 visual evidence: [review evidence](evidence/UI008/Review.md).
- [ ] **UI009 (T069–070; LD048) — Tabs/KPI/chips.** Keyboard navigation, text+icon status, distinguish zero from unknown.
- [ ] **UI010 (T069,073; LD049) — Progress/timeline.** Actual stages/WU/deadlines; blocked is not 100%; resize-safe.
- [ ] **UI011 (T069; LD047) — Cards/lists/filters.** Stable IDs, virtualized bind/unbind, sort/filter/empty; recycled rows keep correct ID without duplicate handlers.
- [ ] **UI012 (T069,075; LD046–048) — Inspector/drawer.** Safe close/back, bounded width/scroll/focus restore; missing selection falls back.
- [ ] **UI013 (T069,081; LD051) — Tooltip/help.** Hover/focus and real binding hints; wraps and never intercepts clicks.
- [ ] **UI014 (T069; LD047) — Modal.** One interactive modal, focus trap/restore and safe destructive action; Esc/Enter do not trigger hidden actions.
- [ ] **UI015 (T069; LD048) — Toast/empty/error.** Bounded/deduped queue, retry and empty state; critical items not dropped, view expiry does not mutate game.
- [ ] **UI016 (T074,078; LD049) — Chart.** Bounded axes/labels/legend/table fallback; empty/negative/large datasets and locale formatting.
- [ ] **UI017 (T072,076,078; LD042/049) — Forecast/cost.** Revision-aware exact/range costs/assumptions; stale preview requires reconfirmation, no domain math in UI.
- [ ] **UI018 (T072; LD049) — Forms/wizard.** Draft/input validation/stepper; Back preserves input, no payment during navigation.
- [ ] **UI019 (T069,074,129; LD048–049) — Meter/evidence/cover.** Capacity/reserved, ledger row and deterministic fictional cover; unknown values handled.
- [ ] **UI020 (T069; LD047) — Component gallery.** Test-only sample of every component state/long strings; no release debug menu.
- [ ] **UI021 (T068; LD047) — Read-model adapter.** Immutable revision/selectors/localized reason keys; rendering cannot mutate; no per-card serialization.
- [ ] **UI022 (T068; LD047) — Command dispatcher.** Typed intent/eligibility/commit result/pending dedupe/errors; one commit on double click, failed command preserves state/draft.
- [ ] **UI023 (T068; LD047) — Router/context.** Route params/history/selection/scroll/deep links; deleted target safely falls back.
- [ ] **UI024 (T068; LD047) — Presenter lifecycle.** Split composition/presenters, bind/unbind/dispose; 100 open/close cycles leave no subscriptions.
- [ ] **UI025 (T081; LD051) — Localization adapter.** Reuse RD.Localization/GameData schema/placeholders/plurals/dates; EN/UK/RU, no raw keys or duplicate catalog.

### C — Shell, input and 3D interaction

- [ ] **UI026 (T070; LD048) — Office shell S05.** HUD/workspace/nav/inspector/drawer with route and feature gate; all demo tabs reachable and 720p reflows.
- [ ] **UI027 (T070; LD048) — HUD data/drill-down.** Cash/net/week/era/reputation/staff/warnings from snapshot; actual net differs from forecast.
- [ ] **UI028 (T070; LD040/048) — Speed/pause.** User speed and independent pause reasons; closing event does not remove user pause; deterministic tick equality.
- [ ] **UI029 (T064,068,080; LD040) — Input contexts.** Text/modal/workspace/build/scene ownership, capture on alt-tab; typing/clicking UI never triggers scene action.
- [ ] **UI030 (T069,080; LD051) — Adaptive layout.** Resolved-width breakpoints/DPI/focus transfer; 720p–ultrawide actions remain accessible.
- [ ] **UI031 (T064; LD040) — Camera controls.** Pan/zoom/yaw/reset and real key hints; picking correct after drawer/reflow, no Core mutation.
- [ ] **UI032 (T067; LD046) — World markers.** Agent/resource selection/deep links/offscreen aggregation; correct ID, no HUD overlap or input consumption when hidden.
- [ ] **UI033 (T067,075; LD048) — Office inspector.** Employee/furniture/job/blocker and focus camera; deleted selection clears safely.
- [ ] **UI034 (T070,073; LD048–049) — Blocker resolver/alerts.** Typed blocker→action route, priority/dedupe; distinguish NoQaSlot from QaBusy.
- [ ] **UI035 (T068–070; LD047–048) — Navigation/command smoke suite.** Keyboard/pointer/back/double-click/stale/pause transitions; view-only actions preserve invariant state.

### D — Projects, release and games

- [ ] **UI036 (T071; LD049) — Contracts S06.** Offer reward/advance/deadline/requirements/forecast and filters; stable IDs, expiry and empty state.
- [ ] **UI037 (T071; LD049) — Contract actions.** Accept/assign/cancel/rescue confirmations; ledger once, rejection retains screen.
- [ ] **UI038 (T071,073; LD049) — Active queue S07.** Working/waiting/ready/finished, WU/priority/QA links; sorting does not alter priority.
- [ ] **UI039 (T072; LD049) — Idea wizard.** Draft title/genre/topic/audience/history; validate without hidden fit reveal or payment.
- [ ] **UI040 (T072; LD049) — Scope/priorities.** Size/platform/price/priority from domain; locked reason and Back restore values.
- [ ] **UI041 (T072,077; LD049) — Wizard tech/team.** Version/reuse/compatibility/staffing; retain draft and gate unavailable features.
- [ ] **UI042 (T072; LD049) — Wizard review/create.** Upfront/monthly/ETA/range/risk and stale revision; one commit only after valid review.
- [ ] **UI043 (T073; LD049) — Production timeline S09.** Actual stages/WU/workers/rates/ETA/blockers at 1×/4×.
- [ ] **UI044 (T071,073; LD049) — Assignment/queue actions.** Assign workers/priority/QA; no double assignment, displacement/rejection explained.
- [ ] **UI045 (T073; LD049) — Rework/rush/release.** Eligibility, cost/bug/debt/quality consequences and cancel; release legal/unique.
- [ ] **UI046 (T074; LD049) — Release result S10.** Persisted review/metrics/actual-vs-forecast; reopen never rerolls or pays again.
- [ ] **UI047 (T074; LD049) — Games catalog S11.** Stable cards/search/sort/sales/net/support/archives; long lists performant.
- [ ] **UI048 (T074; LD049) — Product detail S12.** Saved reviews/score breakdown/tech pins/history; values match release state.
- [ ] **UI049 (T074; LD049) — Sales/support/patch.** Actual chart/table/backlog/patch/archive; no zero-padding before launch or fake command.
- [ ] **UI050 (T073–074; LD049) — First gameplay E2E.** Play F02–F05 with real commands, ledger reconciliation, release/sales/patch, 720p and locales.

### E — Team, build, tech and finance

- [ ] **UI051 (T075; LD048–049) — Team roster S14.** Role/team/skill/salary/assignment/fatigue; distinguish idle from blocked.
- [ ] **UI052 (T075; LD048) — Employee detail S15.** Traits/XP/job/desk/rate/focus; training and assignment links use actual state.
- [ ] **UI053 (T075; LD049) — Candidates S16.** Cost/salary/skill/trait/desk/payroll; no reroll, revalidate stale candidate.
- [ ] **UI054 (T075; LD049) — Training/personnel actions S17.** Train/assign/clear/rest/fire; confirmation/consequences and no double fee.
- [ ] **UI055 (T076; LD042) — Build catalog S18.** Categories/search/price/footprint/effects/locks from registry; all demo furniture reachable.
- [ ] **UI056 (T065,076; LD041–042) — Build ghost.** Cell/rotation/approach/route/reason/confirm/cancel; invalid click never spends cash.
- [ ] **UI057 (T076; LD043) — Furniture actions S19.** Move/store/sell/inventory/refund/undo; locks and cancel semantics exact.
- [ ] **UI058 (T076,109; LD050) — Office selector S20.** Definitions/draft/relocation preview; no payment until full feature T109.
- [ ] **UI059 (T077; LD049) — Research S21.** Groups/prerequisites/cost/WU/progress; unavailable tech has a blocker link.
- [ ] **UI060 (T077; LD049) — Engine/dependencies S22.** Versions/pins/debt/refactor/migration; no old product change before migration.
- [ ] **UI061 (T078; LD049) — Finance overview S26.** Actual net/debt/runway/receipts/categories; reconcile with ledger.
- [ ] **UI062 (T078; LD049) — Ledger/forecast S27.** Signed entries/filter/period totals/assumptions; stale forecast and archive handled.
- [ ] **UI063 (T075–078; LD049–051) — Office/team/finance tests.** F06–F09; real demo actions, no console or fake full office purchase.

### F — Menu, settings and onboarding

- [ ] **UI064 (T079; LD047) — Main menu S01.** Continue/New/Load/Settings/Credits/Exit and edition/version; no-slot Continue disabled safely.
- [ ] **UI065 (T079; LD047) — New company S02.** Name/difficulty/seed/start preview; one creation, invalid/save failure preserves prior slot.
- [ ] **UI066 (T079,140; LD047) — Load/recovery S03/S39.** Slot metadata, backup/error/retry/incompatibility; no silent reset or overwrite.
- [ ] **UI067 (T079; LD047) — Pause/exit S04.** Resume/save/load/settings/menu/exit; preserve pause reasons and warn on save failure.
- [ ] **UI068 (T080,082; LD051–052) — Settings/audio S34.** UI scale/language/motion/pause/audio, separately persisted; locale/mute do not mutate company.
- [ ] **UI069 (T080; LD051) — Graphics.** Resolution/fullscreen/quality apply/revert timeout; invalid mode rolls back.
- [ ] **UI070 (T080; LD040/051) — Keybindings.** Remap/conflicts/reset/hints; ambiguous bindings rejected.
- [ ] **UI071 (T083; LD053) — Tutorial S35.** CSV predicates/skip/replay/highlight; completed facts persist and no forced bad release.
- [ ] **UI072 (T082; LD052) — Audio/motion feedback.** Sounds for committed actions, mute and reduced motion; no repeat on reload.
- [ ] **UI073 (T079–083; LD051–053) — Menu/onboarding tests.** F01/F13/F14, slots/backup/keyboard/locales/resize/standalone evidence.

### G — Market, events and demo

- [ ] **UI074 (T084–085; LD049/054) — Market S23/S24.** Trend history/platform fees/license/competitors; opening UI never rerolls market.
- [ ] **UI075 (T087; LD054) — News inbox S28.** News/decisions/history/unread/deep links; mark-read does not resolve event.
- [ ] **UI076 (T086–088; LD054) — Event decision S29.** Cost/conditions/effects/default/expiry/history; resolve once and preserve pause.
- [ ] **UI077 (T109; LD064) — Office purchase S20.** Deferred until domain feature; draft/cancel free, save failure no charge.
- [ ] **UI078 (T089–090; LD056) — Era/demo end S30/S37.** Goals/milestone/cap/explicit wishlist; no feature after cap or forced browser.
- [ ] **UI079 (T081,091–095; LD051/057) — Demo localization QA.** Reachable-key extraction, pseudo-long strings, 720p/1080p; EN/RU/UK no missing/overflow.
- [ ] **UI080 (T091–095; LD057) — Demo playtest.** Measure F01–F06/F10/F15, five participants target; no claims without testers.
- [ ] **UI081 (T094–095; LD056–059) — Demo release UI gate.** Standalone smoke/content scope/screenshots/P0/P1; owner approval or BLOCKED.

### H — Full management screens

- [ ] **UI082 (T103–106,128; LD060–063) — IP/franchise S13.** Sequel/DLC/port draft and relations; no duplicate IP or early unlock.
- [ ] **UI083 (T101,128; LD060–063) — Marketing S25.** Product/cost/duration/reach range; bounded effects from Core.
- [ ] **UI084 (T102,128; LD060–063) — Publisher S25.** Terms/advance/share/deadline/requirements and actual ledger effects.
- [ ] **UI085 (T107–108; LD062–063) — Expanded workforce S17.** Eight roles/twelve traits/teams/producer/support; no double assignments.
- [ ] **UI086 (T109–110; LD064–065) — Full office catalog.** Four offices/24 items, unlocks and icon/definition validation.
- [ ] **UI087 (T111; LD066) — Full technology/licensing S21–22.** 16 modules/version/license/support; no revenue from view.
- [ ] **UI088 (T112–113; LD067–068) — Market/contracts.** Eight rivals/fifteen contracts/platform unlocks; no demo scope leak.
- [ ] **UI089 (T096–113; LD060–068) — Full management E2E.** F07/F08/F09, office/finance/team and full data; no duplicated parent feature.

### I — AI, compute and robots

- [ ] **UI090 (T114,123; LD069–070/078) — Automation navigation/gates.** Unlock reasons/routes; human-only remains accessible.
- [ ] **UI091 (T114,116–117,123; LD069–074) — AI policy S31.** Human/assisted/automated forecast, WU/review/bugs/debt/trust; actual Core values, no false gain.
- [ ] **UI092 (T115,123; LD071/078) — Compute S32.** Cloud/local capacity/usage/reserve/cost/outage; no real network or double charge.
- [ ] **UI093 (T116–117,123; LD072–074) — AI review queue.** Actual eligible work, compute blockers/disclosure; creative work remains human.
- [ ] **UI094 (T119,123; LD075/078) — Robot catalog S33.** Type/buy/upkeep/capacity/condition/disable; cap and cost checked.
- [ ] **UI095 (T120,123; LD076/078) — Charge/repair.** Dock/power/condition/current work/repair; unavailable bots not shown active.
- [ ] **UI096 (T121–123; LD077–079) — Hybrid assignments/markers.** Shared queue/eligibility/role; no duplicate assignment or marker flood.
- [ ] **UI097 (T118,124; LD074/080) — AI/robot events.** Real choices/effects/era news; human-only recovery and idempotency.
- [ ] **UI098 (T125; LD081) — Full automation E2E.** Human/tech/hybrid/max-capacity/outage; measured viability, no unsupported claim.

### J — Polish/content complete

- [ ] **UI099 (T126–127; LD082–083) — Full events/help.** Forty events and context help with keys/targets; every action has real effect.
- [ ] **UI100 (T129–130; LD084) — Covers/era art.** Fictional brands/4 era accents/fallback; real captures and provenance.
- [ ] **UI101 (T134; LD087) — Achievements S36.** Fifteen local milestones and optional Steam states; offline not falsely synced.
- [ ] **UI102 (T133; LD086) — Finale/sandbox S37.** Stored legacy summary then Continue; no repeat award.
- [ ] **UI103 (T144; LD088) — Credits/assets S38.** Contributor/license/build version; every shipped asset reviewed.
- [ ] **UI104 (T135; LD089) — Accessibility.** Keyboard/focus/contrast/motion/scale/chart fallback; unverified screen reader/Deck disclosed.
- [ ] **UI105 (T136; LD090) — Full localization.** Enabled locales/schema/tokens/glyphs and human review; no missing keys/clipping.
- [ ] **UI106 (T136; LD090) — Content-complete gate.** Feature/routes/icons/dead CTAs/screenshots; missing items BLOCKED, owner sign-off.

### K — Regression and release

- [ ] **UI107 (T137; LD091) — UI invariant/route tests.** Stale revision/dedupe/cost/no view mutation; logs and failure seeds.
- [ ] **UI108 (T138–139; LD091) — UI performance.** Typical/full occupancy, 4×, long lists and 100 open/close cycles; hardware/CPU/GC evidence.
- [ ] **UI109 (T140; LD091) — Persistence/transitions.** Disk/backup/old version/exit/stale async; old valid save retained.
- [ ] **UI110 (T141; LD091) — Windows display/input matrix.** Resolutions/DPI/focus/fullscreen/Steam offline; standalone evidence, no untested Deck claim.
- [ ] **UI111 (T142–143; LD091) — Human campaign UX.** Five external sessions target; unavailable testers BLOCKED.
- [ ] **UI112 (T145; LD092) — Steam UI integration.** Optional overlay/achievements/store links and offline fallback; owner-provided AppID only.
- [ ] **UI113 (T146; LD092) — Store capture.** Actual office/project/automation screenshots; no mock as gameplay, owner review.
- [ ] **UI114 (T148–150; LD092) — RC UI regression.** Clean build/install, demo/full, F01–F16/locales, no debug; P0/P1 closed.
- [ ] **UI115 (T151–153; LD093) — Handoff/triage.** Changelog/known issues/recovery/rollback; owner approval, no automatic deployment.

### UI execution requirements

Run the relevant checks when each UI task is implemented; capture real resolution/locale/build/version, logs and screenshots under the existing evidence convention. Report UI-ID, parent T/LD, status, changed files, AC results, command/exit code, evidence, remaining blockers and next eligible ID. The original progress snapshot recorded UI001–UI007 DONE; evidence links point to [CurrentState](CurrentState.md), [ADR-002](ADR-002-steam-ui-contract.md), [UIAssets](UIAssets.md), [UIVisibility](UIVisibility.md), and the referenced evidence files. UI008 is verified in [its review](evidence/UI008/Review.md); UI009–UI115 remain open.