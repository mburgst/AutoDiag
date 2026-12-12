# Codex project instructions

AutoDiag is a local .NET 10 / C# / Avalonia diagnostic workbench for Audi Q5 8R 2010 and GD101. Work in the repository; preserve GUI and JSON CLI as two consumers of one core. Start with `dotnet build AutoDiag.slnx`, then `dotnet run --project tests/AutoDiag.Checks`. Fix compilation errors before hardware work. Never claim untested code or measurements are verified.

## Safety and evidence
- Default to simulation. Never silently substitute simulated data for real readings. Reports must identify source and distinguish missing from negative results.
- No ECU writes, security access, coding, adaptation, DTC clearing, actuation, firmware flashing, arbitrary raw-command UI, or emissions defeat. No changes to vehicle security or safety functions.
- Only approved, documented read queries after user explicitly agrees to live diagnostics in a stationary vehicle. No active work during driving. Stop if voltage unstable or communication errors recur. Do not brute-force ECU addresses/DIDs. No simultaneous use of other diagnostic programs.
- Current hardware probe only opens the user-selected installed driver, reads versions, closes. Do not auto-run native calls. Check bitness, manufacturer documentation, status codes, and use an isolated worker with watchdog before extending.
- Ask user for exact engine code, transmission and ECU identity when needed; do not assume physical bit mappings or OEM DIDs. Prefer documented data definitions; record source, ECU software version, scaling, units, freshness and uncertainty.
- Record raw evidence with timestamps; protect VIN and other personal data. No upload without permission. A non-changing signal alone does not establish a defective component.

## First local work session
1. Check SDK and restore/build all projects. Run Checks. Start GUI and validate scenario changes, step progress, reset, JSON export/import, missing-data behavior, dark/light theme.
2. When user connects GD101, list registry entries via `drivers`. Return driver name, architecture, API and path. Ask before running `probe ... --confirm` (the native call may hang); use matching CLI build. Capture JSON/errors.
3. Based on results implement the next layer with mocked transport and tests first. No guessed protocol frames sent to the vehicle. Keep core independent of GUI and native library. Add source-linked vehicle definition files; do not hardcode unverified values.
4. In all reports separate observed facts, plausible explanations, and recommended follow-up. Explain limitations. No diagnosis by synthetic scenario.
