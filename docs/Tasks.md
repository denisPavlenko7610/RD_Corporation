# Tasks — RD Corporation

Единый реестр задач RD Corporation: основной roadmap T001–T153, его подзадачи LD001–LD093 и связанные задачи интерфейса UI001–UI115. Этот документ задаёт порядок, зависимости, статусы и критерии приёмки; подробные игровые и интерфейсные правила остаются в проектных спецификациях и данных ниже. LD/UI уточняют родительские T-задачи и не образуют параллельные наборы функций.

## Навигация и источники

- [GDD](01_GDD.md) — продуктовые и игровые правила, границы демо и технические решения.
- [Level Design](04_LEVEL_DESIGN.md) — пространственная, игровая и level-design спецификация для LD-задач.
- [UI/UX Design](06_UI_UX_DESIGN.md) и [ADR-002](ADR-002-steam-ui-contract.md) — спецификация экранов и контракт интерфейса для UI-задач.
- [ADR-001](ADR-001-steam-active-time-and-scope.md) — активное игровое время и границы продукта.
- [ADR-003](ADR-003-studio-loop-and-rooms.md) — студия игр, комнаты и порядок разработки.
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
- Порядок задаёт раздел [Очередь](#queue); вне очереди — номер задачи. Это не разрешает пропускать зависимости или брать следующий этап заранее. За один проход выполнять одну задачу либо явно разрешённый небольшой batch; если родительская T-задача не завершена, сначала закрыть её.
- DONE подтверждается кодом/данными и фактически запущенными проверками, а не описанием намерения. Отдельно указывать `pass`, `failed`, `blocked` и `not run`; при недоступности Unity/лицензии фиксировать blocker и точный незапущенный сценарий.
- Реализовывать минимальный законченный вертикальный результат с целевыми тестами, не добавлять заглушки или несвязанные изменения, не дублировать существующие модули. Для игровых правил сохранять детерминизм, отказ команды без мутации, повторный вызов и reload там, где это применимо.
- В отчёте по задаче перечислять изменённые файлы, AC по каждому пункту, фактические команды/exit code/логи, ручные проверки и их конфигурацию, ADR/GameData изменения, риски и следующую допустимую задачу. Не выдумывать результаты.

<a id="queue"></a>

## Очередь (ADR-003)

Брать первую открытую задачу сверху. Связанные LD/UI-задачи выполняются вместе с родительской T-задачей.

0. **Стабилизация:** T157 → T158 → T159.
1. **Основной цикл игры (Core):** T045 → T047 → T048 → T049 → T050 → T051 → T052 → T053 → T054 → T055 → T056 → T046 → T060.
2. **Цикл на экране:** T068 → T069 (оба в объёме, нужном этим экранам) → T199 → T070 → T072 → T073 → T074. T070 включает дату и кнопки паузы/скоростей.
3. **Комнаты:** T154 → T155 → T156 → T200 → T201.
3а. **Глубина цикла в духе жанра:** T175 → T176 → T177 → T178 → T179 → T180 → T181 → T182.
4. **Развитие студии:** T057 → T058 → T059 → T084 → T085 → T101 → T102 → T103.
5. **Техдолг и качество** (брать между этапами, когда основной этап заблокирован): T160–T174, T183–T198, T202–T204.
6. **Остальные открытые задачи** — по номерам, включая частичные T034, T040, T041 и задачи T044, T061–T083, ещё не взятые выше.

**Отложено до играбельного и интересного цикла (после этапов 1–4):** переезды и крупные офисы (T109), ИИ и роботы (T114–T125), районы и главы прежнего прототипа. Мультиплеер, свои консоли и покупка конкурентов не входят в 1.0.

### Задачи комнат

- [ ] **T154 — Rooms core.** Room state (stable ID, type, rectangle), placement validation (bounds, overlap, minimum size, reachable door, furniture kept), revision-checked build/resize/remove commands and costs from GameData (new table). Room effects feed the existing work-rate calculation. AC: invalid commands mutate nothing; EditMode tests for overlap, blocked path, removal and determinism.
- [ ] **T155 — Rooms persistence.** Save schema migration with rooms; old saves load with no rooms. AC: reload keeps IDs, types, rectangles and effects; corrupted room data is rejected without silent reset.
- [ ] **T156 — Rooms view and build UI.** Drag-rectangle selection, type picker, low walls and door rendering, reason for invalid preview, remove/undo. Demo types: development, QA, rest. AC: PlayMode check of build/remove; 1280×720 and 1920×1080 snapshots EN/RU.

<a id="audit-tasks"></a>

### Задачи по аудиту 2026-12-22

Факты аудита: EditMode 207/207; PlayMode 25 passed, 4 skipped (снимки UI), 1 failed; SimulationHarness `BaselineMatched=false`; `compilationFailed=false`, 60 warnings в Console.

#### Стабилизация

- [ ] **T157 — Падающий PlayMode маркер.** `OfficeMarkersShowTheCurrentTaskAndOpenTheEmployeeCard` ждёт `Research`, получает `Available`. AC: найдена причина (код или тест), полный PlayMode без failed.
- [ ] **T158 — SimulationHarness baseline.** Хеши расходятся с baseline от 2026-12-10. AC: причина расхождения названа (схема или поведение), baseline перезаписан только после разбора diff, `--verify-baseline` проходит; README описывает текущий вывод.
- [ ] **T159 — Единый скрипт проверки.** `Tools/Verify.ps1`: компиляция, EditMode, PlayMode, harness. AC: ненулевой exit code при любой ошибке.

#### Архитектура и код

- [ ] **T160 — Убрать `partial` у CompanySimulation.** Выделить сервисы по областям (офис, операции, проекты, финансы). AC: нет `partial` в Core, тесты и baseline без изменения поведения.
- [ ] **T161 — Убрать `partial` у OfficePanels.** По классу на экран, общий контракт refresh. AC: нет `partial` в UI, PlayMode проходит.
- [ ] **T162 — Разделить CompanyOffice.** Расстановка, найм/обучение, миграция сохранений — отдельные типы. AC: поведение и сохранения неизменны.
- [ ] **T163 — Composition root на RD.DependencyInjection.** Модуль подключён, но не используется; делать вместе с T068. AC: сервисы Steam-сцен регистрируются в одном контейнере.
- [ ] **T164 — Ошибки в `async void`.** Обработчики Bootstrap (save, checkpoint, slot). AC: исключение логируется и показывается игроку, состояние не теряется; тест на отказ записи.
- [ ] **T165 — Заказы и районы из GameData.** `OrderCatalog` держит 19 определений в коде, при этом есть `contracts.csv`. Делать вместе с T046. AC: в коде нет наград/объёмов/сроков.
- [ ] **T166 — Баланс-константы из `balance.csv`.** `StartingCash`, `MonthlyRent`, `QaStandPrice`, `ExpansionPrice`, `SupportUnit`, цены 5–60, длина названия. AC: значения читаются из контента; смена CSV меняет поведение без правки кода.
- [ ] **T167 — Локализация определений из `localization.csv`.** Сверить, откуда UI берёт имена жанров/тем/мебели; сейчас есть отдельные txt-ресурсы. AC: один источник на ключ, тест на отсутствующие ключи EN/RU.

#### Проект и репозиторий

- [ ] **T168 — Мобильные остатки (нужно решение владельца).** `Assets/Plugins/Android|iOS` (Google Mobile Ads), legacy-путь Android и сетка 9×6, сцена `OfficePreview`. AC: решение записано в ADR; при удалении — сборка Windows и тесты проходят.
- [ ] **T169 — Неиспользуемые ассеты (нужно решение владельца).** Около 330 МБ без ссылок: Ultimate Characters ≈124 МБ, Music ≈97 МБ, Sci-Fi Essentials ≈86 МБ, Animated Robot ≈9 МБ и др. Учесть T082/T122/T132. AC: список согласован, удалено после подтверждения, лицензии оставшихся на месте.
- [ ] **T170 — Git LFS для бинарных ассетов (нужно решение владельца).** `.gitattributes` отсутствует, pack ≈265 МБ. AC: решение записано; правила для fbx/png/audio без переписывания истории без разрешения.
- [ ] **T171 — Настройки проекта.** `templateDefaultScene` указывает на удалённую `SampleScene`. AC: ссылка валидна.
- [ ] **T172 — Предупреждения Console.** 60 warnings (в т.ч. `.meta` в `Assets/Plugins/iOS`, `.gen.csproj` в UnityTemplates). AC: проектные устранены, внешние перечислены в CurrentState.
- [ ] **T173 — CurrentState заново.** Таблица аудита от 2026-12-15 устарела (Unity b1, числа тестов). AC: каждая строка перепроверена и датирована, историческое убрано.
- [ ] **T174 — Ревизия GDD/LDD/UI под ADR-003.** Убрать противоречия про соло-разработчика, районы и старые вкладки. AC: один набор разделов dock и один порядок этапов во всех документах.

#### Глубина игрового цикла (по образцу жанра, оригинальный контент)

- [ ] **T175 — Совместимость жанра и темы/аудитории.** Импорт `genre_topic_fit.csv`, `genre_audience_fit.csv`; влияет на оценку после T051. AC: все пары demo заданы, тест детерминизма.
- [ ] **T176 — Ползунки приоритетов по фазам.** Gameplay/technology/presentation по этапам разработки вместо одного набора. Сначала GDD и CSV. AC: сумма 100 на фазу, результат влияет на качество, сохраняется.
- [ ] **T177 — Очки над сотрудниками.** Во время разработки всплывают вклады (дизайн, код, арт, баги) из событий симуляции. AC: presentation не меняет Core; отключается в настройках.
- [ ] **T178 — Экран отзывов.** Несколько оценок с комментариями из `review_comments.csv` и `review_thresholds.csv`. AC: комментарии соответствуют метрикам релиза; повторное открытие показывает то же.
- [ ] **T179 — График продаж и итог проекта.** Продажи по неделям, доход, расходы, прибыль. AC: совпадает с ledger.
- [ ] **T180 — Открытия после отчёта.** Игрок узнаёт совместимости и приоритеты жанра только из своих релизов. AC: знания сохраняются и видны в мастере игры.
- [ ] **T181 — Названия-подсказки.** Импорт `game_title_suggestions.csv`, кнопка случайного названия. AC: название проходит валидацию, выбор seeded.
- [ ] **T182 — Новый док.** Игры, Команда, Стройка, «Новая игра», Техно, Рынок, Финансы вместо Orders/Team/Build/Platform/Operations/City; проекты в работе входят в «Игры» (UI Design §4). Делать с T072–T078. AC: ни одна функция не потеряна, PlayMode проходит.

#### UI и восприятие

- [ ] **T183 — Заполненный старт офиса.** Стартовая мебель из `starting_furniture.csv`, видимые декор и границы комнаты. AC: снимки 1280×720 и 1920×1080.
- [ ] **T184 — Виды недостающей мебели.** `dev_workstation`, `sofa`, `plant`, `training`. AC: все demo-предметы из CSV размещаются и видны.
- [ ] **T185 — Окружение не отвлекает.** Приглушить или упростить город вокруг офиса. AC: снимки до/после, оценка владельца.
- [ ] **T186 — Разгрузить правую панель.** Одна задача на экран, детали по раскрытию. AC: при 1280×720 нет обрезки и вложенного скролла.
- [x] **T187 — Пауза и скорости в HUD.** Уточнение T070: кнопки pause/1×/2×/4× и горячие клавиши. AC: PlayMode проверяет смену скорости и паузу в меню. Выполнено 2026-12-22: пауза, 1×/2×/4×, Space и 1–3; меню настроек останавливает время. PlayMode `HudSpeedPauseAndMenuControlActiveTime`.
- [ ] **T188 — Звуки действий.** Клик, постройка, найм, релиз из имеющихся Kenney SFX через `RD.Audio`. AC: громкость управляется настройками.
- [ ] **T189 — Анимации сотрудников.** Idle, ходьба, работа за столом, отдых. AC: состояние соответствует назначению.

#### Тесты и устойчивость

- [ ] **T190 — Снимки UI в проверке.** Четыре пропущенных теста запускаются скриптом `Capture-UiSnapshots.ps1`. AC: проверены хотя бы раз на сборку, результат записан.
- [ ] **T191 — Цепочка миграций сохранений.** Fixtures старых схем (7, 10, 12, 13). AC: каждая загружается в текущую без потерь.
- [ ] **T192 — Импорт всех таблиц под контролем.** Манифест теста перечисляет для каждого CSV: импортирован или отложен с T-ID. AC: новый файл без статуса роняет тест.

#### Контент, ещё не подключённый к игре

- [ ] **T193 — События.** Импорт `events`, `event_choices`, `event_effects`, `event_trigger_parameters`; делать с T086/T088. AC: 40 событий проходят проверку ссылок.
- [ ] **T194 — Эпохи и цели.** `eras.csv`, `era_goals.csv`; с T096–T097. AC: переход один раз, цели читаются из CSV.
- [ ] **T195 — Конкуренты и маркетинг.** `competitors.csv`, `marketing_campaigns.csv`; с T085/T101. AC: влияние видно в прогнозе и объяснимо.
- [ ] **T196 — Издатели и сложности.** `publisher_offers.csv`, `difficulties.csv`; с T102/T133. AC: условия показаны до подтверждения.
- [ ] **T197 — Обучающий сценарий.** `tutorial.csv` через `RD.Tutorials`; с T083. AC: от пустой студии до первого релиза без внешних подсказок.
- [ ] **T198 — Достижения.** `achievements.csv` локально, без Steam API до T145. AC: каждое выдаётся один раз и переживает reload.

#### Дизайн «Дневная студия»

Макеты: [вариант А](https://claude.ai/artifact/Pm8Cd5Gp5KR7o8QCwgscy5); правила — [UI Design §4](06_UI_UX_DESIGN.md). Экраны делаются в родительских задачах: мастер — T072, релиз — T074/T178, команда — T075, стройка — T076/T156, технологии — T077, финансы — T078, рынок — T084/T085.

- [x] **T199 — Тема и оболочка.** Токены, шрифт Rubik с лицензией, белые панели, HUD и карточка проекта. Выполнено 2026-12-22: контраст пар текста ≥4.5:1, снимки EN/RU пройдены; фон офиса из билдера окружения меняется в T203.
- [ ] **T200 — Панель отделов.** Загрузка каждой комнаты, очередь и переход к причине. Зависит от T156. AC: значения совпадают с Core, панель скрыта до первой комнаты.
- [ ] **T201 — Несколько проектов в HUD.** До трёх вкладок, остальные в «Играх». Зависит от T049. AC: переключение не меняет назначения, порядок стабилен.
- [ ] **T202 — День и вечер.** Плавная смена света, окон, ламп и огней города без влияния на симуляцию. AC: пауза останавливает цикл, настройка фиксирует день, снимки обоих состояний, стоимость кадра измерена.
- [ ] **T203 — Двор вокруг офиса.** Зелёное окружение вместо промзоны гаража, вечером город; объединить с T185. AC: офис читается первым, снимки до и после.
- [ ] **T204 — Библиотека игр.** Таблица всех игр и действия: патч, дополнение, порт, продолжение, реклама, цена. Каждое действие появляется вместе со своей Core-задачей (T056, T101, T103–T105). AC: недоступное действие объясняет причину.

<a id="core-roadmap"></a>

## Основной roadmap — T001–T153

Правила и продуктовый scope: [GDD](01_GDD.md); технические решения: [ADR-001](ADR-001-steam-active-time-and-scope.md) и [ADR-002](ADR-002-steam-ui-contract.md). Проверки и фактические статусы: [CurrentState](CurrentState.md) и [Regression Tests](04_REGRESSION_TESTS.md).

### Неполная задача

| ID | Результат |
|---|---|
| T002 | PARTIAL — GDD 1.0 и [ADR-001](ADR-001-steam-active-time-and-scope.md) зафиксированы; архив исходного GDD v0.8 заблокирован, пока владелец не предоставит файл. |

Фактическая реализация описана в [CurrentState](CurrentState.md), а незакрытые acceptance-критерии — в соответствующих задачах ниже.

### Открытые и требующие актуальной проверки

- [x] **T029 — Balance configuration.** Existing balance-backed time, prices, work, cash/debt, expenses and mentor effect are content-driven; the test catalog is built from pure Core definitions. Product sales and the full trait/contract catalogs remain in T040/T046/T054 because those systems are not yet implemented. Verified in Unity Editor: `CompanyBalanceTests` 3/3, `ContentDefinitionsTests` 7/7; Console 0 errors.
- [x] **T030 — Editor content validation.** Editor validation checks GameData manifest/schema consistency, row/column types, primary keys, schema-defined references and localization keys, supported numeric ranges, enabled-language translations, and starting office/furniture geometry. The build preflight reports source file, CSV line and stable record ID; verified in Unity Editor: `GameDataContentValidationTests` 5/5 and `ContentDefinitionsTests` 7/7; Console 0 errors.
- [x] **T031 — Parametric OfficeGrid.** `OfficeGridDefinition` sources dimensions and entrance from `offices.csv`; Steam placement, routing, query snapshots and save validation use the selected grid, while the legacy Android path retains its 9×6 annex geometry. Verified the initial layout, all four office definitions, rotations, entrances and invalid bounds. Unity EditMode: `ContentDefinitionsTests` 9/9, `CompanySaveSlotTests` 7/7, `CompanySaveTests` 33/33 and full EditMode suite; PlayMode `OfficePreviewTests` 20/20; Console 0 errors.
- [x] **T032 — Furniture definitions.** Furniture GameData now defines categories and runtime definitions expose footprint, approach, capacity, price, prefab ID and unlock era. Steam placement, routing, save validation and price resolution use those definitions; the enum price switch remains isolated to the catalog-less legacy fallback. Build preflight requires exactly 10 demo furniture IDs. Verified in Unity Editor: `ContentDefinitionsTests` 11/11, `GameDataContentValidationTests` 6/6, full EditMode suite passed, PlayMode `OfficePreviewTests` 20/20; Console 0 errors.
- [x] **T033 — Build/move/sell.** Preview validates reachability, unlock, affordability, footprint and nominal power before revision-checked build/move/store/place commits. Sale requires confirmation, returns 50% of paid price, and rejects assigned desks or unconfirmed active-QA shutdown; stored furniture retains IDs/paidPrice across save/load. Undo is a separate one-step build/move/store/place command with a compensating refund ledger entry and expiry on accepted command/tick. Verified Unity Editor: full EditMode 144/144, PlayMode `OfficePreviewTests` 20/20; Console 0 errors, `compilationFailed=false`.
- [ ] **T034 — Furniture effects (PARTIAL/BLOCKED).** Steam QA adjacency uses the catalog effect radius/amount and accessible path; `ApproachSide.None` selects the nearest reachable neighbor of the furniture footprint, recipients receive one capped bonus, preview matches committed work rate, and installed `QaSlots` reserve verification capacity. Remaining LD021 max aggregation for multiple plants and LD022 comfort/motivation, synergy, quiet/noise and rest mappings are open; do not infer mappings from effect rows alone.
- [x] **T035 — Office progression/inventory.** Catalog-backed relocation draft/preview reports placement, inventory, move cost, rent, capacity, power and affected workers; revision-checked commit validates unlock/layout/resources and charges one move-cost entry. Furniture/employee IDs, paidPrice and active project progress persist; cancel is pure, stored desks block work until reinstalled, and failed saves leave the previous snapshot retryable. Verified Unity Editor: full EditMode 155/155, PlayMode `OfficePreviewTests` 20/20; Console 0 errors, `compilationFailed=false`. Full office unlock progression remains T109; selector UI remains T076.
- [x] **T036 — Employee instances/candidates.** Candidate and employee instance IDs are distinct from archetype IDs; names and avatar IDs are seeded from the `People` stream and `employee_names.csv`, while role, skill and salary are stored per instance. Team shows generated offers and hires by candidate ID; schema 10 migration/save validation preserves employee identity and the remaining market. Duplicate archetypes and market survive save/load. Verified Unity Editor: full EditMode 159/159, PlayMode `OfficePreviewTests` 20/20; Console errors 0.
- [x] **T037 — Hire/fire/assignment.** Hiring charges one candidate fee and reserves a unique free desk; duplicate hires and no-free-desk attempts reject without mutation. Missing, occupied and non-desk assignment targets are rejected. Dismissal releases work and desk, pays one saved monthly salary through the ledger (unpaid portion becomes debt), and lowers future payroll; Team confirmation shows the cost and consequences. Verified Unity Editor: `CompanyOperationsTests` 11/11, full EditMode 163/163, PlayMode `OfficePreviewTests` 20/20; Console 0 errors.
- [x] **T038 — Demo roles.** `roles.csv` defines Generalist, Programmer, Designer and QA as Indie demo roles with work-package-specific rates; Generalist can cover research, programming and QA without a mandatory Artist. Verified in Unity Editor: `ImportedRoleRatesAffectWorkAndGeneralistCoversDemoStagesWithoutArtist` and `RoleDefinitionsUseGameDataRatesAndDemoAvailability` passed.
- [x] **T039 — Training/experience.** `TrainEmployeeCommand` reserves the employee until saved `TrainingEndsAt`; assigned work pauses and resumes afterward, skill increases once up to 5, and the duration survives save/load. Verified in Unity Editor: EditMode `TrainingPausesAssignedWorkAndResumesItAfterSkillGain`, `TrainingRaisesSkillToCapAndCannotTrainAgain`, `TrainingDurationAndSkillSurviveSaveReload` and the offline-boundary regression; PlayMode `TrainingStartsFromTheTeamPanel` 1/1; Console errors 0.
- [ ] **T040 — Traits/mentorship (PARTIAL).** Imports all 12 `traits.csv` definitions and requires six demo traits; starting traits and seeded candidate traits are stable IDs, and Team cards show localized trait/effect copy. Core applies adaptive role-factor bonuses, QA quality, quiet-zone and design-package effects where those contexts exist; mentoring selects the nearest reachable mentor within two cells, accelerates training by 15%, and consumes the approved initial 2,000 bp per active mentee up to 10,000 bp. Schema 11 saves and validates trait/mentor state. Verified Unity Editor: three trait EditMode regressions and full suite 180/180; PlayMode `TrainingStartsFromTheTeamPanel` 1/1. Remaining: current order scheduler has no active `design` package, so prototyper/social bonuses are not exercised; quiet-zone is not available in the demo layout; no balance playtest has been run.
- [ ] **T041 — Motivation/fatigue/rest/crunch (PARTIAL; LD024 remains blocked by LD022).** CSV-backed Core stores 0–100 motivation/fatigue, applies the approved linear work factors and weekly rest recovery, and persists the whole-team crunch deadline; catalog-less legacy simulation keeps its existing work pace. Approved initial targets: start 80/0, work fatigue +5/week, rest recovery −20/week, crunch at most two weeks with +2500 bp speed, −8 motivation and +10 fatigue per worked crunch week; Team UI exposes costs, remaining duration, rest/resume, and early stop. Save schema 12 migrates older employees to 80/0. Bug penalties remain deferred until production/bug state exists; do not close LD024 while LD022 comfort→motivation/rest mapping is blocked.
- [x] **T042 — Shared work scheduler.** The current order scheduler honors priority and stable ID ordering, skips ineligible workers, limits verification work to available QA slots and preserves order progress on reassignment. Unity EditMode `WorkSchedulerTests` passed 5/5, including two verification jobs competing for one QA stand. Broader work-package and training/support reservations remain in LD025.
- [x] **T043 — Teams/assignment policy.** The current roster is a single shared team. `OrderId = 0` leaves an employee in the auto pool: orders are processed by descending priority then stable ID, and eligible workers by work rate then stable ID; a positive `OrderId` pins the employee to that order. The scheduler assigns each worker at most once per advance. Added a regression covering a pinned worker and an auto-pool worker serving different orders; `WorkSchedulerTests` passed 6/6 and full EditMode passed 198/198. Expansion to three teams and producer/support-reserve policies remains T108.
- [ ] **T044 — Office query model.** Idle/busy/training/rest, blockers and work-rate breakdown; UI receives localized reason/action target.
- [x] **T045 — Projects/products/contracts.** Projects and products have separate stable IDs and persisted lifecycles; releasing a Ready project creates one linked Active product, and repeated release is rejected. Schema 13 upgrades older saves. Unity Editor EditMode `ProjectTests` 6/6 passed, including link validation, migration and save/reload; `compilationFailed=false` (14 earlier Rider/YAML metadata errors on generated `.gen.csproj` files under `Assets/UnityTemplates` remain unrelated).
- [ ] **T046 — Prototype contracts.** Offer/accept/advance/deadline/finish/cancel; five demo templates, one-time payments and 20% overdue remainder penalty.
- [x] **T047 — Game design recipe.** `ContentDefinitionsImporter` imports genres, topics, audiences, platforms and project sizes from GameData; the demo catalog requires 4 genres, 8 topics, DeskBox PC and Tiny size. Recipes validate demo IDs, 5–60 price and priorities summing to 100; upfront size/platform cost is calculated from CSV. `CreateProjectCommand` copies a valid draft into a Concept project, while invalid drafts leave IDs/state unchanged. Schema 14 persists recipes and upgrades schema 13 without inventing legacy recipes. Unity EditMode: `ContentDefinitionsTests` 15/15, `ProjectTests` 9/9 and full suite passed; Console `consoleErrors=0`, `compilationFailed=false`.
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
- [ ] **T062 — Scene builder/grid mapping.** Reusable coordinate conversion creates floor/walls/doors from layout data; view does not write state.
- [ ] **T063 — Furniture prefab catalog.** Ten demo objects, pooled previews, references and footprint/collider alignment.
- [ ] **T064 — Camera controls.** Pan/zoom/rotate/reset/bounds; UI captures input; test 720p and ultrawide.
- [ ] **T065 — Build interaction.** Grid highlight/ghost/rotate/confirm/cancel/blocker tooltip; no manual coordinate entry.
- [ ] **T066 — Character presentation.** Rig/walk/sit/idle/work; animation delay does not affect simulation tick.
- [ ] **T067 — Staff markers.** Selection/inspector/focus/blockers; do not obscure critical UI.
- [ ] **T068 — Bootstrap decomposition.** Separate composition root, session controller, navigation and presenters; dispose subscriptions.
- [ ] **T069 — UI Toolkit design system.** Shared tokens/components/focus and consistent theme.
- [x] **T070 — HUD/speed/pause.** Cash/date/era/status from revisions; pause works from every screen. Выполнено 2026-12-22: деньги, репутация, дата, эпоха из `eras.csv` и статус сохранения в HUD; пауза на всех экранах.
- [ ] **T071 — Contract/active project UI.** Accept/cancel/priority/assignment/deadline/blocker links, no dead buttons.
- [x] **T072 — Game wizard.** Draft preservation, forecast, localized errors, keyboard focus and confirm/cancel.
- [ ] **T073 — Production screen.** Progress/staff/QA/rework/rush/release, real reasons/consequences, no direct Core calls.
- [ ] **T074 — Games/release review.** Review, sales chart, patch actions and state-matching cards.
- [ ] **T075 — Team UI.** Candidates/roles/train/assign/fire/rest; affordability and capacity visible before command.
- [ ] **T076 — Build UI.** Catalog/tabs/move/sell/inventory/relocation, keyboard and undo.
- [ ] **T077 — Tech UI.** Modules/engine/research/version/debt/pins without dev console.
- [ ] **T078 — Finance UI.** Ledger/monthly net/runway/debt/receipts/spending; reconcile and explain negative trend.
- [ ] **T079 — Main/pause/load/exit.** Slot-safe Continue/Reset and save/shutdown warning.
- [ ] **T080 — Settings.** Video/UI scale/audio/motion/controls, separate persistence, display apply/confirm/rollback and restore defaults.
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
- [ ] **T095 — Demo release candidate.** Reviewed package, evidence, recorded Git revision/build hash and owner approval; no automatic publication.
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
- [ ] **T106 — Product archive/support.** Explicit archive policy and bounded support/history; long-run save growth stays within profiled limits.
- [ ] **T107 — Expanded workforce.** Eight roles/twelve traits, skill progression and mentor tests.
- [ ] **T108 — Teams/automation.** Three teams, producer policy/support reserve and staffing preview.
- [ ] **T109 — Offices/relocation.** Four layouts, rent/upgrades/inventory/UI, retained IDs and required capacity.
- [ ] **T110 — Full furniture.** 24 catalog entries with prefab/icon/functional capacity validation.
- [ ] **T111 — Technology full catalog.** 16 modules, research/platform compatibility and bounded engine licensing; at most 3 license contracts with bounded recurring income/support.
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
- [ ] **T146 — Store materials.** Actual-game screenshots/trailer/localized description, owner approval; target 6–8 gameplay screenshots and a 45–75 second trailer.
- [ ] **T147 — Steam/legal/AI audit.** Accurate content survey, privacy, ratings and disclosures; distinguish shipped AI-generated content from simulated AI mechanics, while owner handles declarations.
- [ ] **T148 — Reproducible build pipeline.** Versioned Demo/Full Windows builds, logs/symbols and clean checkout procedure.
- [ ] **T149 — Store review setup.** Current Steam requirements/pricing/depot, owner verifies; no auto-spend/publish.
- [ ] **T150 — Release candidate regression.** Clean install/upgrade/settings/credits/exit, no debug, no known P0/P1; accepted P2 issues documented.
- [ ] **T151 — Release freeze.** 1.0.0, changelog, backup and tested non-destructive rollback.
- [ ] **T152 — Owner-approved release.** Checklist/smoke test/support contact; publish only via owner action.
- [ ] **T153 — Post-release triage.** 1.0.1 crash/save priorities, feedback, hotfix branch, migration regression and patch-notes procedure; actual patches are separate tasks based on reported issues.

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

### Зависимости LD-задач

Зависимости перенесены из исходной LD-очереди. Родительские T-ID указаны в описаниях задач выше; `LD-C` и `Economy` обозначают завершение соответствующего gate/базовой экономики.

| ID | Depends on |
|---|---|
| LD001 | — |
| LD002 | LD001 |
| LD003 | LD002 |
| LD004 | LD002, T023–T027 |
| LD005 | LD004 |
| LD006 | LD004 |
| LD007 | LD002, LD004 |
| LD008 | LD003, LD004 |
| LD009 | LD002, LD004 |
| LD010 | LD003–LD009 |
| LD011 | LD007–LD010 |
| LD012 | LD011 |
| LD013 | LD012 |
| LD014 | LD013 |
| LD015 | LD011–LD014 |
| LD016 | LD008, LD015 |
| LD017 | LD015–LD016 |
| LD018 | LD015–LD017 |
| LD019 | LD018 |
| LD020 | LD019 |
| LD021 | LD014, LD017 |
| LD022 | LD021, LD002 |
| LD023 | LD016–LD017 |
| LD024 | LD022–LD023 |
| LD025 | LD017, LD023–LD024 |
| LD026 | LD019 (relocation draft); LD023–LD025 (final query) |
| LD027 | LD025 |
| LD028 | LD027 |
| LD029 | LD022, LD027 (base forecast); LD028 (scheduler refinement) |
| LD030 | LD028–LD029 |
| LD031 | LD027–LD030, base Economy |
| LD032 | LD030 |
| LD033 | LD025, LD030 |
| LD034 | LD027–LD033 |
| LD035 | LD-C |
| LD036 | LD011, LD035 |
| LD037 | LD036 |
| LD038 | LD035–LD037 |
| LD039 | LD037–LD038 |
| LD040 | LD036–LD037 |
| LD041 | LD018, LD036, LD038, LD040 |
| LD042 | LD041, LD022 |
| LD043 | LD019–LD020, LD041–LD042 |
| LD044 | LD035, LD036, LD025 |
| LD045 | LD014, LD039, LD044 |
| LD046 | LD044–LD045, LD040 |
| LD047 | LD-C |
| LD048 | LD047, LD046 |
| LD049 | LD028–LD033, LD048 |
| LD050 | LD026, LD042–LD043, LD047 |
| LD051 | LD041–LD048 |
| LD052 | LD039, LD044, LD048 |
| LD053 | LD009, LD049–LD052 |
| LD054 | LD-C, LD048–LD049 |
| LD055 | LD009, LD054 |
| LD056 | LD009, LD053, LD055 |
| LD057 | LD053–LD056 |
| LD058 | LD057 |
| LD059 | LD054–LD058 |
| LD060 | LD059 |
| LD061 | LD060, LD002 |
| LD062 | LD060, LD-C |
| LD063 | LD023–LD025, LD060 |
| LD064 | LD026, LD050, LD060 |
| LD065 | LD037–LD040, LD064 |
| LD066 | LD038, LD065, LD022 |
| LD067 | LD062–LD066 |
| LD068 | LD060–LD067 |
| LD069 | LD002, LD068 |
| LD070 | LD069 |
| LD071 | LD017, LD066, LD069 |
| LD072 | LD069–LD071 |
| LD073 | LD017, LD069–LD072 |
| LD074 | LD070–LD073 |
| LD075 | LD069, LD073 |
| LD076 | LD075 |
| LD077 | LD025, LD074–LD076 |
| LD078 | LD044–LD046, LD075–LD077 |
| LD079 | LD071–LD078, LD051 |
| LD080 | LD054, LD070–LD079 |
| LD081 | LD069–LD080 |
| LD082 | LD081 |
| LD083 | LD065, LD078, LD082 |
| LD084 | LD061, LD082 |
| LD085 | LD082–LD084 |
| LD086 | LD081–LD085 |
| LD087 | LD086 |
| LD088 | LD083, LD087 |
| LD089 | LD026, LD064, LD081 |
| LD090 | LD085, LD088–LD089 |
| LD091 | LD086–LD090 |
| LD092 | LD091 |
| LD093 | LD092 |

### LD-A — аудит и фиксация правил

- [x] **LD001 (T001–T002).** Audit verified Unity `7000.0.0b1`, packages, three enabled project scenes, UI Toolkit files, asmdefs/RD modules, and separate Steam/legacy save paths; findings and actual test status are recorded in [CurrentState](CurrentState.md). Editor recompilation succeeded, EditMode passed 192/192, and the known PlayMode marker failure remains documented. No Runtime edits.
- [ ] **LD002 (T003–T007).** Approve LDD/ADR, source precedence, grid origin, demo, capacity, timing, billing, undo, effects and AI questions. AC: decisions or explicit blockers; no silent CSV changes.
- [ ] **LD003 (T008–T022).** Separate Steam profile/active-time calendar from legacy UTC path. AC: 1×/4×/pause/closed/reload checks; old save untouched.
- [x] **LD004 (T028).** Verified the imported registry against the GameData manifest with stable IDs and typed office/furniture/effect/starting/work/balance definitions; price and footprint tests use content definitions without hardcoded fallback. `ContentDefinitionsTests` passed 14/14, including unknown-column/enum source-line diagnostics; `GameDataContentValidationTests` passed 6/6.
- [x] **LD005 (T029–T030).** Verified GameData ranges, references, starting layout/desks, era/demo and localization constraints through build preflight; imported counts match the manifest and assert the target 4 offices, 24 furniture items, 10 demo items, 2 starting employees and 3 starting furniture. Added duplicate-primary-key coverage and an isolated repeat-import test that confirms serialized content is unchanged. `ContentDefinitionsTests` passed 15/15 and `GameDataContentValidationTests` passed 7/7.
- [x] **LD006 (T030).** Added test-only LD-G0/G1/L1/S1/H1 fixtures; `OfficeGrid.Validate` confirms bounds, overlap and reachable approaches, and GameData footprints match the documented occupied-cell totals (4/12/26/36/62). The starting-furniture table matches LD-G0 only, and a new company contains no furniture outside that layout. `OfficeLayoutFixtureTests` passed 2/2; full EditMode passed 196/196. Full CSV-driven startup placement remains LD016. PlayMode remains 25 passed, 4 skipped and 1 known failure: `OfficeMarkersShowTheCurrentTaskAndOpenTheEmployeeCard` displays `Available` instead of `Research`.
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
- [ ] **LD021 (T034, PARTIAL).** The `qa_near_dev` QA bonus uses path distance between the QA stand and an assigned Developer desk; each Verification worker receives at most one bonus, and barriers change adjacency. Done: `ApproachSide.None` uses the minimum BFS distance to a reachable cell adjacent to the furniture footprint. Remaining: maximum same-effect aggregation for multiple plants.
- [ ] **LD022 (T034, PARTIAL/BLOCKED).** Approved QA adjacency uses the catalog basis-point amount and 25% cap; preview and committed rate agree. Comfort-to-motivation/rest, synergy targets, and quiet/noise recipient/source semantics still need approved mappings; unresolved coefficients remain blocked, not guessed.
- [ ] **LD023 (T036–T038).** Employee instances, candidates, hire/fire, roles/skills/desks and capacity. AC: unique instances, fee/payroll correct, no double-booked desk.
- [ ] **LD024 (T039–T041, PARTIAL/BLOCKED by LD022).** Training/rest/traits/mentor/crunch. T041 implements explicit rest and time-limited whole-team crunch; comfort-to-motivation/rest furniture mapping remains blocked with LD022. AC: no simultaneous training/work, capped growth and persisted duration; no permanent crunch.
- [ ] **LD025 (T042–T043).** One scheduler for work, QA/training/support reservations, pin/priority and fallback. AC: reassignment preserves work; one worker cannot do two jobs.
- [x] **LD026 (T035; contributes to T044).** Pure relocation draft/query reports placements, inventory, expenses, capacity, power, workers without desks, blockers and action targets; revision-checked commit preserves furniture/employee IDs and charges once. EditMode verifies pure cancel, smaller-grid and affordability rejection, work pause/resume, reload persistence, and save-failure retry. Full office unlock remains T109; broader employee status/work-rate query remains T044.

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
- [ ] **LD042 (T076, PARTIAL).** Catalog and preview deltas from real definitions. AC: every demo item reachable and preview matches commit. Done: the Steam build catalog reads category, price, footprint, approach, slots, power, effects and era lock from furniture definitions; ghost cells, 2D grid and 3D marker use the definition footprint that the command validates (planning board 1×1, not the legacy 2×1). Remaining: `dev_workstation`, `sofa`, `plant` and `training` have no placeable kind or model, so four of ten demo items are still unreachable (LD038 registry).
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

### Подробные критерии приёмки LD

Краткие формулировки LD выше — индекс. Этот раздел сохраняет проверяемые условия и ограничения из детального backlog; он не меняет статусы и не отменяет зависимости родительских T-задач.

| ID | Дополнительные критерии приёмки |
|---|---|
| LD001 | Сверить Unity version, asmdef, packages, scenes/prefabs/UXML/USS, RD integration, save paths и tests с фактическим репозиторием; `CurrentState.md` различает implemented/partial/missing и содержит реальные проверки. Runtime не менять. |
| LD002 | Зафиксировать source precedence и решения либо blockers по grid origin, декору, demo, capacity/timing/billing, undo/effects и AI; не менять CSV молча и не принимать спорный balance как факт. |
| LD003 | Проверить 1×/4×, pause, closed/reload и сохранность старого save; новый Steam профиль не использует legacy `AdvanceTo`/UTC путь. |
| LD004 | Fixture import для offices/furniture/effects/starting/work/balance; typed maps, int/bp и stable IDs. Неизвестная колонка/enum даёт диагностику со строкой; нет hardcoded fallback цены/размера. |
| LD005 | Cross-table validation охватывает ranges, bounds/entrance, footprint, flags, resource units, references, стартовых сотрудников/desks, era и demo. Проверить по актуальным CSV целевые counts исходного backlog: 4 офиса, 24 предмета, 10 demo, 2 сотрудника и 3 стартовые вещи; negative tests на malformed input, duplicate и bad reference; import идемпотентен. |
| LD006 | LD-G0/G1/L1/S1/H1 — только тестовые/approved-preview fixtures; LD-G0 совпадает со `starting_furniture`. Нельзя выдавать остальные layout за стартовые или дарить новые предметы. |
| LD007 | Placement result документирует error enum, revision, cost, footprint, approach, reasons и deltas; неизвестная ошибка не считается valid, результат не зависит от UI. |
| LD008 | Serializable state содержит OfficeId, placements, inventory, instanceId, paidPrice, worker references, nextId и revision; IDs стабильны после reload, inventory не даёт capacity, Unity references отсутствуют в save. |
| LD009 | Через ADR разрешить противоречия Loft/demo=0, T088 event IDs против фактических CSV, E08 при отсутствии rival releases, tutorial patch без bugs, milestone и demo week cap; validator не включает запрещённый контент и не выдумывает rival. |
| LD010 | Seeded state builder, snapshot comparison и headless import smoke test; записать baseline и запускаемую команду либо явно заблокировать gate. |
| LD011 | Grid из OfficeDefinition без Steam-path `AnnexWidth`/`CanCross` hardcoding; проверить 4 размера и входы `(2,1)`, `(5,1)`, `(7,1)`, `(9,1)`, отрицательные/out-of-bounds cases; legacy path не сломан. |
| LD012 | Anchor lower-left; footprint 1×2, 2×1 и 2×2; четыре rotation, swapped dimensions и approach cells. Invalid rotation и граница отклоняются с точным набором занятых cells. |
| LD013 | Раздельно проверять reserved footprint и walk-blocked cells: nonblocking decor проходим, но overlap запрещён; entrance нельзя перекрыть даже nonblocking placement. |
| LD014 | Stable four-neighbor BFS от entrance и между approaches, cache keyed by layout revision; без diagonal/corner cutting. Пять fixtures доступны, искусственная стена даёт NoAccess, повторный результат стабилен. |
| LD015 | Проверять весь итоговый layout, unlock, стоимость, capacity/power prerequisites и приоритет причин отказа. Negative cases outside/overlap/blocked approach/entrance/locked не мутируют состояние; изменение одного item не ломает чужой approach. |
| LD016 | Старт брать из `starting_furniture`/`starting_employees`, сохранить paidPrice, не списывать повторно, включить начальный QA. Fixture проверяет standard cash=6000, 2 workers, 2 desks, 1 QA, power=1/4, entry=(2,1) и оба assignments согласно текущей config. |
| LD017 | Ресурсы desk/QA/training/support/power/compute/charge имеют отдельные slot IDs и считаются только по размещённой мебели. Store/sale/build меняют только связанные ресурсы; inventory не даёт capacity, base desk power=0, rack не даёт compute; robot allocation пока fixture. |
| LD018 | Preview pure; commit валидирует актуальную revision, affordability и nominal power, назначает новый ID/paidPrice и ровно один ledger debit. Два одинаковых preview не позволяют потратить сверх средств; stale/reject не мутируют state; restart не дублирует commit. |
| LD019 | Move бесплатен, сохраняет identity/paidPrice; store/place transitions не создают дубликат, sale возвращает половину фактически уплаченной цены. Нельзя продать assigned desk; работа сохраняется; stored item не даёт capacity; shutdown активного ресурса подтверждается явно, gift price semantics проверена. |
| LD020 | Undo только для допустимого последнего build/move/store/place при той же revision и без tick/другой команды; purchase refund — компенсирующая ledger запись. После действия/settlement undo отклонён, IDs не переиспользуются, sell не reversible, ledger reconciles. |
| LD021 | Дистанцию считать path между approaches; для none — ближайший доступный сосед; получателя выбирать по фактическому worker/resource assignment. Проверить QA adjacency 2 vs 3 cells, стену и несколько растений; одному получателю эффект не начисляется повторно. |
| LD022 | Только согласованные mapping для adjacency/synergy/forecast/comfort/quiet/noise/rest, fixed-point и caps: QA +10%, kitchen не добавляет WU напрямую, zone rate ≤25%, synergy ≤15%. Preview до/после равен committed result; неизвестные коэффициенты блокируют задачу, не угадываются. |
| LD023 | Candidate IDs и employee instances различны; два worker не делят desk, hire fee один раз, fire освобождает reservations, salary/compensation сходятся с ledger; до 6 demo employees. |
| LD024 | Training slot/mentor cost/XP/fatigue/motivation/crunch/rest: нельзя одновременно работать и учиться, skill имеет cap, rest восстанавливает fatigue до нуля и сохраняет назначение, crunch ограничен двумя неделями, даёт +2500 bp скорости, −8 motivation и +10 fatigue за рабочую неделю, может быть остановлен и сохраняет deadline после reload. T041 внесён частично; LD024 остаётся открытой до закрытия зависимости LD022, включая согласованную furniture comfort→motivation/rest mapping. |
| LD025 | Один scheduler резервирует work package, desk/QA/training/support атомарно; stable order учитывает eligibility/priority/deadline/ID, manual pin и fallback generalist. Два job на один QA slot, reassignment без потери работы, locked resource с причиной, одинаковый seed+commands дают одинаковый результат. |
| LD026 | Relocation draft/query pure: inventory/placements/expenses/nominal capacity/resources/blockers/action targets. Cancel сохраняет snapshot; confirm сохраняет IDs и платит один раз; малая недопустимая площадь отклоняется, потеря home desk приостанавливает job, save failure безопасен. Полный unlock остаётся T109. |
| LD027 | Resource requirements связаны с work_packages/stages, контракт отделён от own product; `prototype` 4/18/5 WU, Tiny 12/32/12, programming/art split 50/50 по утверждённым definitions; скрытых slots нет. |
| LD028 | Concept→Production с параллельными programming/art→QA→Ready, явный release и rework; QA заблокирован до завершения обоих пакетов. Generalist закрывает art в Indie; NoQaSlot/Priority/NoWorker доступны в query; view не может зависнуть как часть simulation. |
| LD029 | Forecast pure по snapshot, compatibility/skill/equipment/effects/queue; недостижимая работа возвращает blocker, не нулевую скорость. Реальный move/hire меняет оценку, state/RNG неизменны, uncertainty board-effect соответствует ADR. |
| LD030 | Quality/debt/bugs/pinned modules/review seeded; release требует явного подтверждения, имеет уникальный ID и одинаковый результат после load. Double release и продажи до согласованной границы запрещены; rush consequences видны. |
| LD031 | Проверить аванс/остаток/штрафы, monthly expenses, debt и runway; пример `6000+1500−950=6550` только при оговорённых условиях. Payroll/rent списываются один раз, стартовая мебель не списывается повторно, отрицательный cash предотвращён. |
| LD032 | Продажи, support и patch используют общий scheduler/QA; проверить правило первой недели продаж, конкуренцию patch с новой работой и видимость обоих jobs в QA queue; reload не дублирует settlement. |
| LD033 | Research/WU, pinned versions, reuse и migration используют общий scheduler. Старый product не меняется до migration/QA; отмена не теряет progress; новый module действует только на подходящие packages. |
| LD034 | Headless LS01/04/06/07/16 с альтернативным seed, нулевыми деньгами и без работников; Tiny release + patch/research + recovery достижимы, фактические cash/ETA записаны, равные команды дают 1×/4× совпадение. Balance-issue решать данными/ADR, не UI обходом. |
| LD035 | Использовать только одобренный furniture/character pack и подтверждённую лицензию; гипотеза 1 м/cell и LD-G0 scene test. Нужен реальный 1080p screenshot, читаемые человек/стол и документированные scale/pivot/rig decisions до массового импорта. |
| LD036 | Cell↔world, footprint centers, rotation и ray-plane picking round-trip для corners и r0..3 при nonzero scene origin; outside не clamp, camera yaw не сдвигает координаты. |
| LD037 | Одна snapshot-driven scene собирает floor/walls/entrance из definition, показывает wall cutaway и учитывает logical z=1 entry. LD-G0 и другой размер; cleanup старых объектов; повторный render без duplicates и без state writes. |
| LD038 | Все 10 demo IDs связаны с prefab/icon; anchors, colliders, scale/pivot и footprint совпадают, null refs валидируются; preview ghost не блокирует собственный pick. |
| LD039 | Views keyed by instance ID, обновляются из snapshot с pooling; inventory не отображается как установленная мебель. Build/move/store/sell отражаются один раз; render failure можно повторить без ledger mutation. |
| LD040 | Проверить 4 camera yaws и 4 office sizes, selected focus, cutaway/bounds, remappable keyboard/mouse, 720p/1080p/ultrawide; нет UI click-through и hotkeys при вводе в text field. |
| LD041 | Ghost отображает footprint/approach/reasons, rotate R/buttons, confirm/cancel; hover не вызывает команду, blocked click не тратит cash, Escape сначала закрывает ghost, mouse и keyboard placement работают. |
| LD042 | Categories/filters/unlocks и deltas берутся из реальных definitions; все demo items достижимы, disabled reason локализован, stale preview подтверждается повторно, preview равен commit; скрытых debug commands нет. |
| LD043 | Inspector/inventory/delete confirmation/in-use locks/capacity shutdown warning/undo; click-through безопасен, reject показывает reason, IDs/cash точны, нет дублирующихся UI subscriptions. |
| LD044 | Проверить pose по assignment и fallback при отсутствующей animation; Animator отключён — simulation state не меняется. |
| LD045 | Пути кешируются по layout revision, перестраиваются после move, используют approach offsets/queue и recovery к ближайшему достижимому месту. Нет прохода сквозь blockers или зависимости от physics; headless и PlayMode state совпадают. |
| LD046 | Hover/click для person/resource, screen-space marker, detail/target link, distant aggregation и offscreen hide; selection переживает layout update, HUD не закрыт, O(n²) overlap для max agents не допускается без профилирования. |
| LD047 | Разделить composition root/controller/navigation/view adapters и общие UI Toolkit tokens/templates; MonoBehaviour не содержит gameplay decisions. Повторный enter/exit освобождает subscriptions; ошибки локализованы, global bus не вводится. |
| LD048 | HUD показывает cash/net/week/era/reputation/workers/warnings/speed и employee/desk/QA inspector; pause действует во всех screens, revision обновляет данные, blocker deep links корректны, нет дублирующих cards, resource можно выбрать. |
| LD049 | Реальные presenters/commands для projects/games/tech/finance/QA/release/research/patch; LS04/07/16 доступны из UI без console/raw enum, back восстанавливает context. |
| LD050 | Текущая layout и locked previews, before/after costs, inventory draft, confirm без ранней оплаты и один view rebuild. В demo интерактивен только Garage; full fixture cancel/confirm отдельно, малый office сообщает capacity error, полный purchase ждёт T109. |
| LD051 | Grid/routes/effects/power/comfort overlays, text+icon, keyboard/focus/scale/scroll/localized keys; LS15 на 1280×720, EN/UK/RU и длинные строки/glyphs без clipping; overlay не меняет state. |
| LD052 | Feedback только от committed actions; release sound ровно один раз по ID, mute/music/SFX и reduced motion persist в отдельных settings; reload не повторяет звук, эффекты не зависят от времени. |
| LD053 | Tutorial predicates из `tutorial.csv`, nonblocking steps, skip/replay/context target; после reload распознаёт completed facts, допускает альтернативный legal path и согласованный milestone, не softlock из-за locked Loft. |
| LD054 | Typed GameData triggers/effects, captured target, expiry/choice/default/resolution сохранены; reward не повторяется, destroyed target безопасен, marker ведёт к существующей card, UI не содержит hardcoded event side effect. |
| LD055 | Проверить eligibility и positive/negative conditions для фактических demo events E01/E02/E03/E06/E07/E08/E13/E15, choices/default и critical autopause; нет forced E08 без rival, E13 выдаёт inventory/paidPrice согласно данным. |
| LD056 | Coming-next teaser, locked office/tech, milestone и Continue/Exit/wishlist CTA без принудительного browser. Demo остаётся Indie после week 96, Full-only content недоступен, save валиден, milestone достижим без bugged game. |
| LD057 | Замерить LS01/04/07/15/16, contract/Tiny timings, speed, clicks/idle/bottlenecks; оценить 30–45 min цель по факту. Цель — минимум 5 внешних участников; иначе BLOCKED, реальные тайминги/фиксы всё равно документировать. |
| LD058 | Исправить частый blocker, проверить новую и возвращающуюся игру, изменения balance проводить через ADR/данные; нет известных P0/P1 и обязательного объяснения разработчика, regression выполнен. |
| LD059 | Проверить runnable standalone build либо явно указать Unity blocker, demo config/separate saves/content/license, отсутствие release-only assets/commands; owner approval до расширения scope, публикации нет. |
| LD060 | Границы недель 1/97/337/673, transitions/unlocks/market меняются ровно один раз независимо от milestone, IDs/projects сохраняются. Проверить 1×/4× около границы, точный auto-pause и demo cap. |
| LD061 | `era_goals.csv` и согласованная семантика profitable_weeks; human-only доступен, goals не блокируют календарь, неделя без расходов не создаёт фиктивную прибыль, sandbox продолжается после победы. |
| LD062 | Scales/roles/ports/marketing/publisher/sequel/DLC расширяют существующие Project/Games queries и общий QA/support; офис отражает workload, второй job simulation отсутствует. |
| LD063 | 8 roles/12 traits/3 teams, manual/auto policy и support reserve; LS04, deterministic priority, staff cap, нет double-booking, creative work остаётся человеческим. |
| LD064 | Четыре office definitions и согласованные prices/rent/reputation/era/capacity/power, downgrades и relocation; Garage/Loft/Studio/HQ доступны по условиям, LS08/09 проходят, cancel/save failure не списывает move cost, rent применяется на согласованной границе. |
| LD065 | Четыре geometry/visual landmarks/material variants/camera через один builder; без hardcoded bounds и orphan views, approach gizmos валидны. |
| LD066 | Все 24 prefab/icon и support/quiet/trophy/reception/infra categories; registry валиден, нет phantom capacity/bonus, декор не блокирует, QA/support/training видны, automation заблокирована до эпохи. |
| LD067 | Research/version/license jobs используют scheduler; rival cards меняют forecast/event eligibility; 15 contracts включая rescue rules, support/tech видны, E08 требует реальный target, нет постоянной subsidy, максимум 3 license agreements. |
| LD068 | Seeded human-only campaign до week 337: хотя бы один конкурентный release и валидный ledger/job через moves; офисы optional, AI/robot infrastructure не обязательны. Balance failure исправляется до robot feature. |
| LD069 | ADR фиксирует art-human requirement vs AI eligibility, compute billing, local/robot eligibility, power, charge reservations, Office Bot service/build и repair WU precedence; указаны units/formulas, tests и review data changes до реализации. |
| LD070 | Per-project policy snapshot human/assisted/automated, eligibility/human requirements, actual AI WU history/disclosure сохраняются. Human-only без forced costs, creative work не autonomous, fallback не считается AI work. |
| LD071 | Local server: capacity 4, power 3, monthly upkeep из GameData/ADR; одна identity/cost, inventory даёт 0 capacity. Place/store/repair обновляет compute, нет дубликата `compute_sources`; E19 inventory grant не начисляет покупку дважды. |
| LD072 | Cloud subscription/trial/monthly billing per approved policy/source/event; реальной сети нет. Trial expiry требует подтверждения платного режима, local-only не списывается, preview=ledger, source limits соблюдены. |
| LD073 | Разделить nominal/effective power, временное event reduction, priorities и active/inactive allocation; install отклоняет nominal excess, outage временно выключает без удаления, zero-draw desk работает, partial outage deterministic. |
| LD074 | Boost применяется только к allocated eligible WU; review учитывает фактический assisted work/remainder, bug/debt/trust/originality mapping согласован; review human-only. Нет двойных multipliers/AI QA без eligibility; insufficient compute fallback, release blocker/rework/rush явны, LS13/disclosure проверены. |
| LD075 | Три robot archetypes, persistent condition/paidPrice, purchase/deactivate/sell, human+robot cap и compute/power/charge. До 12 robots и office max 42; недостаточная capacity запрещает покупку, если не утверждена inactive inventory policy; resale deterministic, ID уникален. |
| LD076 | Charge slots/station, condition wear и per-robot repair WU/cost; нет continuous battery simulation. Condition 0 останавливает работу, нужен human service, cancel/reload безопасны, repair charged once, condition ≤100. |
| LD077 | Humans/robots в одной очереди с explicit eligibility `qa`/`build`/`office_service`, atomic resource allocation и human fallback. Нет creative robot jobs, QA slots shared, Office Bot даёт только bounded real work savings, Build Bot idle без jobs, нет fabricated money. |
| LD078 | Один robot rig/mesh с 3 variants, walk/charge/repair/QA/server markers; service/charge отражает state, broken/deactivated видны, animation не меняет simulation. |
| LD079 | Policy/source allocation, power/compute/charge capacity/reservations, cost/condition/repair/disable; LS11–13, cost preview, blocker deep links, keyboard/720p, без raw types. |
| LD080 | E18–E28 и согласованные full events: cloud/power/maintenance effects; choice/expiry/target/ledger ровно один раз, grant не размещает сервер без команды, outages recover, нет forced layoffs/adoption. |
| LD081 | LD-H1: 30 humans+12 robots, 46/48 power, 16/16 local compute, 12/12 charge; outage и human/tech/hybrid на одном seed. Fallback, disabled-robot reservation rule по ADR, нет negative cash/duplicate work, по одному успешному run на стратегию; пределы не снижать без замера и owner decision. |
| LD082 | 40 events и все разрешённые choices, late tutorial, IP cover/poster/UI labels; mappings реализованы и протестированы, нет placeholder effects, новые keys и legal assets включены. |
| LD083 | Четыре реальные screenshots distinct era visuals, одна scene; reduced motion, audio loops/reload и render-cost before/after проверены. |
| LD084 | Relaxed/Standard, final summary с office history/portfolio, local achievement IDs и optional Steam adapter; после результата можно продолжить, Relaxed не вызывает irreversible quit, unlock idempotent/offline-safe. |
| LD085 | Keyboard/contrast/motion/controls на 720p/1080p/1440p/ultrawide; EN/UK/RU + только QA-approved extra locales, keys/placeholders/glyphs/long strings без clipping. Human language QA недоступна — BLOCKED. |
| LD086 | 10+ seeds и минимум 721+ weeks (до final/continue при необходимости), чтобы включить hybrid+48; LS01–18 subsets, 1×/4× snapshot, random placement/event expiry. Нет duplicate ledger/IDs/assignments/negative cash; приложить seeds/logs; 500 weeks недостаточно для Hybrid. |
| LD087 | Профилировать grid rebuild/preview, route cache, per-tick allocations, state copies, UI updates, save size/history; named hardware, baseline и измеренное улучшение. Не сериализовать whole state на pointer move и не rebuild UI каждый frame; не оптимизировать без измерения. |
| LD088 | LD-H1, 30+12 agents, 1×/4×, rotate/zoom/build overlay и long session; CPU/GPU профили. Оценивать 60 FPS с resolution/hardware/quality и percentiles; память/object count стабильны после повторных moves, quality fallback обоснован. |
| LD089 | Corruption/backup/disk write failure/crash вокруг relocation/repair/release/schema migration; один committed state+ledger, старый valid backup, явное recovery notice, без silent reset и UTC accrual after close. |
| LD090 | Windows standalone: resolution/resize/alt-tab/pause/offline, multiple profiles, languages, remap, clean install; LS15/18 и start/load/build/release на целевых разрешениях, нет P0/P1; Deck не заявлять без теста. |
| LD091 | Записать time-to-first-game, QA bottleneck, first move, office choice, AI uptake, campaign length/failures; 5+ внешних sessions либо явный blocker, все стратегии viable, нет idle-wait gate, fixes через approved CSV/ADR и повторную проверку. |
| LD092 | Provenance/licenses, unused asset cleanup, реальные 4-office store screenshots, demo/full configs, reproducible RC/rollback/smoke; versioned evidence/known issues, без debug/paid test assets, owner отдельно проверяет текущие Steam требования; нет publish/payment automation. |
| LD093 | Handoff owner checklist, save compatibility, support/triage; release подтверждён только после owner action, hotfix procedure есть, публикация не заявляется без факта. |

### LD test reporting and Definition of Done

Для LS01–LS18 применять трассировку из исходного backlog и [Level Design](04_LEVEL_DESIGN.md); типы проверок — EditMode, PlayMode, standalone, headless, manual или profiler согласно сценарию. Результат должен различать `pass`/`failed`/`blocked`/`not run`; проверять snapshot, ledger, IDs, remaining WU, allocations и видимый UI outcome, а не только отсутствие exception или наличие VisualElement. Сохранять необходимые логи по правилам проекта и не добавлять большие generated logs без причины.

| Сценарий | Основные задачи | Обязательный тип проверки |
|---|---|---|
| LS01 — start/contract | LD016, LD027–034, LD053 | EditMode + standalone |
| LS02 — rotation/entry | LD012–015, LD041 | EditMode + PlayMode |
| LS03 — full reachability | LD014–015 | EditMode |
| LS04 — QA bottleneck | LD025, LD028, LD032, LD049, LD063 | EditMode + PlayMode |
| LS05 — in-use sale | LD019, LD043 | EditMode + PlayMode |
| LS06 — effects | LD021–022, LD029, LD042 | EditMode + UI preview |
| LS07 — release/reload | LD030, LD032, LD052, LD089 | EditMode + standalone |
| LS08/09 — move/capacity | LD026, LD050, LD064, LD089 | EditMode + PlayMode |
| LS10 — era | LD056, LD060 | EditMode + PlayMode |
| LS11 — server inventory | LD071, LD079, LD080 | EditMode + PlayMode |
| LS12 — outage/broken | LD073, LD076–081 | EditMode + PlayMode |
| LS13 — AI fallback | LD074, LD077–079 | EditMode + PlayMode |
| LS14 — path/reload | LD045, LD089 | PlayMode |
| LS15 — keyboard/localization | LD051, LD085, LD090 | Manual/PlayMode |
| LS16 — crisis | LD031, LD034, LD049, LD091 | EditMode + standalone |
| LS17 — strategies | LD068, LD081, LD086, LD091 | Headless + human sessions |
| LS18 — maximum office | LD081, LD088, LD090 | Profiler + standalone |

| Gate | Exit criteria |
|---|---|
| LD-A | Data source/import connected; demo contradictions resolved or explicitly blocked; active clock and separate save verified; old data preserved. Do not start bulk model import. |
| LD-B | Five fixtures and invalid placement, buy/move/sell/undo, resource slots, effects, hire/training and relocation pass as domain tests; tests do not load a Unity scene except the runner itself. Use a focused adapter rather than mass rewrite for legacy API mismatches. |
| LD-C | Core production loop works without UI; do not expand to full events, robots or full content before this gate. |
| LD-D | One complete Garage works in standalone/PlayMode for hire, build, contract, own game, QA, release, patch/alternative and finance review. Scene does not drive simulation; capture a real screenshot and pass smoke checks before content expansion. |
| LD-E | Demo loop, content scope, standalone build, save separation and release evidence are checked; owner approval is required before scope expansion or publication. |
| LD-F | Calendar, all offices and portfolio work in one persistent company; HQ geometry/nominal fixtures pass; automation remains unavailable until its own gate. |
| LD-G | AI/robots are optional, use the same production/economy/save/office systems, create no free income, and do not force human replacement; freeze only after strategy balance checks. |
| LD-H | Content, accessibility, deterministic regression, performance, save recovery, Windows matrix, playtests and release handoff have evidence; release actions remain owner-authorized. |

Gate status must remain blocked if any mandatory criterion is unverified; compilation alone never passes a gate. Numerical examples and counts below are validation targets from the source backlog: reconcile them with current GameData and approved GDD/ADR, and resolve conflicts explicitly rather than silently changing the values.

- **Domain:** deterministic pure Core; валидация входа и no mutation on reject; invariant/overflow/range tests; сериализуемая state/registry version; нет повторных денег/времени и unrelated redesign.
- **Data:** stable IDs/references/units, идемпотентный import, все locale columns, актуальные schema/manifest, отсутствие silent fallback.
- **Gameplay view:** snapshot-driven mapping/cleanup; Animator/physics не управляют механикой; настройки и производительность не деградируют без измерения.
- **UI:** видимый control и reason для disabled state, одна primary action, localization, keyboard/focus/resize, нет click-through/raw key, stale preview отклоняется.
- **Release:** реальные standalone evidence, нет известных P0/P1, owner approval до публикации.

Отчёт по LD/T включает: status, changed files, AC `passed/failed/not-run`, фактические tests/command/exit code/log, ручные проверки с resolution/profile, ADR/GameData changes, blockers/risks и next eligible LD/T. Не заполнять результатами, которых не проверяли.

<a id="ui-ux"></a>

## UI/UX — UI001–UI115

UI-ID details the parent T/LD contracts and screen/component IDs in [UI/UX Design](06_UI_UX_DESIGN.md); route, focus and command ownership follow [ADR-002](ADR-002-steam-ui-contract.md). Use UI Toolkit, immutable snapshots and typed application commands; no second UI/session/localization framework, no gameplay rules in presenters, and no demo-only fake controls. Implemented interface components and assets are described in [CurrentState](CurrentState.md), [UIAssets](UIAssets.md) and [UIVisibility](UIVisibility.md).

| Gate | UI range | Parent gate | Result |
|---|---|---|---|
| U0 | UI001–006 | T068/069, LD047 | audit, contract, visibility, visual spike and assets |
| U1 | UI007–035 | T067–070, LD040/046–048 | design system, shell, input and 3D interaction |
| U2 | UI036–073 | T071–083, LD049–053 | projects, release, team, build, menu and settings |
| U3 | UI074–081 | T084–095, LD054–059 | market/events and demo UX gate |
| U4 | UI082–098 | T096–125, LD060–081 | full management, AI and robots |
| U5 | UI099–106 | T126–136, LD082–090 | full content/accessibility/localization |
| U6 | UI107–115 | T137–153, LD091–093 | regression, release and handoff |

### A — Foundation and audit

- [x] **UI001 (T068; LD047) — Audit UI sources and resources.** Inventory `OfficePreview`, panels/order board, UI/markers/camera, UXML/USS, assets, routes and tests; no production changes during the audit. Findings and actual verification are recorded in [CurrentState](CurrentState.md).
- [x] **UI002 (T068–069; LD047) — UI interaction contract.** [ADR-002](ADR-002-steam-ui-contract.md) fixes route, focus, draft and pause ownership; unresolved gameplay decisions remain explicit.
- [x] **UI003 (T089–090; LD056) — Feature visibility.** [UIVisibility](UIVisibility.md) maps S01–S39 to edition, era, catalog and eligibility; selector integration remains UI023/UI026/UI090.
- [x] **UI004 (T069; LD035/047) — Art-direction spike.** Review legacy/fixture/modal presentation, contrast and typography at 1280×720 and 1920×1080; historical PlayMode snapshot verification: 1/1 passed.
- [x] **UI005 (T138; LD047) — Baseline UI profiling.** Recorded 180-frame Editor PlayMode CPU/GC and hierarchy data ([CPU/GC summary](evidence/UI005/legacy-six-staff-summary.csv), [hierarchy summary](evidence/UI005/legacy-ui-hierarchy-summary.csv)); the trace is an Editor baseline, not a standalone Player performance claim. Historical verification: profiling test passed 1/1; full EditMode/PlayMode run had 142 passed, 0 failed and 3 capture-only skipped.
- [x] **UI006 (T061/069; LD035/038) — UI asset inventory.** [UIAssets](UIAssets.md) records current glyphs, bindings, licenses, fallbacks and missing prefab/thumbnail bindings.
- [x] **UI007 (T069; LD047) — Theme tokens.** Shared `Tokens.uss`/`Base.uss`, semantic states and the 1920×1080 reference; historical contrast and four-viewport PlayMode checks passed. The current theme is described in [UI/UX Design](06_UI_UX_DESIGN.md).
- [x] **UI008 (T069; LD047) — Button/IconButton.** Shared primary/secondary/destructive/compact/icon-only controls gate submissions on eligibility/busy state, expose reasons and accessible focus/name, and maintain one attach-safe click handler. Historical PlayMode checks passed for rebinding/action states and 1280×720/1920×1080 theme captures; screen-reader behavior remains in UI104.

### B — Design system and presentation infrastructure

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
- [ ] **UI055 (T076; LD042, PARTIAL) — Build catalog S18.** Categories/search/price/footprint/effects/locks from registry; all demo furniture reachable. Done: category filters with counts, furniture glyph cards with price/shortfall, footprint diagram, slot/power/effect chips, locked cards with localized era or chapter reason, glyphs on the floor plan. Remaining: search and the four unreachable demo items from LD042.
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

Run the relevant checks when each open UI task is implemented; capture real resolution/locale/build/version, logs and screenshots under the existing evidence convention. Report UI-ID, parent T/LD, status, changed files, AC results, command/exit code, evidence, remaining blockers and next eligible ID. Existing interface components and resources are described in [CurrentState](CurrentState.md), [UIAssets](UIAssets.md) and [UIVisibility](UIVisibility.md).