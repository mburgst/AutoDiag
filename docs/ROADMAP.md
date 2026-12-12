# Roadmap

## 0.1 — delivered as source, awaiting local build
- Avalonia overview, modules, guided cruise, synthetic faults, driver discovery, JSON reports.
- Four demo cases, one-step and full-run CLI, simple static report replay.
- Minimal J2534 04.04 version probe, explicit user confirmation, matching bitness.

## 0.2 — bench validation
- Compile and smoke-test on user's Windows 11; verify actual GD101 vendor DLL/API/bitness. Native worker, bounded execution, process shutdown and errors. Mock native API tests.
- Define `IDiagnosticTransport` and read-service allowlist, separate protocol implementations and mock tests. Confirm actual Q5 engine code, ECU identifiers, transmission, installed modules.

## 0.3 — real stationary cruise diagnostic
- Confirm transport and gateway routing from documentation and ECU identification. Read-only DTCs from supported modules, decoded with documented definitions.
- Identify validated signal definitions for on/off, SET, RESUME, CANCEL, +/- (where separately available), brake and clutch if applicable. Compare idle and actuated samples; support polarity, timestamps, quality, unknowns. No assumed values from Ross-Tech generic group numbers.
- Compare Lenksäule and motor ECU where available. Check inhibition conditions, not just individual switch transitions. Report possible causes and verification steps, never an automatic parts replacement.

## 0.4 — other diagnostics
- Live values and time-series plotting, session recording/replay, SQLite, CSV/HTML exports. Cooling/temperature, battery, engine sensors; extend only with verified data definitions. Offline local analysis, JSON CLI interface for Codex.
- For any future road-data recording: configure while stationary; driver must not operate software while driving; separate approved passive workflow, not implemented in this version.
