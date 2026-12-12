# Validation v0.9.0 — 2026-12-12

## Executed in the development container
- Python SQLite existing schema smoke test passed (schema version, persistence, constraints, ordering, restricted profile deletion).
- Independent Python SQLite online-backup smoke test passed (committed WAL contents, standalone copy, integrity, foreign keys, separate restoration, original unaffected by restoration). This does **not** execute Microsoft.Data.Sqlite or the C# backup implementation.
- Parsed 10 XML/XAML/project/solution files and all example JSON and workflow YAML; checked 11 project reference paths and existence of 53 distinct GUI command names in source. Not an Avalonia binding or compile test.
- Compared MIT license and all native J2534 source to v0.8.0: unchanged except ProbeWorker (optional metadata logging added around process invocation). No new ECU requests. Package reference versions unchanged.
- Source archive integrity checked.

## Not executed / blockers
- No .NET SDK or PowerShell in container; NuGet hostname resolution unavailable. No build, C# regression tests, UI execution, Windows package, dependency restore, vulnerability scan or actual package inventory generated. CI workflow is prepared, not run.
- Hardware adapter/driver/ECU unavailable. No validated Audi GRA mapping, VAG gateway route, KWP2000 or TP2.0. No new vehicle coverage.
- Backup structural validation not equivalent to payload validation or authenticity. No encryption or periodic schedule; pre-delete backup and deletion are separate operations. No automated backup retention. UI backup synchronous. Restore to new file only. Privacy review before sharing any output.
- Complete distribution SBOM, license/provenance audit, Windows installer, full localization and independent clean-room review remain open. No public release authorized or made.
