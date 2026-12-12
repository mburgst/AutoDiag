# Validation v0.9.17 (source-only)

Passed in this environment: `verify_source.py` (10 XML files, 11 project refs, 19 tabs, 94 distinct command bindings, 25 click handler references, 222 named types); JSON examples and CI YAML syntax; Python SQLite schema and backup checks; 64 independent workflow combinations; 1000 independent correlation comparisons and explicit gap/duplicate case. Navigation catalog covers all 19 indices. MIT license and all native J2534 files byte-identical to the previous archive. No files removed.

Not executed: .NET build, C# regression tests, CI workflow, Avalonia GUI smoke test, benchmarks, GD101 or vehicle communication. The SDK was not found and NuGet DNS did not return an address during the bounded check. Python checks do not execute the C# implementation. No measured performance improvements or verified hardware support. No independent license/provenance audit.

Limits: current standalone strict JSON format requires explicit values and timestamps, maximum 3600 frames; level/rate correlation uses pairwise complete samples and no interpolation; virtual laboratory is synthetic application-layer only. The new function launcher navigates existing pages; it does not reorganize tabs or add global keyboard shortcuts.
