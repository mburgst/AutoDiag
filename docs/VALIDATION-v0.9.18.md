# Validation v0.9.18

Source checkpoint, not a compiled or hardware-validated release.

Executed in this environment:
- `python tools/verify_source.py`: passed (10 XML files, 11 project references, 19 tabs, 95 command properties, 27 Click handlers, 14 JSON examples, 227 named types by lightweight regex; not Roslyn or XAML compilation).
- `python tools/check_history_schema.py`, `python tools/check_backup_sqlite.py`: passed (Python SQLite engine only).
- `python tools/check_workflow_reference.py`: passed 64 independent reference combinations.
- `python tools/check_correlation_reference.py`: passed 1000 independent correlation comparisons and explicit duplicate/gap case.
- GitHub workflow YAML parsed by PyYAML.
- Native J2534 source and MIT LICENSE compared byte-for-byte to v0.9.17 ZIP: unchanged.
- Final archive CRC checked after packaging.

Not executed: .NET build (no dotnet, csc or mcs executable present), C# checks including the new workflow/archive/file-publishing assertions, actual Avalonia startup or shortcut test, GitHub CI, GD101 bench, OEM communications or license/provenance audit. NuGet hostname resolution did not return an address in this environment. No benchmark or hardware success claimed.

Limitations: 32 archived normalized matrices, no source authentication, acquisition timestamps or retained prior raw capture; archive labels are manual. No archive entry removal UI yet. Reverting to exactly identical evidence can restore the same content revision; not an append-only audit log. Case/report file publication refuses overwrites, but cannot guarantee power-loss durability. Files remain unencrypted. New workflows are heuristic, not manufacturer-specific validated instructions. MIT and read-only safety boundaries unchanged.
