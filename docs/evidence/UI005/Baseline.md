# UI005 — Baseline UI profiling

## Методика и среда

- Сценарий: `OfficePreview.unity`, English locale, шесть сотрудников, 1280×720; два кадра прогрева, затем 180 измеряемых кадров. Между кадрами 60 и 120 открываются Team и Orders.
- Сбор: Unity PlayMode `OfficeUiSnapshots.CapturesTheLegacyUiBaseline`; `ProfilerRecorder` для `Main Thread` (ns) и `GC Allocated In Frame` (bytes/frame). Summary использует nearest-rank p50/p95 и min/max/total; нулевые CPU samples остаются в raw trace, но исключаются из CPU-агрегатов.
- ОС: Windows 11 Pro, 10.0.26300 (build 26300). CPU: AMD Ryzen 7 5800X, 8 cores / 16 threads. RAM: 95.9 GB. GPU: NVIDIA GeForce RTX 5070 Ti.
- Unity Editor: `7000.0.0a23` (Alpha). Активный build target: `StandaloneWindows64`; Development Build, Script Debugging и Profiler connection выключены.
- Важно: данные сняты в Editor PlayMode, не в собранном Player; Main Thread counter включает нагрузку Editor и тестового раннера. Это baseline для сравнения, не оценка Player FPS и не изолированное время `OfficePreview.Refresh()`.

## Результаты

| Метрика | Samples | Min | p50 | p95 | Max | Total |
|---|---:|---:|---:|---:|---:|---:|
| Main Thread | 180 | 8.81 ms | 13.44 ms | 23.94 ms | 72.26 ms | 2.637 s |
| GC Allocated In Frame | 180 | 11,278 B | 11,302 B | 19,666 B | 926,840 B | 3,149,100 B |

UI hierarchy на целевом размере содержит 212 элементов с максимальной глубиной 12; строка сотрудников содержит 6 записей.

## Refresh и потенциальное узкое место

`OfficePreview.Update` допускает refresh/checkpoint не чаще раза в секунду. При наступлении `_nextSave` запускается `Checkpoint`; после его завершения вызывается `Refresh()`, который принудительно проходит через `RenderSnapshot`, layout, markers, panels, order board и tutorial. Перерисовка ledger отдельно защищена версией receipts/payments.

На кадре `open-team` (frame 60) записан максимум этого прогона: 72.26 ms Main Thread и 926,840 B GC; `open-orders` (frame 120) — 16.81 ms и 34,062 B. Это кандидат на проверку allocations при раскрытии Team, но измерение не доказывает, что стоимость вызвана только этим экраном: CPU counter охватывает весь Editor. Для причинной атрибуции нужен отдельный Development Player profile с allocation call stacks; текущий trace не следует трактовать как Player bottleneck.

## Артефакты и проверка

- [Raw 180-frame trace](legacy-six-staff.csv)
- [CPU/GC summary](legacy-six-staff-summary.csv)
- [Raw UI hierarchy](legacy-ui-hierarchy.csv)
- [Hierarchy summary](legacy-ui-hierarchy-summary.csv)
- `RD.Corporation.Tests.OfficeUiSnapshots.CapturesTheLegacyUiBaseline`: PlayMode, 1 passed, 0 failed.