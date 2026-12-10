# UI007 — Theme tokens

## Реализация

- `OfficeTheme.tss` импортирует `Base.uss`, который подключает `Tokens.uss`; `OfficePreview` и art-direction fixture используют `.rd-root`.
- Общая палитра, spacing, typography, radius и control-size tokens доступны через CSS custom properties. Semantic classes задают panel, KPI, ordinary/primary button, hover, focus, selected, warning и error.
- `OfficePanel.asset` использует `ConstantPixelSize` и landscape reference 1920×1080. `OfficePreview.UpdateUiScale` рассчитывает fit по меньшей стороне для landscape 1920×1080 и portrait 400×720 и ограничивает scale диапазоном 1.0–1.5. Ниже reference текст не уменьшается; layout использует reflow.

## Проверка

- `OfficeUiSnapshots.ThemeTokenStatesMeetContrastTargetsAndCaptureAtDesktopResolutions`: PlayMode, 1 passed. Fixture проверяется на 1280×720 и 1920×1080; проверяются resolved styles, 16px panel spacing, 16px body, 24px KPI, primary control 44px и layout в 1080p.
- Контраст измеряется по resolved foreground/background: обычный/hover/primary button, selected/error/warning, shell text — не менее 4.5:1; focus ring и обычная control border — не менее 3:1.
- `OfficePreviewTests.KeepsTheOfficeAndControlsWithinTheirPanelsAtFourScreenSizes`: PlayMode, 1 passed для 1280×720, 720×400, 400×720 и 2560×1440; проверяются фактические scale и logical width, а также существующие bounds/overlap условия.
- Полный EditMode + PlayMode набор: 146 тестов, 143 passed, 0 failed, 3 capture-only skipped. Console: 0 текущих ошибок, 12 предупреждений.

## Ограничение evidence

Тестовый fixture рендерится в target textures и проверяет оба обязательных viewport, но PNG snapshots не сохранены: optional `RD_UI_SNAPSHOT_DIR` не был доступен PlayMode capture run. Поэтому этот review ссылается на автоматические assertions и не заявляет наличие screenshots.