# Validation v0.9.9 — source only

- Static source verification passed: 10 XML files, 11 project references, 19 pages, 82 command properties, 13 click handlers, 8 JSON examples. YAML syntax parsed.
- Python SQLite schema and backup checks passed; this verifies SQLite behavior, not C# integration.
- Native J2534 files and MIT LICENSE byte-identical to v0.9.8. No removed files, no new package references.
- Added C# assertions, including 49 virtual operation/scenario combinations. **Not executed**: dotnet executable unavailable; NuGet hostname resolution returned no address. No build, UI runtime, hardware or benchmark verification. CI modified but not run.
- Full CAN simulation, hardware verification, genuine Audi routing/GRA definitions and independent licensing/provenance audit pending.
