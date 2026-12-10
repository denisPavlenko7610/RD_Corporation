# Headless simulation harness

This standalone .NET tool compiles the project-owned Core sources directly, so it runs without opening Unity or loading a scene. Weekly duration and rescue parameters are read from `GameData/balance.csv`; all simulated state comes from `CompanySimulation` and typed Core commands.

Run the checked-in 10-seed regression baseline from the repository root:

```powershell
dotnet run --project Tools\SimulationHarness -- --verify-baseline
```

The JSON output contains one state hash and compact state summary per seed. The baseline records the time/rescue balance configuration and uses seeds `1337`–`1346`, 48 simulated weeks, and the command sequence `buy-qa`, `accept:1`, `priority:1:2`.

Run a custom case set and emit the same JSON summary:

```powershell
dotnet run --project Tools\SimulationHarness -- --seed-start 42 --cases 3 --weeks 24 --command buy-qa --command accept:1 --command priority:1:2
```

Supported commands are `buy-qa`, `accept:<orderId>`, `priority:<orderId>:<0-2>`, and `resolve-event:<accept|decline>`. A rejected command is reported with its stable Core error code and the case continues. `--write-baseline` explicitly replaces the baseline file; review the resulting diff before accepting intentional simulation changes.