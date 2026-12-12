# 0.9.19 — Validation (source-only)

Actual checks executed in the development container:

- `python tools/verify_source.py`: passed (10 XML/project files, 11 project references, 19 pages, 97 command bindings, 27 click handlers, 14 JSON examples, 235 distinct named C# types). Static check only, no C# syntax or Avalonia runtime verification.
- `python tools/check_history_schema.py`: passed, independent Python SQLite schema/persistence checks.
- `python tools/check_backup_sqlite.py`: passed, independent Python SQLite WAL/restore checks.
- `python tools/check_workflow_reference.py`: passed, 64 independent reference cases.
- `python tools/check_correlation_reference.py`: passed, 1,000 independent reference cases and gap/duplicate case.
- YAML parsed with PyYAML. MIT license and native driver probe `Drivers.cs` unchanged byte-for-byte.
- Archive integrity tested separately at packaging.

Not executed: .NET compilation, all C# tests, virtual adapter C# suite, PowerShell preflight, GUI execution, native ABI, GD101 or Audi communication, benchmarks. `dotnet` absent; NuGet hostname lookup returned no result. New C# cases and CI/preflight commands are present but not run here. In particular the production receive loop was refactored and hardened; hardware behavior is NOT byte-identical to 0.9.18, though request bytes, native layout, route, filters, open/close and no-retry policy were not expanded. This is a source prototype and must be built and tested locally before use. Driver status/count handling and late response cutoff may need adjustment based on verified hardware behavior. The independent Python checks do not exercise C#.

No new package dependencies, ECU requests or guessed OEM routes. No independent license/provenance audit. No GitHub publication.
