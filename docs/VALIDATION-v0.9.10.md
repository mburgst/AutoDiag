# Validation 0.9.10

Actual executed tests: source checker (XML/XAML parse, 11 project references, 19 tabs, 82 command properties, 16 handlers, 173 named declarations, JSON examples); YAML parsed via PyYAML; independent Python SQLite schema and backup checks passed. Native J2534 directory and LICENSE bytes match v0.9.9 archive. Archive created from v0.9.9 plus documented changes.

```text
{
  "version": "0.9.10",
  "xml_files": 10,
  "project_references": 11,
  "pages": 19,
  "command_properties": 82,
  "click_handlers": 16,
  "json_examples": 9,
  "named_types": 173,
  "result": "static checks passed",
  "limitation": "not a C# build or UI runtime validation"
}
PASS: SQLite schema version, integrity, parameterized insert, sorting, persistence, foreign keys, checks, restricted deletion and entry deletion.
Scope: Python SQLite only; no C# provider, GUI or vehicle tested.
PASS: Python SQLite online backup includes committed WAL data, standalone copy, integrity, foreign keys, independent restoration and source separation.
Scope: SQLite engine behavior only. C# provider, path guards, GUI, and scripts not executed.
```

No .NET SDK detected (`dotnet` unavailable); no C# build, C# tests, Avalonia runtime, CI execution or hardware validation. New regression checks are source only. No performance benchmarks executed. CSV examples are synthetic; no actual third-party vendor export tested. Static checker is heuristic. No independent license or clean-room audit. No repository publication.
