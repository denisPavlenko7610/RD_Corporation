# UI008 — Button/IconButton review

Status: DONE. Parent gates: T069 and LD047. Next eligible UI task: UI009.

## Acceptance

- Added `OfficeActionButton` and shared factories for secondary, primary, destructive, compact and icon-only controls. Icon-only controls require a stable control name, accessible button text and tooltip; buttons are keyboard-focusable with a visible focus ring.
- Eligibility and busy state disable submission and update the reason/progress tooltip. Primary, destructive, disabled and compact states use shared UI tokens.
- `Bind` replaces the action delegate without adding another click handler. Attach/detach cycles guard the single handler; `Dispose` unbinds it. PlayMode coverage verifies rebind, detach/reattach, disabled and busy suppression, recovery, rapid duplicate-submit prevention and disposal.
- Production camera zoom/reset and tutorial-help icon actions use the shared component. Accessible labels/tooltips are sourced from the existing English and Russian office localization files; toolbar controls retain at least a 44px hit area.

## Visual evidence

Captured from Unity Editor PlayMode with locale `en` and Unity `7000.0.0a23`:

| Resolution | Screenshot |
|---|---|
| 1280×720 | [`theme-tokens-1280x720.png`](theme-tokens-1280x720.png) |
| 1920×1080 | [`theme-tokens-1920x1080.png`](theme-tokens-1920x1080.png) |

The gallery shows normal, hover, focus, primary, selected, error, warning, KPI, destructive, compact, icon-only, ineligible and busy states. The icon-only sample is focused in the captures.

## Verification

- `unity command script recompile`: completed, no compilation errors.
- `unity command test run --mode playmode --filter RebindingAndActionStatesUseOneClickHandler --async-tests true`: 1 passed, 0 failed.
- `unity command test run --mode playmode --filter ThemeTokenStatesMeetContrastTargetsAndCaptureAtDesktopResolutions --async-tests true`: 1 passed, 0 failed; generated both screenshots above.
- Full EditMode + PlayMode run: 147 total, 144 passed, 0 failed, 3 optional capture-only tests skipped because `RD_UI_SNAPSHOT_DIR` was unset for the full run. The UI008 capture ran separately with an explicit output directory.
- Final Editor state: ready, Play Mode stopped, compilation succeeded, 0 current Console errors and 8 warnings. `git diff --cached --check` reported no whitespace errors in the UI008 files.

The visual check used the Editor, not a standalone Player; screen-reader behavior is not certified by this task and remains part of UI104.