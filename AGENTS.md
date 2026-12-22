# AGENTS.md

## Task sequencing

- If the next queued task is blocked by unmet documented dependencies or unavailable human/external input, leave it open and continue with the earliest open task whose documented dependencies are satisfied. Do not waive acceptance criteria or gates; return to blocked tasks when their blockers are cleared.

## Language and formatting

- Write code identifiers, comments, test names, and assertion messages in English. Maintain the GDD in Russian and
  player-facing copy in localization resources.
- Use tabs with a width of four in C#. Declare locals with explicit types. Separate logical blocks with blank lines and
  limit formatting edits to touched code.
- Use a concise English Git commit title only, without a body, trailers, or attribution.

## Design source of truth

- [docs/Tasks.md](docs/Tasks.md) is the planned consolidated T/LD/UI task source. The migration is incomplete: some
  source queues are staged for deletion before their full detail was transferred. Do not commit those deletions until
  the complete task content is recovered into `docs/Tasks.md`. [docs/01_GDD.md](docs/01_GDD.md) defines design rules.
- The design set is large: `04_LEVEL_DESIGN` ~78 KB, `06_UI_UX_DESIGN` ~68 KB, `Tasks` (combined T/LD/UI backlog),
  `01_GDD` ~53 KB. Search by heading, stage or feature id and read only that range; read a document end to end only for a
  design-wide change. Re-read the exact section before editing it and never cite a file you only searched.
- Check the CSV tables in GameData before implementing gameplay data. Use them as the source for corresponding game
  content and values instead of duplicating those values in code; keep the GDD aligned with changes to design rules.
- Preserve the core experience of hiring, furnishing a visible office, and growing a game studio. Build RD
  Corporation's identity around the game-studio loop (ADR-003): design and release own games, department rooms,
  and engine technology with its debt. Client contracts are early income, not the core. Create original
  content, layouts, characters, visuals, and audio.
- Treat numerical values in the GDD as initial balance targets. Record meaningful adjustments and the playtest results
  that motivated them.

## Unity structure and shared modules

- Build runtime UI with UI Toolkit. Use the linked `RD.DependencyInjection` module for runtime dependency injection; do not add another DI container.

- Put new project-owned content under `Assets/_Project`. Follow the responsibilities in the GDD when adding folders and
  assemblies.
- `Assets/UnityTemplates` contains Windows junctions into the sibling UnityTemplates checkout. Changes through them
  affect the shared checkout. Keep game rules and project-specific adapters in `Assets/_Project`.
- Review the UnityTemplates module and its dependencies before adding it. Add the required source units to
  `UnityTemplates.txt`, rerun `../UnityTemplates/Tools/Link-UnityTemplates.ps1` and keep the linked folder metadata in Git. See [README.md](README.md) for bootstrap instructions.

## Simulation guardrails

- Keep economy, contracts, placement, and offline progression in pure C# under `Assets/_Project/Runtime/Core`.
  GameObjects, animation, input, and panels present state through the application layer.
- Use one advancement path for foreground and offline time. Cover event boundaries, long absences, save reloads,
  duplicate settlements, clock rollback, and recovery from an empty treasury.
- Keep money, IDs, clocks, and seeded randomness explicit. Validate purchases and assignments before changing state.
  Store only stable IDs and serializable state in saves.
- Verify affected gameplay in the Unity Editor. Use EditMode tests for simulation rules and PlayMode checks for scene
  and UI wiring once those systems exist.

## Asset selection

- First search the project for existing assets and use suitable ones. Only if none fits should you download free assets that match the project's needs and visual direction; verify from the authoritative source that the license permits commercial use, and retain required attribution and license records.

## Check UnityTemplates first

- Before writing reusable code (parsing, saves, settings, audio, input, navigation, UI helpers, timers, localization, startup, state machines, stats, wallet, inventory, quests, cameras and so on), look in the sibling `../UnityTemplates` for an existing module or kit. Scan `../UnityTemplates/Assets/UnityTemplates/Documentation/ModulesCatalog.md` (every package in one line with its dependencies), then read the module `README.md`.
- Reuse or adapt a fitting module. Write own code only when nothing fits, and say why in the task report. Never copy or fork module sources into this project.
- Link a module by adding its unit to `UnityTemplates.txt` and running `../UnityTemplates/Tools/Link-UnityTemplates.ps1` with Unity closed.

## Tasks come from Tasks.md

- Always take the next task from `docs/Tasks.md` first. It is the single task list: keep new tasks there, not in other docs, and mark a task done there only after its acceptance criterion holds.

## Task reports

- Report task results in the chat reply only. Never create report, summary or status files for a task (for example `*_Report.md`, `*_SUMMARY.md`, `TASK_RESULT.md`).

## Partial types

- Do not use `partial` types. Allow `partial` only when a framework or source generator requires it (for example attributes or Unity/source-generated code); otherwise keep each type in one file.

## No side branches

- Commit directly to `master`. Do not create feature or task branches unless the user asks for one.
