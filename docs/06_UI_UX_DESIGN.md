# RD Corporation: The Next Era — UI/UX Design Document

**Версия:** 1.0 · проектная спецификация для Windows/Steam · Unity UI Toolkit (UXML/USS/C#) · мышь и клавиатура.

**Связанные документы:** `01_GDD.md`, [Tasks.md — T/LD/UI backlog](Tasks.md#ui-ux), `04_LEVEL_DESIGN.md`, `GameData/*.csv`. Этот документ расширяет раздел 13 GDD и раздел 9 LDD, а не заменяет экономику. Все числа в примерах макетов иллюстративны; реальные цены, лимиты, сроки и оценки получает UI из registry/snapshot/forecast. Не переносить значения из макетов в gameplay. Новые UX-правила и visual tokens — предложения для утверждения. Ниже ID `Sxx` — экран/режим, `Cxx` — переиспользуемый компонент.

## 1. Референсы и направление

| Референс | Что изучить | Что применить | Чего не копировать |
|---|---|---|---|
| [Game Dev Tycoon](https://store.steampowered.com/app/239820/) · [скриншоты](https://steamdb.info/app/239820/screenshots/) | Диалог создания игры, этапы, показатели разработки, итог релиза | Короткий путь от идеи до релиза; понятный результат решений | Чужие иллюстрации, наборы слайдеров как скрытый тест правильных ответов (приоритеты этапов объясняются обзорами и историей выпусков, ADR-003) |
| [Mad Games Tycoon 2](https://store.steampowered.com/app/1342330/) · [скриншоты](https://steamdb.info/app/1342330/screenshots/) | Стройка, специализация рабочих зон, многочисленные управленческие окна | Инспектор ресурса, каталог мебели, очереди и блокеры | Множество равнозначных иконок, обязательное управление каждой комнатой |
| [City Game Studio](https://www.city-game-studio.com/) · [история UI](https://store.steampowered.com/news/posts/?appids=726840&enddate=1750429103&feed=steam_community_announcements) | Представление студий и рынка, развитие интерфейса и снижение микроменеджмента | Фильтруемые списки и исторические графики, уровень детализации по мере необходимости | Отдельная карта города, большой объём вкладок с первого часа |

Это качественные дизайн-ориентиры, а не измеренный UX-анализ конкурентов. Страницы и публичные описания использованы как справочные источники; скриншоты в проект не импортировать. Предпочтение — **Office cockpit**: дружелюбная оболочка над серьёзной симуляцией. В отличие от обычного бизнес-dashboard, офис остаётся живым и информативным, а не просто заставкой. В отличие от мобильного интерфейса, управление плотнее, клавиатурные сокращения и сортировка доступны всегда, большие панели не перекрывают сцену без необходимости.

Три обязательных ответа интерфейса: «Что происходит?», «Почему это происходит?», «Что я могу сделать?». Например: QA ждёт 2 недели → занят единственный QA-слот → открыть очередь или купить стенд. Каждая проблема содержит текст, severity, источник и рабочий deep link. Нет механики, доступной только через debug. Нет случайного списания из-за двойного клика. Никаких красных чисел без объяснения причины.

**Отличительная UI-функция — технологический след:** проект показывает закреплённые версии модулей, зависимые игры, последствия rush/рефакторинга, влияние ИИ на производительность и доверие. Одна и та же сущность доступна через Project, Games, Tech и Office без ручного поиска. Игрок видит последствия через связи, а не абстрактный рейтинг компании.

## 2. Информационная архитектура

```
Main menu → New game / Load → Office shell
                              ├─ Projects → Contracts / Active / Create → Wizard → Production → Release
                              ├─ Games → Library → Product → Reviews / Sales / Support / IP
                              ├─ Team → Staff / Candidates / Training / Teams → Employee
                              ├─ Build → Catalog / Inventory / Offices → Placement / Relocation
                              ├─ Tech → Research / Engine / Versions / Dependencies
                              ├─ Market → Trends / Platforms / Rivals / Publishers
                              ├─ Finance → Overview / Ledger / Forecast / Debt
                              ├─ News → Feed / Decisions / History → Event
                              └─ Automation (Tech subtab) → Policies / Compute / Robots
Pause menu → Resume / Save / Load / Settings / Main menu / Exit
```

Семь главных вкладок Projects, Games, Team, Build, Tech, Market, Finance. News — отдельная постоянная кнопка HUD; Market имеет ссылку на тот же inbox. Automation — под Tech, не восьмая обязательная вкладка. Era/Goals — карточка из HUD. Смысл: максимум семь основных разделов, возможность вернуться к офису. В каждом — не более 4–5 основных subtabs, детали в инспекторе. Не открывать плавающие окна на свободное перетаскивание; один основной workspace, один выбранный объект, стек только для кратких modal/drawer.

| ID | Экран | Представление | Демо / 1.0 |
|---|---|---|---|
| S01–S04 | Main, New, Load, Pause | fullscreen / modal | оба |
| S05 | Office/HUD | shell | оба |
| S06–S09 | Contracts, Active, Wizard, Production | drawer / workspace | оба |
| S10–S13 | Release, Games, Product, IP | workspace / detail | IP позднее |
| S14–S17 | Team, Employee, Hiring, Training/Teams | workspace / inspector | команды позднее |
| S18–S20 | Build, Furniture, Offices/Relocation | build mode / inspector | переезд позднее |
| S21–S22 | Tech/Research, Engine/Dependencies | workspace | оба, лицензии позднее |
| S23–S25 | Market, Platform/Rivals, Marketing/Publisher | workspace | расширение позднее |
| S26–S27 | Finance, Ledger/Forecast | workspace | оба |
| S28–S30 | News, Event, Era/Goals | drawer / modal | оба |
| S31–S33 | AI, Compute, Robots | workspace / inspector | только после unlock/full |
| S34–S38 | Settings, Tutorial, Achievements, Finale/Demo end, Credits | modal / workspace / overlay | достижения/финал полная |
| S39 | Loading/Error/Recovery | blocking overlay | оба |

Locked content: если GDD позволяет тизер, один preview в соответствующем разделе с причиной и эпохой. Не выводить десятки disabled rows в демо. В демо не обещать покупку Loft, которой нет в scope. Feature flags только из build config/feature service, не scattered `if demo` в кнопках. Названия сущностей, ограничения и требования из каталога.

## 3. Layout: оболочка и масштабирование

Макет в логических единицах, reference 1920×1080, базовый масштаб 1.0; измерять фактическое `resolvedStyle`/доступное пространство после UI scale. Предлагаемая сетка 8 px (4 для компактных элементов), внешние отступы 16. HUD 64, bottom navigation 64, context inspector 304–352, right drawer 360–440, workspace до 1440 шириной; это диапазоны, а не фиксированная высота для всех языков. Центр не растягивать по ширине текста. Не рассчитывать позицию мыши вручную из 1920×1080 без panel coordinate conversion.

```
┌─────────────────────────────────────────────────────────────────────────────┐
│ RD  6 000 cr  Δ/мес  -950  |  2015 W03 · Indie  | Rep  2/2  | ! 2  ✉ 1  ⏸ 1× 2× 4× ⚙ │
├───────────────┬─────────────────────────────────────────────┬───────────────┤
│ INSPECTOR     │                                             │ PROJECTS      │
│ Иван · Dev    │                3D OFFICE                    │ Current       │
│ Assigned      │  [worker status]        [QA: queue 1]       │ Project A     │
│ Skill · 2     │                                             │ ▰▰▰▱ 72%      │
│ Work desk     │                                             │ QA busy →     │
│ Focus camera  │                        [Grid][Zoom][Rotate] │ [Open queue]  │
├───────────────┴─────────────────────────────────────────────┴───────────────┤
│ Projects      Games      Team      Build      Tech      Market      Finance │
└─────────────────────────────────────────────────────────────────────────────┘
```

Сценический режим по умолчанию: нет инспектора до выбора; правый drawer по запросу, повторное нажатие активного tab может закрыть drawer, workspace имеет явную кнопку Office/back. В 1080p оставить не менее 50% ширины в офисном режиме при возможности; при двух панелях не менее ~40%, иначе свернуть левую. Внутренние таблицы — широкий workspace поверх центра, HUD и bottom сохраняются. Не уменьшать 3D viewport за счёт UI, не меняя raycast mapping и framing; выбор camera rect или overlay safe-region согласовать с LD040 и протестировать.

| Доступная логическая ширина | Поведение |
|---|---|
| >=1600 | HUD в одну строку; левый inspector + правый drawer по запросу; широкие таблицы |
| 1200–1599 | Один drawer за раз, компактные карточки, второстепенные метрики в tooltip/expand |
| <1200 | HUD в две строки при необходимости; workspace занимает центр, side inspector как sheet; таблица с фиксированной ключевой колонкой или row detail, не микрошрифт |

Тесты 1280×720, 1600×900, 1920×1080, 2560×1440, 3440×1440; window resize, 125/150% OS DPI. Для `OfficePreview` выбран `ConstantPixelSize`: landscape reference 1920×1080 с base scale 1.0, portrait reference 400×720; авто-scale вычисляется по меньшей стороне viewport и clamp-ится в диапазон 1.0–1.5. Ниже reference текст не уменьшается — 720p требует reflow/scroll, важные actions остаются видны. Пользовательские варианты 85/100/115/130/150% пока остаются гипотезой. Если комбинация не поддержана — явный clamp с объяснением, не обрезать молча. На ultrawide center office шире, модальные окна ограничены 640–960, текстовые строки ~70–90 символов. Сцена не получает input, если pointer находится в интерактивной UI-зоне; пустые декоративные контейнеры/markers пропускают события только если это задумано. Full workspace блокирует scene input целиком. Смена viewport и hotkey focus не меняют simulation state.

### Варианты раскладки

```
WORKSPACE: [HUD]
[Title / breadcrumbs] [Filter/Search] [Primary action]
[Master list ~35%] [Details / tabs / graph ~65%]
[Bottom nav]  [Office / Back]

BUILD: [HUD] [Inspector / collapsed] [3D + ghost] [cost and validation]
[Catalog horizontal or drawer: categories / search / items]
[Rotate R] [Confirm] [Cancel Esc]    [Bottom nav stays reachable]

MODAL: [dim layer blocking input] [title + close]
[reason + affected entities + cost/risk] [Cancel] [Confirm]
```

Не использовать fullscreen для каждого hire/review: длинные страницы требуют фильтра и сравнения, короткий выбор — drawer, необратимое решение — modal. Max 1 interactive modal; приоритет fatal/save error > confirm > informational. Очередь событий видна в inbox, не stacked popups.

## 4. Visual language — «Дневная студия»

### Целевой стиль (2026-12-22)

Владелец выбрал вариант А из [макетов](https://claude.ai/artifact/Pm8Cd5Gp5KR7o8QCwgscy5) с полным набором управления студией. Он заменяет «Warm studio». Цифры в макетах условные.

- **Сцена** на весь экран, вокруг зелёный двор. Панели белые, радиус 20–22 px, мягкая нижняя тень, без рамок.
- **HUD:** слева студия, деньги и фанаты; по центру до трёх проектов и показатели выбранного; справа неделя, время суток, пауза и скорости.
- **Док:** Игры, Команда, Стройка, «Новая игра», Техно, Рынок, Финансы. Проекты в работе входят в «Игры» (уточняет ADR-002). Разделы открываются на весь экран, док остаётся.
- **Сложность растёт со студией:** список отделов появляется с первой комнатой, вкладки проектов — со вторым проектом.
- **День и вечер:** цикл меняет свет, окна, лампы и огни города. Панели всегда светлые. Цикл не влияет на симуляцию, привязан к активному времени и отключается в настройках.
- **Цвета:** текст #22342A / #54665B, главное действие #C8431A, выбрано и успех #1F6B45, технологии #2468B4, подача и исследования #8A4BC0, риск #B3283B, деньги #8A5A00, двор #DCEDD2, разделители #E6EBE4.
- **Шрифт:** Rubik (OFL, есть кириллица); CJK fallback — по правилу ниже.

### Текущая реализация

Тема и оболочка сделаны в T199: белые карточки, Rubik, HUD с карточкой самого срочного заказа. Кадровая панель справа и текущий док остаются до T070–T078 и T182; двор и вечер — T202/T203. Жанр тот же, образ свой: без копирования чужих экранов, логотипов и иллюстраций.

Принципы:
- **Сцена — главный экран.** Clear color камеры = фон окружения текущего офиса (`OfficeSurroundingsRegistry.Backdrop`); колонка панели и полоса дока окрашиваются тем же цветом из `OfficePreview.ApplyBackdrop`, без офиса — `--backdrop`. Прозрачна только область viewport, потому что камера рисует лишь свой rect.
- **У каждого офиса своё окружение** из имеющихся паков Kenney City Kit (Commercial/Industrial): гараж — промзона с контейнерами, трубами и водонапорной башней; loft — торговая улица с маркизами и зонтиками; studio — парк и бизнес-квартал; HQ — небоскрёбы, ветряк и солнечные панели. Окружение собирает `Tools/RD Corporation/Build Office Surroundings` (`OfficeSurroundingsBuilder`) в `Art/Offices/Surroundings/<officeId>.prefab`; оно лежит вне сетки, без коллайдеров и не влияет на геймплей. Пополнение — новым рецептом в билдере, валидация — `OfficeSurroundingsTests`.
- **Белые карточки.** HUD, док, панель и подсказка обучения — радиус 20–22 px и мягкая нижняя кромка `--shade`, без рамок. Выбранная вкладка светло-зелёная, главная кнопка терракотовая.
- **Цвет кодирует смысл.** Терракотовый — главное действие, зелёный — выбранное и успех, янтарный — деньги и предупреждения, синий — прогресс и подсказки, красный — риск и потери, фиолетовый — исследование и эффекты мебели.
- **Пузыри над сотрудниками.** Белый пузырь с хвостиком: цветная иконка этапа (Research фиолетовый, Development голубой, Testing зелёный, Rework красный, Support/Platform янтарный/синий), подпись и полоска прогресса текущего заказа. Сделанная работа всплывает «+N» над пузырём (1 очко = 500 единиц работы, не чаще раза в 0.9 с); reduced motion отключает всплытие. Чистая презентация: в симуляцию не пишет.

| Token (OfficePreview.uss) | HEX | Использование |
|---|---|---|
| `--backdrop` | #DCEDD2 | фон по умолчанию; у офиса с окружением — цвет из билдера |
| `--chrome` / `--chrome-chip` / `--shade` | #FFFFFF / #EEF3EC / rgba(34,52,42,.14) | HUD и док, плашки, нижняя кромка |
| `--paper` / `--card` | #FFFFFF / #FFFFFF | панель, карточки |
| `--line` / `--line-dark` | #E6EBE4 / #D3DDD1 | разделители, кромка карточки |
| `--ink` / `--ink-2` / `--ink-3` | #22342A / #54665B / #5E7064 | основной, вспомогательный, подписи |
| `--primary` / `--rd-color-primary` | #C8431A | главное действие |
| `--green` / `--blue` / `--violet` | #1F6B45 / #2468B4 / #8A4BC0 | выбранное и успех / прогресс / исследование |
| `--amber` / `--money` / `--coral` | #D99A1E / #8A5A00 / #B3283B | предупреждение / деньги / риск |

Контраст проверять для фактических комбинаций: обычный текст цель >=4.5:1, крупный текст и значимые границы >=3:1, включая hover/disabled/графики. Не применять `opacity: .4` ко всей карточке: причина блокировки должна читаться. Цвет + знак + подпись. Графики различать линиями/маркерами/легендой. Одна icon family: собственные 64 px glyph PNG из `Tools/Generate-UiIcons.py`, белая заливка с tint. Не смешивать emoji, реалистичные изображения и outline в функциональном UI. Все иконки без текста имеют tooltip.

Следующие шаги языка (не реализованы): окно релиза с оценками, контекстное меню по клику на пол, мягкий ambient occlusion и вечерний свет по эпохам. Каждый шаг проверяется снапшотами EN/RU 1280×720, 1920×1080 и 400×720.

**Типографика:** один sans (проверить Noto Sans или уже имеющийся лицензированный шрифт; CJK fallback Noto Sans CJK соответствующей локали, не включать без лицензий/размеров). H1 28–32, H2 22–24, body 16, compact 14, secondary 13–14, KPI 22–28, tooltip 14–16. На 720p не использовать микротекст меньше ~12 физических px для важных данных. Tabular digits если шрифт поддерживает, иначе выравнивание справа и стабильная ширина. Wrap длинных локализованных строк; не превращать заголовки в caps. Имена пользователя/игр не переводятся, безопасно экранируются от rich text. Шрифт, atlas/fallback и лицензии проверяются в Unity; конкретный API по installed version.

**Компоненты:** радиусы 6/10/14, высота обычной кнопки 36–40, primary 44, compact 32 (не ниже 28 для некритичного desktop action), focus visible; gaps 4/8/12/16/24/32. Shadow слабая только у drawer/modal. Motion 100–180 ms для кнопок, 160–220 ms для panel; reduced motion отключает декоративные переходы/пульсации, не скрывает итог. Critical indicator статический до устранения; release celebration один раз по ID, без блокирующего экрана и громкого повторения. Состояния default/hover/focus/pressed/disabled/busy/selected/error/locked, каждый визуально и семантически различим.

## 5. Компонентная библиотека (UXML/USS)

| ID | Компонент | Контракт и правила |
|---|---|---|
| C01 | Button | label/icon/variant/command eligibility, loading, disabled reason; одна primary на контекст, destructive отдельно |
| C02 | IconButton | tooltip + focus, hit area, checked/pressed, disabled reason |
| C03 | Tab/Segment | selected ID, arrow navigation по выбранному паттерну, unlock badge, no command |
| C04 | KPI | label,value,unit,delta,period, tooltip источник; неизвестное «—» |
| C05 | StatusChip | semantic state, icon, text, optional link; не заменяет причину |
| C06 | Progress | completed/required + percent, stalled state, ETA отдельно, no misleading 100% on QA-ready |
| C07 | EntityCard | stable ID, title, subtitle, 1–3 stats, status, selection, primary optional |
| C08 | DataRow/List | stable ID, sort/filter, empty/no matches, bind/unbind callbacks, keyboard select |
| C09 | Search/FilterBar | search reset, category, sort direction, count/total; состояние per route |
| C10 | Inspector | selected entity, action group, related links, focus office; missing entity state |
| C11 | Tooltip/Help | plain-language, formula factors, delay ~400 ms, focus access, viewport clamp, close on modal |
| C12 | ConfirmDialog | cost, impacted entities, irreversible flags, explicit confirm/cancel, focus restore |
| C13 | Toast/Notice | dedupe key, severity, message, optional deep link; no game-state command by expiry |
| C14 | Chart | title, axes/units, period, legend, hover/focus value, empty state/table alternative |
| C15 | ForecastBreakdown | snapshot revision, min/max or exact, costs, assumptions, missing reason, before/after |
| C16 | FormField | label, hint, validation, required, input focus, localized errors, safe paste |
| C17 | WizardStepper | step, draft validity, previous/next, final review, no payment until commit |
| C18 | SplitPane/Drawer | width bounds, scroll independent, safe focus, restore selection |
| C19 | Timeline | weeks, phase segments, milestones, deadline, current marker, text alternative |
| C20 | WorldMarker | target ID, status, click-through policy, depth/overlap/offscreen hiding |
| C21 | Empty/Error/Loading | contextual description, next action/retry, no fake zero, skeleton optional reduced motion |
| C22 | ResourceMeter | capacity/used/reserved, unit, deficit, related action; distinguish soft vs hard limit |
| C23 | Price/CostSummary | immediate vs monthly, budget before/after, wages separate, negative forecast warning |
| C24 | GameCover | deterministic genre motif/color/name, fallback, owned/licensed visuals, no real logos |
| C25 | KeyboardHint | display actual binding (not hardcoded `R` after remap), no intercepted key in inputs |
| C26 | EvidenceList | chronological ledger/notice, exact amounts, source link if exists, archived fallback |

Никакого gameplay в custom controls: принимать immutable display model, выдавать intent с ID. USS semantic classes `.rd-button--primary`, `.rd-state--warning`, `.rd-panel`, `.rd-kpi`; токены в `Tokens.uss`, base styles и screen override минимальны. Реализацию USS variables и text rendering проверить на текущем редакторе; fallback на сгенерированный USS, если нужная возможность не поддерживается. Не тянуть UI framework/npm, не использовать HTML в runtime. Одна библиотека + UXML templates; preview gallery для всех состояний и длинных текстов. Не смешивать произвольно uGUI/IMGUI с UI Toolkit.

## 6. Общий контракт экранов и команд

Каждый экран имеет title, purpose, primary action или read-only, источник, states loading/empty/error/locked/ready/busy, путь back, keyboard focus, локализацию. Данные: snapshot immutable по revision, selectors/presenters отображают значения. Command возвращает success/rejected (reason key + args + entity), persistence error отдельно; команда валидируется повторно в Core. Пока command pending, блокируется повтор именно этого action; display optimistic только для UI draft (не деньги/релиз/сотрудники). При отказе не закрывать форму и не терять введённое. При stale forecast показать обновлённый прогноз; если материальные условия изменились, подтвердить заново. Никакого молчаливого автоподтверждения. Навигация и фильтры не запускают команды.

Общие поля всех карточек: имя, stable target ID (не выводить ID игроку), состояние с текстом, критические факты, `Why?`, действие. Источники формул — Core/forecast и GameData, не USS/C#. `N/A` отличается от 0, `forecast range` отличается от `actual`, weekly/monthly/lifetime в подписи. Все связи переходят через `Route(ScreenId, EntityId?, Subtab?, Filter?)`; если цель удалена, перейти к списку с объяснением и не выбирать произвольную другую сущность.

## 7. Спецификации экранов

### S01–S04: вход, сохранения, меню паузы

**S01 Main:** логотип, живой/статичный miniature backdrop (не запускает симуляцию), Continue только при валидном последнем слоте, New Game, Load, Settings, Credits, Exit. Версия и demo/full mark в footer. При отсутствии сейвов New основной; corrupted Continue → recovery UI, не reset. Esc закрывает дочерний экран. Menu фон не интерактивен.

**S02 New:** имя студии (правила Core), difficulty Relaxed/Standard с краткими различиями из difficulties.csv, optional seed раскрывается в Advanced, выбор языка через Settings. Preview стартового офиса, денег, команды; `Create company` после проверки имени и слота. Не вводить аватар/цвет компании как обязательную новую механику. При занятом слоте — отдельное подтверждение overwrite с именем и датой; если сохранение не удалось, старое остаётся.

**S03 Load:** строки slot: company, epoch/week, cash, last save, playtime (если доступно), version/demo/full, health. Selected preview, Load, Delete с confirmation, recover backup, несовместимость с reason. Loading state и retry, пустой список CTA New. Количество слотов/импорт согласовать с persistence, UI не придумывает лимит. Сортировка last played, stable identity.

**S04 Pause:** Resume, Save, Load, Settings, Main menu, Exit. Меню блокирует время независимо от user speed; сохраняет намерение скорости для возврата. Exit/Main menu с dirty/save failure dialog: retry/return/exit without saving только явным действием. Настройки не отменяют pause при выходе. Steam overlay/focus lost policy проверяется отдельно.

### S05: Office shell и HUD

HUD слева направо: cash (exact + currency), net last settled month (не прогноз), week/year/era, reputation, free/total humans (robots separate when available), blocking alerts, unread decisions, pause/1×/2×/4×, settings. Клик cash → Finance, era → S30, staff → S14, warning → prioritized list, inbox → S28. Debt only when >0 (label); runaway low cash alert по Core. Краткое число `6.0k` только если tooltip exact и locale-aware; cash при покупке всегда exact. Выбранная скорость видна даже при auto-pause: `Paused: decision • resume 2×`. Этап проекта и next action доступны в drawer; вкладки показывают actionable count, а не число всех сущностей. Office idle без проекта → CTA Contract/New game. Marker выбранного сотрудника/QA/робота; focus camera не назначает работу. Overlay buttons grid/routes/comfort/power mutually understandable; power only if feature available. Клик пустого места снимает selection без сброса draft.

### S06: Contracts

Source `contracts.csv`, `contract_tech.csv`, current offers. Toolbar `Available | Active | History`, filter reward/deadline/risk, sort. Cards: client/name, reward + advance, deadline week, WU by stage, requirements, reused tech, quality minimum, expected support, forecast with risk. Detail: cash before/after, workers, estimated finishing week, overdue/refund rules from Core. Accept opens allocation/confirm if needed; cancel active shows refund, debt and effects; expired offer removed with reason. Rescue offer only when valid, highlight as recovery not free money. No offer → next refresh week or eligibility reason. Contracts and owned games distinct in list.

### S07: Active projects

Master list grouped `Working / Waiting / Ready / Finished`; row name, type, team, priority, stage, progress, ETA, deadline, blocker. Detail select; `New game` primary if allowed, contracts separate. Drag reordering optional post-release; MVP explicit priority buttons/dropdown with forecast impact. No project → create/contract. `QA queue` filter includes stage blockers and resource count; click opens S09 or Build. If project removed while viewed, retain history if available, else safe list. `Pause project` only if domain supports; do not confuse simulation pause. Sorting not changing actual priority.

### S08: Game creation wizard — four steps

```
[1 Idea]──[2 Scope & platform]──[3 Technology & team]──[4 Review]
left: fields / choices                right: draft summary + risks
bottom: Cancel | Back                       Next / Start project
```

1. **Idea**: title (manual + suggested names), genre, topic, audience. Catalog cards show icon, name, brief description, discovery history for combinations player tested. Do not reveal raw fit matrix if GDD discovery hides it. Changing genre retains compatible choices or shows validation; no silent reset. 2. **Scope & platform**: size, platform, price, gameplay/technology/presentation priorities. Explain scope and tradeoffs, base WU, recommended team, license requirements and price. Priority allocation rule read from domain/config; if total must be fixed, show remaining points and validation (do not invent distribution). 3. **Technology & team**: engine/module versions, reuse, available team, marketing draft if unlocked, AI policy if unlocked; dependencies and compatibility warnings, no future mechanic in demo. 4. **Review**: name/genre/audience/platform, exact upfront cost, estimated monthly costs, WU and time range, likely support, fit evidence, requirements, selected versions and AI policy, blockers. `Start development` one action; no charging on Next/Back. Preserve draft across page navigation and overlays within session; discard on explicit cancel/new company, draft persistence across application restart out of scope unless roadmap adds it. If cash/tech change during drafting, invalidate forecast and recalc, not delete fields. Keyboard Enter submits only explicit step CTA when appropriate; text Enter does not accidentally start. No auto-fill hidden decisions; defaults documented and visible.

### S09: Production detail

Header with product/project, stage, team, priority, actual progress; timeline Concept → Production (code/art parallel) → QA → Ready → Released, rework visible. Work packages: assigned role/person, WU actual/remaining, rate, ETA/blocked, slot. Right `Next decision`: assign, open Build, rework, QA review, release. `Why ETA` shows rate, equipment, fatigue/motivation and other domain factors (not approximate in UI). Rush/scope-change/cancel allowed only by command eligibility; warning cost, change in quality/debt, affected work. Paused/blocked not identical. Release button only Ready or legal rush; release confirmation with known bugs, stability, expected risk, no guarantee of exact rating. When phase progresses while viewing, selected entity remains, focus safe. QA has resource count, queue priority and assignment, clear difference no station vs busy vs no worker. If no forecast (blocked), show reason and actionable link instead of endless timer.

### S10: Release results

One result per product release ID from stored result, no recalculation/re-roll on reopen. Header cover/name/platform/version; large overall review score with scale (domain range), 4 breakdown metrics Design/Tech/Art/Stability with factors and text, known bugs/tech debt; review snippets from `review_comments.csv` and actual triggers; revenue only actual paid, initial forecast clearly labeled. Buttons Open product, Plan patch if eligible, Back to office; no forced patch. Celebration optional once, no modal auto-close. Rating alone not proof of profit; show next expected settlement. At multiple releases queue result summaries in inbox, not multiple modal stack. Reopen from Games/history anytime, no replay reward/SFX.

### S11–S13: Games library, product detail and IP

**S11:** cover list/grid toggle (one default, optional second after profiling), sort latest/score/revenue/support, filter active/archived/IP. Cards title/platform/era, weekly copies, lifetime net, review score, known bugs, support status. No products CTA create. Deterministic cover design from title/genre/palette (not real generated game art). **S12:** detail tabs Overview / Sales / Reviews / Support (IP link). Top current and lifetime actual values; Sales chart week x-axis, copies or credits toggle, legend and table fallback, no zero padding before release. Review factors and history, not raw hidden future fits. Support backlog, pinned modules, patches and impact. Archive shows effects on sales/support per Core; no deletion of financial history. **S13:** franchise view child products, fan base, previous genre/tech, sequel/DLC/port preview. Launches same wizard prefilled with permitted fields, parent relationship and compatibility shown. Marketing and publisher references visible. Locked full-only actions not enabled in demo. No plot editor or artwork editor.

### S14–S17: workforce

**S14 Team:** rows portrait/initials/name, role, levels, salary/month, assignment, motivation/fatigue, desk, blockers; filter role/team/idle/training, sort salary/skill, counts and payroll footer; actions hire, assign, open training. Avoid repeated status popups. **S15 Employee inspector:** name, role/trait description, experience and skills, current task, desk/zone, rate breakdown, motivation/fatigue (only mechanics actually simulated), camera focus, assign/clear/rest/train if allowed, dismiss with warning. Fire confirmation shows task reassignment, desk free, payroll impact and any contractual costs. If employee gone, selection clears. **S16 Hiring:** candidate cards skill/trait/salary/fee/availability, room/desk affordability, before/after payroll, filter role. Hire disabled reason deep links Build/Finance; no reroll by reopening. Candidate expiry from Core. **S17 Training & Teams:** course, target level, cost, duration, employee busy, projected benefit; training queue; later 1–3 teams, producer automation and reserve support, priority policy, assign/unassign with predicted conflicts. One employee cannot be in two simultaneous packages; show task displaced. No manual walking/minigames. Candidate names and localization follow data; personal names not translated unless explicit name data.

### S18–S20: construction and relocation

**S18 Build:** enter from nav or blocker filter. Category `Work / QA / Comfort / Training / Infrastructure / Decor`, search, available/locked, card icon/price/footprint/access/capacity/power/bonus. Select → ghost, footprint and approach cells, route preview, rotation step 90°, cost and before/after effects from placement preview. `LMB confirm` valid only; invalid reason above cursor + panel, keyboard grid cursor/buttons alternative, Esc cancel ghost first, then build. RMB optional cancel only if consistent with camera; don't bind RMB conflicting pan. Ghost movement is presentation, no cost. Commit exact selected ID/rotation/cell, reject stale plan, preserve ghost on failure. Repeat-placement only explicit toggle (default off). **S19 Furniture inspector:** item name, occupied/reserved/capacity, bonuses with source and range, workers, maintenance/power; Move/Store/Sell (refund exact), restrictions in-use/access. Undo only if domain transactional support and latest operation still reversible; don't fake by reverse command. Inventory count/IDs, place from storage without second charge, missing prefab falls back visual but release validation fails. **S20 Offices:** current vs target table dimensions/capacity/power/rent/price/requirements, compare 4 catalog offices; demo preview Loft no purchase. Relocation wizard draft target → inventory and employee impact → ghost plan validation → final costs/rent/blocked work → confirm once. Cancel no state/cash change. Invalid smaller office explains unassigned desks/capacity and affected agents; no silent firing. After commit camera fit + one scene rebuild, inventory preserved, nav history sane. LDD provides coordinates and BFS checks; UI is not authority.

### S21–S22: technology/engine — distinguishing interface

**S21 Tech:** group list (not expensive interactive node graph required), research status Locked/Available/Researching/Owned, cost/WU, requirements and missing tech, supported platforms, benefit and support burden; Research/Cancel if implemented. Search/group by era. `Why locked` navigates prerequisite. `Research complete` notice links version card. **S22 Engine:** selected engine/module list version/compatibility/debt, released games pinned to versions, migration/refactor queue. Dependency view as master/detail list: module version → dependent products (and vice versa); optional simple SVG-like arrows implemented with UI Toolkit drawing only later, no dependency on graph package. Before upgrade show new version vs existing pinned, debt reduction, expected WU and compatibility, migration list with per-product target. No auto-migration. Engine license offers/income/support full-only. Tech debt color plus number; exact version e.g. `v2`, old still in use not labeled obsolete if supported. Link from production or support directly to affected module and back. No raw enum/string ID.

### S23–S25: market, platform, competitors, marketing and publishing

**S23 Market trends:** week/era, demand index by genre/theme where available, up/down with period, historical chart and filters, platform market summary, saturation/recent competitor releases, forecast caveat. Not stock ticker/live internet. Trend chart uses bounded history and no fabricated forecasts; seeded market unaffected by opening panel. **S24 Platform/rivals:** platform name, audience, fee/license, support/compatibility, current trend, unlock reason; competitor list fictional studio, recent releases and market impact from abstract model. No simulated rival offices. **S25 Marketing/Publisher:** campaign cost/duration and predicted reach ranges, select product, immediate/ongoing fees, confirm; publisher advance/share/deadline/constraints with before/after cash, cancellation consequences; current commitments and expiry. No action without product/valid budget. Demo only supported subset; do not implement new mechanics to fill empty tabs. All terms from marketing_campaigns/publisher_offers and domain instance.

### S26–S27: finance

**S26 Overview:** cash, last settled monthly receipts/expenses/net, debt, next expenses, runway in months with assumptions (if net positive, not finite number); risk panel and next actions; Income/Expenses breakdown (contracts, sales, fees, payroll, rent, compute, robot upkeep etc. only categories in ledger). Toggle periods last 4/12/48 weeks or domain-supported buckets; no chart if insufficient history, accessible values. **S27 Ledger/Forecast:** transaction rows date/week, source, category, signed credits, target link, running balance only if actual authoritative data supports it; filter and total for selected period. Forecast next month: expected receipts range, committed fixed charges, debt repayments, cash before/after, assumptions; no mixing gross sales with net payout. Ledger totals reconcile with Core, even trimmed archive (display window and opening balance if available). No export required for 1.0; no editable numbers. Recovery links contract/rescue/budget/office where valid, not fabricated loan mechanic.

### S28–S30: news, decisions, era

**S28 Inbox:** `News | Decisions (n) | History`, filter severity/era/unread, card category, week, title, summary, target. News read status separate from event resolution. Decisions remain pending until valid choice or expiry (default explicit). Up to configured 2 open decisions from balance. `Mark read` does not resolve event; historical result stores chosen option/effects. Batch notifications aggregate per week and severity. **S29 Event:** title, body, target and deadline week, choices with localized label, cost, exact effects/duration if known, risk, disabled reason, default badge and expiry consequence; selected choice preview then confirm if significant. Multiple pending events use inbox, no overlapping modal. Core decides target validity/expiry and idempotency; UI stale event → refresh outcome, not reapply. Auto-pause optional only for configured critical events, respecting prior pause/speed; resume explicit. **S30 Era/Goals:** current timeline and next boundary, active goals and progress, newly unlocked features and required conditions, why transition occurred; no forced robot/AI. Future era teaser no buy actions; demo cap and milestone message. Goal list from era_goals.csv and authoritative progress; no progress double-count from UI.

### S31–S33: automation late game

**S31 AI policy:** project-level Human-only / Assisted / Automated, eligible packages, saved WU and human review work, compute cost/capacity, expected debt/bugs/originality/trust from preview, immutable committed policy rules. Compare alternatives on same snapshot, no mandatory upgrade. Human-only shows zero AI consumption and no shame/disabled progress. Disclosure simulated rule only, no external API. **S32 Compute:** cloud/local source, available/used/reserved, recurring cost and power, allocation priority, server/Build link, outage status and affected projects. Buy/subscribe/cancel with before/after recurring and impact, not real billing. **S33 Robots:** catalog and owned tabs; type, cost/upkeep, condition, charge, current work, compute/power/dock, maintenance ETA; eligibility by task, blocked reasons and repair/deactivate/sell confirms; camera focus and resource meter; aggregate 30 humans +12 robots target, not 42 humans. Charge/repair state visible and manual alternative, never assume all robots active. Separate physical agents from compute units; figures read from Core and robots/compute_sources/ai_task_rules. No AI API keys/settings in game.

### S34–S39: system screens

**S34 Settings:** Graphics (resolution/window/fullscreen, quality, apply/revert timer ~15 sec proposal using real time), Interface (scale, language, reduced motion, auto-pause, tooltip delay optional), Audio (master/music/SFX), Controls (bindings/conflicts/reset). Apply settings safely, separate profile, immediate preview for reversible audio/scale, language rerender preserves route/draft/selection. Resolution failure rollback. Defaults per category with confirmation where needed. Settings from main/pause; no gameplay mutation. **S35 Tutorial:** state-driven contextual strip near relevant controls; step text, why, optional highlight/arrow, Skip/Replay, alternative valid action counts via predicate. No mandatory pointer lock, no hidden timing trap. Reopen help. **S36 Achievements:** list unlocked/locked progress if actual tracked, no fake Steam achievement before local milestone, offline adapter optional; 15 entries from catalog. **S37 Demo end/finale:** read-only summary of products, fans, net, retained staff, tech, automation and legacy where implemented; Continue sandbox only full/allowed demo scope, Exit/menu, wishlist link explicit only (no automatic browser). Read history before exit, no progression past cap. **S38 Credits:** contributors/assets/license attribution, game version, accessible back. **S39 Loading/recovery:** truthful phases, no fake percent; retry/backup/return; save failure not treated as success; no silent reset. Error messages localized without exposing internal exception details; optional copy diagnostic ID if implemented. Fatal error keeps prior valid save, log technical error separately.

## 8. Пользовательские сценарии (end-to-end)

| Flow | Путь | Успех | Failure/Recovery |
|---|---|---|---|
| F01 Новая компания | S01→02→05→35 | старт с корректным слотом, обучение и пауза | имя invalid, отказ записи сохраняет старый слот |
| F02 Первый контракт | 05→06→07→09→10 | виден ETA, назначение, аванс, итог | нет рабочего места/QA → Build/Team и возврат |
| F03 Создать игру | 07→08 шаги 1–4→09 | бюджет списан один раз, recipe закреплён | недостаточно cash/tech, stale forecast, draft сохранён |
| F04 QA bottleneck | marker/alert→09→18→09 | виден источник и исправление | ghost invalid, reject с причиной, ни одной лишней покупки |
| F05 Выпуск и поддержка | 09→10→12→patch wizard | результат сохраняется, график затем реальные продажи | известные баги, rework, приоритет, нет повторной награды |
| F06 Найм | 14→16→18 (если нужен стол)→16→15 | сотрудник назначен, payroll новый | кандидат исчез, лимит/cash, повторная валидация |
| F07 Upgrade engine | 12→22→21/refactor→22→12 | pinned версия не меняется без миграции | несовместимая версия, блокер research/QA |
| F08 Relocation | 18→20→draft→confirm→05 | inventory/люди/проекты сохранены, camera fit | cancel, invalid capacity, save fail |
| F09 Cash crisis | HUD→26→27→06 | прогноз объясняет причину, rescue при valid | no viable action → объяснить ограничение, передать Core issue |
| F10 Event | HUD→28→29→28 history | выбранный вариант/эффекты видны | expiry, stale target, auto-pause сохраняет user pause |
| F11 AI decision | 08/09→31→32/18→31 | сравнить политики и выбрать human-only или assisted | недостаточно compute/review, возврат без потери draft |
| F12 Robot repair | marker→33→18→33 | причина idle и решение, ресурс обновлён | нет dock/power/cash, deactivation при legal |
| F13 Настройки | Esc→04→34→resume | scale/language/keybind сохраняют контекст | resolution rollback, отмена, конфликт клавиш |
| F14 Загрузка | 01→03→39→05 | загружено нужное, время не прошло офлайн | damaged → backup/return, никаких silent reset |
| F15 Demo end | 30→37→12/27→menu | итог можно прочесть, cap соблюдён | никаких full-only действий, wishlist только explicit |
| F16 Full finale | 30→37→05 | continue sandbox, goals/results snapshot | не пересчитывать award при reopen |

### Первый час: информационная нагрузка

0–3 мин: только cash, календарь, time controls, contracts и подсказка; остальные вкладки доступны согласно scope, но не мигают. 3–8: contract stage, blocker, release. 8–15: wizard и финансовый preview. 15–25: reviews и sales/patch; отличие actual от forecast. 25–35: Team/Build/Tech, рынок/новости. 35–45: итог демо по milestone; не принуждать к одной оптимальной расстановке. Это цели GDD; противоречие темпа/календаря проверять LD009/T091–T095, а не ускорять симуляцию из UI. Unlock features показываются в момент фактической доступности, help replay возможен.

## 9. Input, focus, модальность и время

| Действие | Default (предложение согласовано с LDD) | Контекст |
|---|---|---|
| Space | Pause / resume | gameplay, не в TextField/modal input |
| 1 / 2 / 4 | speed | gameplay, не в редактировании чисел |
| WASD / arrows, MMB drag | pan | viewport; arrows UI navigation при фокусе |
| Wheel | zoom | только viewport; над list scroll |
| Q / E | yaw 90° | viewport, не в поле ввода |
| R | rotate item | build ghost only |
| Esc | dismiss tooltip/menu → cancel top modal/ghost → close detail/drawer → pause | при text edit сначала завершить редактирование без команд |
| Tab / Shift+Tab | focus next/previous | видимые controls; в modal trap/restore |
| Enter / Space | activate focused control | UI; не дублировать global pause |
| Ctrl+S | manual save | gameplay, без text editing; предложение |
| F1 | help | optional, после проверки remap |

Не вводить обязательные дополнительные hotkeys на буквах; показать реальные bindings, возможен remap с детекцией конфликтов и reserved keys. Input router имеет явные contexts Menu/Gameplay/Workspace/Build/TextEdit/Modal/Transition. Mouse down owner сохраняется до up/cancel, drag over UI не ставит предмет. Pointer capture освобождается на alt-tab/disable; блокировка scene pick также для wheel и keyboard при нужном focus. Keyboard build cursor: arrows move grid в build focus, R rotate, Enter confirm, Esc cancel; визуальный cell focus. Не использовать глобальный `Input.GetKeyDown` в каждом presenter. Test physical key vs locale layouts. Focus initial heading/primary (не destructive), после закрытия вернуть opener если alive; list virtualization не теряет selected ID; screen transitions не скрывают focused element без transfer.

**Pause arbitration:** user intent speed + pause reasons set (menu, critical event per settings, transition). Снимается только собственная причина. Команды на паузе разрешены, если валидны; переход/загрузка блокирует duplicate commands. Время не движется после закрытия, не вычисляется из wall clock. Показать причину pause, не возобновлять user-paused игру при закрытии event. Workspace сам по себе не pause; игрок может планировать на паузе. При сворачивании/Steam overlay предлагается pause on focus loss по умолчанию; проверка конкретного поведения в T141/T145. Никакой UI animation timeScale dependency.

## 10. Ошибки, уведомления и обратная связь

| Приоритет | Канал | Пример | Правило |
|---|---|---|---|
| Critical | HUD + persistent inbox/controlled modal | save failure, critical deadline | не исчезает до acknowledge/resolve; auto-pause по настройке |
| Action required | HUD count + card | QA blocked, event choice | link в конкретный target, update existing |
| Warning | inline + optional toast | forecast cash shortage | объяснить период/причину, не modal на каждую покупку |
| Success | toast + optional SFX | build, release | toast 3–5 сек, история для релизов, dedupe по command/release ID |
| Info | inbox/history | weekly trend news | aggregate, не перекрывать управление |

Не более 2 transient toasts одновременно (предложение); очередь bounded, объединять по `(kind,target,period)`, critical не терять. Status чип не закрывает кнопку; tooltip не единственный способ узнать ошибку. Ошибка команды отображается рядом с action, не только console. При network отсутствует Steam API fallback — игра локальная. Нет технических stacktrace для игрока. Отрицательная касса не рисуется как допустимый state, если Core не разрешает; debt отдельно. Sounds: light click, confirm, reject, release, build, event; hover без звука, throttle rapid repeated events, no release sound on load. Audio volumes отдельно. Экранное время и chart interpolation presentation-only.

### Матрица объяснения блокеров

| UI состояние (конкретные enum сверить) | Куда вести | Текст должен сообщать |
|---|---|---|
| NoDesk | Build/Team | требуемое/свободное место, сотрудник |
| NoQaSlot / QaBusy | Build/Projects QA | нет стенда vs занят, очередь и ETA если есть |
| NoWorker / WrongRole | Team/Assignment | требуемая роль, свободные люди, текущая занятость |
| NoCash | Finance | точная стоимость, доступные деньги, краткосрочный прогноз |
| Incompatible | Tech/Platform | несовместимая версия и требуемая технология |
| NoPower / NoCompute / NoCharge | Tech/Build | требуемая/доступная мощность, ресурс и цель |
| RobotBroken | Automation | condition, ремонт/деактивация, эффект |
| ReviewRequired / Rework | Projects | оставшаяся работа, возможное действие |
| EventPending | News | срок, default, последствия |
| Locked / DemoCap | Era/Goals | условие/граница, не бессмысленный disabled CTA |
| Stale / save error | текущая форма / recovery | изменились данные или не сохранилось; retry с сохранением draft |

## 11. Локализация, форматирование, доступность

Источник `GameData/localization.csv`, `languages.csv`; 10 столбцов: en, ru, uk, de, fr, es, pt-BR, zh-Hans, ja, ko. По существующему `enabled_initial` активны EN/RU/UK, остальные после QA. Не заменять таблицу отдельным словарём UI. Новые ключи добавлять по namespace `ui.<screen>.<field>`; если существующий ключ подходит, переиспользовать. В Core хранить enum/reason/ID/arguments, не готовые русские строки. Placeholder `{0}` сохраняет смысл/позиционные аргументы, локализатор проверяет одинаковый набор и корректный формат; plural через сервис/формы по locale, не `+ "s"`. CJK переносы и кириллица, fallback font, locale-aware числа/даты, UI scale. Имена студии/игр из пользовательского ввода не переводятся; не интерпретировать rich text. Text wrapping, scroll, no truncation of critical warnings. Long names в списке ellipsis + полное имя в detail/tooltip. Missing key diagnostic только dev build; retail fallback EN и log once, без raw key. Перед включением locale — все reachable keys, glyph coverage, placeholders, review носителем или явно отметить blocker.

Примеры контрактов новых ключей (не утверждённый перевод для остальных 7 языков; заполнить CSV при реализации):

| Key | EN | RU | UK | args |
|---|---|---|---|---|
| ui.hud.paused_reason | Paused: {0} | Пауза: {0} | Пауза: {0} | localized reason |
| ui.forecast.unavailable | Forecast unavailable: {0} | Нет прогноза: {0} | Прогноз недоступний: {0} | localized reason |
| ui.project.qa_busy | All QA stations are busy ({0}/{1}). | Все QA-стенды заняты ({0}/{1}). | Усі QA-стенди зайняті ({0}/{1}). | used, total |
| ui.confirm.cost_now | Cost now: {0} | Стоимость сейчас: {0} | Вартість зараз: {0} | formatted credits |
| ui.confirm.cost_monthly | Monthly cost: {0} | Расход в месяц: {0} | Витрати на місяць: {0} | formatted credits |
| ui.tech.pinned_version | Version {0} is used by {1} products. | Версию {0} используют продукты: {1}. | Версію {0} використовують продукти: {1}. | version, count |
| ui.event.default_choice | Default choice | Ответ по умолчанию | Відповідь за замовчуванням | none |
| ui.common.stale | Conditions changed. Review the updated forecast. | Условия изменились. Проверьте обновлённый прогноз. | Умови змінилися. Перевірте оновлений прогноз. | none |
| ui.common.target_missing | This item is no longer available. | Этот объект больше недоступен. | Цей об’єкт більше недоступний. | none |
| ui.save.recovery | A backup is available. | Доступна резервная копия. | Доступна резервна копія. | none |

Accessibility acceptance: keyboard complete essential flows F01–F06/F13–F14, visible focus, disabled reason available without hover, no color-only/hover-only required action, 720p scaled, text chart alternative, reduced motion, volume mute, predictable modal focus, no flashing. Do not claim screen-reader compatibility or Steam Deck verified without dedicated testing; platform/API support varies. Controller navigation is post-demo optional, not required for 1.0 unless owner changes scope.

## 12. Техническая архитектура UI Toolkit

Существующий дамп Runtime содержит `Bootstrap/OfficePreview.cs` (DI, session, UI, lifecycle, settings/report), `Application/CompanySession.cs` (snapshot, preview, forecast, gated persistence), `UI/OfficePanels.cs` и partial panels, `OfficeOrderBoard.cs`, `OfficeUi.cs`, `OfficeTutorial.cs`, `OfficeCameraControls.cs`, `OfficeEmployeeMarkers.cs`, `Gameplay/OfficeLayoutView.cs`, `Infrastructure/PreviewLocalization.cs`, `OfficeAudio.cs`. Переиспользовать полезное: UI Toolkit, render by stable keys, localization, command callbacks, marker/selection and sound. Старое UTC/offline `Preview()` не является моделью нового Steam UI. Не переносить старую функциональность отчёта об отсутствии как обязательный экран. Проверить актуальный репозиторий до изменения, поскольку дамп не содержит UXML/USS/scenes/tests/installed package versions.

```
Assets/_Project/
  Runtime/Application/  (session, commands, read-model selectors)
  Runtime/UI/
    Shell/ Navigation/ Components/ Input/ Localization/ Feedback/
    Screens/{Main,Projects,Games,Team,Build,Tech,Market,Finance,News,Automation,Settings}/
    Presentation/ (view models + presenters; plain C# where possible)
  UI/ (suggested asset root; reconcile existing Resources paths)
    UXML/{Shell,Components,Screens}/
    USS/{Tokens,Base,Components,Shell,Screens}/
    Icons/ Fonts/ PanelSettings/
  Tests/{EditMode,PlayMode}/UI/
```

Proposed interfaces (names not mandatory; adapt current RD services): `ICompanyReadModel`, `ICommandDispatcher`, `IUiRouter`, `IUiSelection`, `IUiModalService`, `IUiNotificationService`, `IInputContext`, `IClockControl`, `ILocalizationService` (reuse). `ViewModel` contains display values, eligibility, localization key/args and target links; no game rules. Dispatcher calls application layer, validates + persists according to session contract. Presenter subscribe on enter/bind, dispose on exit/disable; views may be pooled only if unbind cleans all captured IDs and callbacks. Stable selection via entity ID (not index). Router history bounded, route params/scroll restored if valid; if target gone safe fallback. No global static event bus or UI→Core write bypass. DI composition root binds implementations. Avoid cross-presenter direct calls; navigation intents and selectors only.

UI Toolkit technical references: [runtime UI](https://docs.unity.cn/Manual/UIE-support-for-runtime-ui.html), [ListView](https://docs.unity.com/en-us/engine/6000.0/manual/uitoolkits/uielements/uie-element-ref/uie-uxml-element-list-view), [focus](https://docs.unity.cn/6000.6/Documentation/Manual/UIE-focus-order.html), [runtime input](https://docs.unity.cn/6000.3/Documentation/Manual/UIE-Runtime-Event-System.html). Reference versions differ from original alpha editor; Codex must verify installed APIs and document incompatibilities before coding. Prefer `ListView` with make/bind/unbind, use fixed height where possible or dynamic only after profile. Complex sortable lists use reusable row template; no unsupported assumed CSS/grid/sticky headers. Chart custom drawing via supported UI Toolkit APIs or simple visual elements, no third-party graph dependency unless approved.

**Refresh model:** event-driven revision and view dirty flags, selectors cached per revision/entity; targeted updates of values, no reconstruct all tree each frame. Tick/time labels can update at modest cadence (e.g. 4 Hz presentation; week changes exact), progress interpolation read-only. Heavy forecast only on relevant draft changes/revision, debounce ~150 ms and cancel obsolete results, use exact same snapshot revision; if async, only pure data background work where safe, marshal Unity UI to main thread. Chart data bounded by period/archives, reuse buffers; no deep clone/serialization per card/frame. Never call Unity objects off main thread. Offscreen lists/closed panels unsubscribed or skip render. Save/error results stay visible across navigation as needed. Handle screen destruction/cancellation without lost transaction semantics.

## 13. Asset brief and content production

UI art deliverables: 1 logo wordmark, 7 nav icons + inbox/settings, status icons (warning/success/locked/blocked), role/genre/topic/technology/furniture/robot icon variants as needed, currency/calendar/rep/speed/camera/input symbols, 1–3 cover templates, 4 era header motifs, portrait fallback, panel background optional, typography/fallback, SFX mapping. Prefer existing generated icons (`Tools/Generate-UiIcons.py` mentioned in legacy GDD) after verifying art and pipeline; add vector master + raster import policy. Use already selected Kenney/Quaternius style; UI icon set should be cohesive and license documented. Never copy reference game UI assets. Image previews of furniture use stable asset mapping, missing icons fallback in dev but validation fails for shipped visible catalog. Use `GameData` as text/data source, not duplicate ScriptableObject manual tables. All icons and colors semantic names, not `blue-button.png` repeated 20 times. Credits and license audit T144. UI sound files optional during implementation; no fake success sounds before commit.

## 14. Test matrix and quality gates

| Suite | Minimum coverage | Expected evidence |
|---|---|---|
| EditMode | route, selection, eligibility mapping, format/placeholders, forecast staleness, pause ownership, dedupe, all blocker links, list sort/filter | deterministic tests + report |
| PlayMode | 16 flows F01–F16 where features available; wrong click, double click, stale target, busy/rejected, back/esc, modal trap, rebinding | test logs + screen IDs, no domain mutation on view-only interaction |
| Screenshot | S05, S08 (all steps), S09, S10, S12, S14, S18, S20, S22, S26, S29, S31–33, S34; empty/locked/error sample | named PNG 720p/1080p/ultrawide; EN/RU/UK + pseudo-long, CJK before enabling |
| Keyboard | F01–F06, F13–F14; input contexts, alt-tab/capture, remap | checklist + issues |
| Performance | typical 6 humans, full 30+12, 4×, long ledger/catalog, repeated open/close 100× | named hardware/build, frame/GC/CPU traces, no retained callback growth; target 60 FPS from GDD measured not asserted |
| Localization | every enabled language/feature, placeholders, glyphs, numbers, text bounds | missing-key/placeholder report, manual critical strings QA |
| Human playtest | 5 external participants target, demo fresh start, find QA blocker, wizard, finance, patch | actual time/actions/issues; unavailable testers = blocked |
| Persistence | failed write, backup, stale preview, load/release/notification history | no double charges/rewards, UI accurate |

Proposed UI perf budget to measure: steady shell/UI update <=2 ms CPU average typical on chosen mid-range target at 1080p; heavy screen refresh <=8 ms typical after warmup; no persistent per-frame allocations in idle HUD from own code; thresholds revisable with traces, not promise. Focus on p95 and GC spikes, not only mean. No repeated full snapshot serialization per refresh. Screenshot captures fixture profiles with seeded snapshots; don't add production debug entrypoints. UI test fixtures for future features behind test-only assemblies, no clickable fake features in player.

Gate U0 design approval + installed API audit; U1 reusable components and shell; U2 first end-to-end game release and patch; U3 demo at T095 incl. keyboard, localization, actual screenshots; U4 full feature paths incl. robots; U5 content/locale freeze; U6 release regression at T150. Do not mark gates passed if Unity executable/assets/tests unavailable. Acceptance goals: first-time player finds create action, blocker resolution in <=3 interactions after alert, no tooltip-dependent primary flow, can explain why game rating/sales differed; verify with observations, adjust after test.

## 15. Decisions, scope, unresolved items

1. Proposed UI language warm light cards + dark shell; approve a 1080p and 720p vertical slice before producing all screens.
2. Seven main tabs + HUD inbox; Automation under Tech. Some GDD layouts say sidebar/bottom, choose bottom for consistency with old project/LDD.
3. No drag/drop windows, elaborate node editor, custom avatar editor, fullscreen dashboard-only mode, mod UI, full controller support or screen-reader guarantee at launch. Optional items not required tasks unless separately approved.
4. UI scale, pause-on-focus-loss, key defaults, chart periods, tooltip timing and layout widths are proposed values, not existing implemented facts. Resolve in ADR with owner; settings/pause semantics must align with Core.
5. GDD vs CSV/LDD ambiguities (demo milestone/cap, title/priority constraints, technology debt formula, robot resource policy, placement undo, slot count) remain domain decisions. UI must not resolve by hardcoding. Log mismatch in `Docs/ADR` and link parent tasks.
6. Existing translations have 10 languages but only EN/RU/UK initial enable flags. Do not automatically enable all. No CSV modifications included in this package; add keys in implementation, keep schema and validate.
7. No actual Unity mockup, compiled UXML/USS or player tests delivered here; these are design specifications and implementation acceptance criteria. Public game references are inspirations, not pixel-accurate competitor audit.
