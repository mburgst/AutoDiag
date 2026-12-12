# Validation 0.9.14

Executed: `python tools/verify_source.py` (10 XML files, 11 project references, 19 pages, 87 distinct command bindings, 23 click handlers, 196 named types, 11 example JSONs); `python tools/check_history_schema.py`; `python tools/check_backup_sqlite.py`. Workflow YAML parsed. All eight J2534 files and LICENSE compared byte-for-byte against v0.9.13. No native changes. Python checks are structural / SQLite-engine tests, not C# runtime tests.

Added 15 C# assertions/rejection cases for comparison, time ordering, missingness, gaps, event-case linkage and roundtrip, not executed. No dotnet executable or SDK present in this environment. No UI, worker or hardware validation, no performance measurements, no independent license/provenance audit. CI updated but not run. Version remains pre-1.0 development source. No publication.
