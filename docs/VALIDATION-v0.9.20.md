# Validation v0.9.20

Executed in this development environment:
- Source verifier: 10 XML/XAML/project files, 11 project references, 19 tabs, 99 distinct command references, 27 Click handlers, 14 JSON examples, 244 named types. Static heuristics, not Roslyn.
- Independent Python SQLite schema and backup checks: passed.
- Independent Python correlation (1,000 cases) and workflow (64 cases) checks: passed.
- Independent Python sampling slot model (100,000 comparisons): passed. Does not execute C#.
- YAML parsing and new suite references: passed.
- MIT license unchanged byte for byte. EngineExchange, EngineEnvelope, RouteCheck, RouteTimeline unchanged byte for byte. Native StandardObd and Drivers lifecycle refactored; no new query types or routes.

Not executed: .NET build, C# regression and child-process tests, UI launch, Windows PowerShell preflight, actual GD101/vehicle tests. `dotnet` is not present in the environment. No claim of measured speedup or real hardware capability. The new stage journal is metadata only, best effort and opt-in. The acquisition scheduler is simulation only. See DRIVER-LIFECYCLE.md for caveats and test instructions. No independent license/provenance audit.
