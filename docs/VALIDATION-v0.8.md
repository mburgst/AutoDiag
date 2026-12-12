# Validation 0.8.0

Actually executed: 10 XML documents parsed, 11 project references resolve, 50 distinct GUI command binding names found in desktop source (not a XAML compilation); JSON/YAML syntax parsed; MIT LICENSE byte-identical to 0.7.0; Python SQLite schema checker passed.

Not executed: .NET build (dotnet absent; api.nuget.org DNS resolution failed), C# regression tests, PowerShell script, UI, native DLL calls, vehicle communication, license/provenance audit. New route and malformed-DLL tests are source only. No driver or vehicle was accessed. The source change is a hardware-preparation milestone, not hardware validation.

Decisions: fixed existing candidate 7E0/7E8 path only; no new OEM queries; x86 default for preparation script, actual GD101 architecture unknown; GUI gate is in-memory only, CLI requires supervised manual sequence. SHA-256 does not establish trust. See FIRST-HARDWARE-TEST.md.
