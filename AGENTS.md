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

## Version 0.2.0 — ersetzt ältere Aussagen zum Probe-Umfang
- `probe` ist ein 25s überwachter separater Prozess; zusätzlich ausschließlich READ_VBATT. Die GUI nutzt denselben veröffentlichten CLI-Worker. Kein ECU-Kanal bei Probe.
- `obd-snapshot` ist ein experimenteller, noch nicht validierter Mode-01-Leser. Vor dem ersten Einsatz Build und Checks ausführen, Treiberprobe erfolgreich durchführen, Herstellerdokumentation und ABI prüfen, dann ausdrückliche Zustimmung des Nutzers für genau einen Snapshot im Stand einholen. Keine anderen Services oder Adressen ergänzen ohne Belege. Interne Workerbefehle nie direkt verwenden. Keine parallelen Diagnosen. Bei Timeout oder Spannungs-/Kommunikationsfehler stoppen, keine automatischen Retries.
- `telemetry`, `replay` und `assess` unterstützen offline Simulation, JSON/CSV und strukturierte Hypothesen. Import ist keine unabhängige Herkunftsverifikation. Reale Momentaufnahme bleibt vom simulierten Tempomatbericht getrennt. Das GUI-Diagramm ist nicht für Fahrversuche freigegeben.
- `docs/PROTOCOLS.md` enthält Quellen und offene Fahrzeuginformationen. Keine erfundenen OEM-Messwertadressen. Die vorherige Roadmap wird durch den neuen Changelog und README ergänzt.

## v0.3.0 additions
- `plan`, `signal-assess`, `telemetry-review`, `dtc-decode`, `workshop-html` are offline commands. Manual normalized signals are `manual-unverified`, never live data. Preserve three-state signal evidence and release phase; don't force independent +/- signals if ECU combines them. A report is not a diagnosis of a failed part.
- `obd-faults <driver-id> --confirm-stationary` adds one experimental read-only Mode 03 request through the fixed existing transport. Only after confirmed successful adapter probe and Mode 01 path, explicit operator approval, driver ABI verification and tests. Do not interpret no response or error as an empty DTC list. Never run a live command merely to verify a build. No new OEM commands without verified definitions.
- GitHub CI is prepared, not run. No repository creation/publication without owner authorization. Keep private recordings outside the repo; gitignore is only a supplementary safeguard.

## Binding project policy (v0.4.0)
- MIT is selected by the owner. AutoDiag upstream is permanently intended to remain fully free and open source: no subscriptions, paywalls, paid feature unlocks, mandatory accounts or cloud services. Do not add monetization. MIT does not restrict downstream commercial redistribution.
- Independent implementation only; see `docs/CLEAN-ROOM.md`. Use documented protocol facts, not other projects' implementation code. No proprietary labels, assets or diagnostic databases. Verify dependency licensing before publishing. Do not claim formal independent audit.
- v0.4 introduces typed, read-only UDS requests and deterministic synthetic response test cases. The experimental `engine-uds` path is limited to the fixed, standard engine CAN route already used by Mode 01; it first verifies the PID 00 reply and performs one named UDS read only. This is not a verified VAG route or complete scan. Do not call it before local build, GD101 bench validation and explicit operator approval in a stationary vehicle. No session change, no security, no DID search, no retries. A negative response is evidence, not absence of faults. The GUI UDS workbench is offline-only.

## v0.5.0 additions
- `definitions`, `signal-decode`, `uds-trace`, `telemetry-compare` are offline-only. Local definition catalogs must match the exact module, part number, software version and protocol; only `synthetic` / `unverified` permitted. Never use a local definition as authority to construct an ECU request or establish a route. Do not copy proprietary label files. Record original provenance and independently verify each mapping before promoting it in a future, explicitly reviewed schema.
- `IOfflineReadTransport` is a deterministic offline response contract, not the native J2534 abstraction. 4 s / 8 pending budget models the existing UDS experiment; does not establish ECU timings. Trace result is always `offline-unverified`. Preserve distinction between deadline, missing final response, invalid and negative. Native path unchanged.
- Live-data page compares two metrics with independent Y axes and shared time window. Presets store view settings only. Same-frame values may originate from sequential queries. Do not imply physical simultaneity, a causal relationship or a confirmed fault from numeric correlation. No live continuous polling added.
- Next: build and run all checks, desktop smoke tests, native worker ABI/adapter gate; then verified Q5 identity/routes and documented GRA signals. Continue offline session history, local privacy controls and evidence-based plans; never relax MIT/free/independent implementation rules.

## v0.6.0 additions
- `AutoDiag.History` is local-only, independent of native transport. `history help` documents JSON commands. Manual profile association is not VIN authentication; OBD sources stay unverified. Require original capture timestamp for Mode-03 import; a failed DTC read never becomes an empty valid response. Never infer repair solely from absence of a code or a numeric comparison.
- Use history for explicit user-approved local archives only, not automatic uploads. Do not delete entries without user approval. Private export contains raw payload; use the strictly allowlisted `history share` for a reduced support summary and review before publishing. Database is unencrypted and deletion not secure erasure. Do not commit history files or exports.
- New SQLite package is a referenced open-source dependency, not copied project source. Review restored transitive licenses and advisories, including native packages, before releases. Keep upstream MIT/free, no premium dependencies. Build/checks and hardware gate remain priority. Next offline milestone 0.7: adaptive deterministic evidence workflow with typed next steps, no autonomous native diagnostics.

## v0.7.0 additions
- `agent help` and `history advise ENTRY_ID TOPIC` are offline, deterministic and not autonomous hardware control. `nextStep` is explanatory advice only, not a command, authorization or parts replacement recommendation. Never execute hardware based solely on a recommendation. Review exact source and current applicability with user. Separate manual, simulated and historical OBD evidence; do not combine them automatically. Manual gearbox/context is not independently verified. Missing data, unsupported signals and not-applicable signals differ.
- Historical review reads one selected local session; it does not change it or infer current faults. No automatic upload, no paid AI dependencies. Preserve independent implementation, MIT and permanently free upstream. Next: build and actual hardware gate, no guessed Audi addresses or undocumented services.

## v0.8.0 additions
- `driver-check DRIVER` parses the registered DLL without executing it; SHA-256 is not a trust or ABI assertion. `prepare-hardware.ps1` never opens the adapter; it prepares matching Windows worker and private local logs. Review manufacturer driver provenance and logs before sharing.
- `obd-route DRIVER --confirm-stationary` sends exactly one existing standard PID 00 request; only after successful probe and separate explicit operator approval. `route-decode HEX` is strictly offline and never eligible for live gate. Positive route is not VAG logical module identification. GUI requires successful probe and route before snapshot, then complete snapshot before DTC. CLI remains manually sequenced, not automatic authorization. No automatic retries or new OEM requests.
- See `docs/FIRST-HARDWARE-TEST.md`. Never claim the real GRA diagnosis is implemented. Build and actual GD101/ECU validation remain release blockers. MIT and permanently free independent upstream rules unchanged.

## v0.9.0 additions
- Backup/restore is local and never overwrites; deletion creates private unencrypted pre-delete backup. Do not describe as secure erasure. No automatic pruning. Do not publish backup or log data. No periodic backups or GUI database switch yet.
- Operational logging opt-in, metadata only, no raw payloads or arguments; process success is not ECU success. No changes to native diagnostic calls.
- Local Windows package only; no release before all gates in docs/RELEASE-GATES.md. Inventory is not complete SBOM. Resolve build/runtime and vehicle validation before new features. No publication without owner approval. MIT and no monetization unchanged.

## v0.9.1 additions
- `kwp-offline`, `tp20-offline`, `freeze-offline` are strictly offline; they cannot generate or send ECU commands. Keep `positive-option-unverified` for generic KWP identity (option need not echo), opaque OEM record values, explicit incomplete/invalid vs negative classifications. TP2 data reassembly is not a channel state machine. See `docs/LEGACY-PROTOCOLS.md`.
- Do not infer a real ECU identity, route, DTC repair or verified signal from user-supplied payload. No automatic live Mode 02 or KWP/TP2 requests; no code copied from other diagnostics projects. MIT/free rules unchanged. Use `docs/Q5-EVIDENCE.md` for first hardware handoff; prioritize local build and real GRA evidence before more speculative features.

## v0.9.2 additions
- `route-review FILE` is offline only. A bounded host-side timeline is added to existing PID 00 output, no new ECU services/routes. See `docs/ROUTE-TIMELINE.md`. Import normalizes source to offline-unverified and never authorizes hardware. Final response hex in private route exports is the existing payload; no full raw CAN trace, no automated upload. No claim that truncated or failed worker timeline is complete.
- `IOfflineRouteTransport` is a narrow replay contract only; general live transport abstraction remains open. GUI uses a matching worker with timeline support; do not bypass local build/Checks or hardware approval. Next real priority is local build, GD101 bench validation and documented gateway/module identity before actual GRA reads. MIT/free/clean-room policy unchanged.

## v0.9.3 additions
- `inventory-template` and `inventory-review FILE` are offline only. Logical Q5 addresses, external gateway status and raw UDS identity fields are separate; unknown/no-response is never interpreted as not installed. Imported evidence cannot establish a route or authorize hardware. No new native requests. Preserve private provenance and capture time; do not publish personal/raw vehicle evidence without review.
- UI now uses a single left tab strip and hardware busy controls; verify all pages and keyboard navigation on actual Avalonia build at minimum size and DPI settings. Telemetry caches visible/plot frame lists and calculates stats in one pass. No performance benchmark or runtime claim until tested. Continue MIT/free/independent implementation; build and GD101 validation still P0.

## v0.9.4 additions
- `digital-demo`, `digital-review FILE` and Digitalsignale GUI are offline/manual only; one normalized step per capture. Three ordered optional phase marks; missing stays null, pedal tests have no STG16 value. The elapsed time records operator entry, not independently verified ECU sampling. No automatic hardware reads or new routes. Never treat phase findings as confirmed OEM measurements, nor infer exact edges or continuous state from samples. Imports cannot be appended to as a new manual capture. JSON is private; review before sharing.
- Build/test and GD101 validation still P0. Keep native transport unchanged until verified. See docs/DIGITAL-SIGNALS.md and VALIDATION-v0.9.4.md. MIT, permanently free upstream and independent implementation unchanged.

## v0.9.5 additions
- `ui.user.json` under LocalApplicationData/AutoDiag is an allowlisted, bounded, presentation-only schema. Explicit save only, invalid files remain unchanged until user saves. Never persist hardware approval, routes, driver identities, recording data, or sensitive identifiers. Startup remains overview; no diagnostic side effects. English localization covers navigation, overview and settings, not the detailed diagnostic pages or CLI.
- Fault view displays the last valid experimental Mode-03 result (timestamp, responder, count) separately from synthetic demo faults; no new native calls. A filtered empty view is not proof of no DTCs; a missing/invalid response is not a valid empty result. Preserve invalidation on driver/worker changes and failed reads. Do not copy diagnostic databases or code. See docs/UI-PREFERENCES.md.
- Next P0: actual .NET build/Checks, Windows UI smoke tests incl. preferences, valid vs missing DTC views, GD101 bench validation and documented actual Q5 routes/definitions. Then measurement workbench (multi-chart, zoom/cursor, event markers), reports and release gate. MIT, permanently free upstream and independent implementation unchanged.

## v0.9.6 additions
- `measurement-review FILE SELECTION_JSON` is offline only. Numeric workspace uses an explicit snapshot, not autonomous polling. Preserve source, timestamps, quality, duplicate frame identity and missing values. Manual reference is not ECU target or manufacturer's threshold; no component diagnosis based on difference. Markers and reports can contain private data; review before sharing. No native changes. Build/checks and real GD101 evidence remain P0.

## v0.9.7 additions
- `fault-case-demo`, `fault-case-review FILE`, `fault-case-html FILE NEW_HTML`, `history fault-case BEFORE AFTER` and Werkstattbefund tab are offline only. Current/previous snapshots must be valid positive Mode 03 payloads or explicitly unavailable; only same nominal responder and chronological pairs compare. History requires same vehicle profile, source and kind. Manual association is not identity verification. Do not mix simulated and real observations.
- Mode 02 groups are manually associated; a matching PID 02 trigger code is not proof of cause/time or an authenticated link. No automatic joining to live telemetry. No auto-export, ECU request or hardware permission. Unknown codes remain unknown. HTML is private (timestamps and codes), not a public support bundle. Never claim a repair from non-recurrence.
- See docs/FAULT-CASES.md for the independently formulated, narrow code-to-topic requirements and provenance. No additional libraries or native requests. Build/checks and hardware validation remain P0 before real diagnostics; preserve MIT/free and no copied diagnostic implementation.

## v0.9.8 additions
- `dossier help`, `bench` and the Diagnoseakte tab are offline only. A case explicitly groups unverified evidence; never infer identity, simultaneity, causation, repair or hardware permission from it. Retain raw digital evidence for latest capture per step, and distinguish recommended from next undocumented. Notes are not signed/audit-immutable. Save private files outside the repository. No automatic live queries or uploads. See `docs/DIAGNOSTIC-DOSSIER.md`.
- Run build/tests and GUI smoke checks in `docs/DEVELOPMENT-CHECKS.md` before further live development. Product version now centralized; don't reintroduce hardcoded script versions. Benchmarks report actual local data only, no thresholds. Python checks are independent, not C# runtime validation. MIT/permanently free upstream/independent implementation unchanged. No public release without owner approval and verified hardware, dependency/provenance review.
- `dossier diff BEFORE AFTER` compares normalized primary observations and recommendation/journal changes, not all raw evidence. Matching source/topic only; chronology and identity are operator-assigned.

## 0.9.9 checkpoint (source only)
- VirtualEcuLab is application-level offline only: 49 deterministic combinations across named UDS reads; no native route, live permission or new services. Malformed offline hex now yields invalid without final data. Synthetic nested provenance retained.
- HypothesisWorkbench uses the same validated dossier revision; qualitative observations, counterevidence and open checks, no probabilities or part diagnosis. Missing paired signals cannot localize transfer; no invented OEM mapping. Coolant/battery only context. Fault correlation inside hypotheses remains open. GUI and CLI share evaluation. See docs/VIRTUAL-LAB.md.
- P0: perform actual SDK build and C# checks before any native work. No 1.0 until local software/driver/vehicle verification. Next offline: import mappings and persisted measurement workspaces, harden UI and release gates; prioritize Q5 hardware evidence when available. Preserve MIT/free/independent implementation.

## 0.9.10 checkpoint (source only)
- `csv-import CSV MAPPING NEW_JSON` and `workspace-review FILE` are offline; external recordings carry `external-csv-unverified`, blank values stay null, units/time mapped explicitly. Never treat a mapped CSV as trusted OBD evidence. Workspaces contain private raw normalized measurements and notes; do not publish. No automatic hardware permission, interpolation, or native calls. See docs/EXTERNAL-MEASUREMENTS.md.
- DTC and freeze-frame associations are separate qualitative checks, not causal claims. Dossier diff requires same primary source. Fixed duplicate DiagnosticHypothesis declaration by renaming the new type to EvidenceHypothesis; retain old demo contract. Static checker detects simple type collisions; not a compiler.
- P0: run real build and checks on Windows before hardware. Next offline candidates: validated diagnosis packages, source-aware event analysis, parser robustness. Keep MIT/free/clean-room rules. No publication or hardware requests without verification and authorization.

## 0.9.11 checkpoint (source only)
Delivered: declarative MIT-labelled offline JSON packages, bounded multi-condition measurement events with explicit provenance and gap handling, GUI import/review/marker/export, CLI and synthetic fixtures. No scripts, executable rules, ECU addresses, native commands or hardware permissions. Package and recording hashes are normalized serialization fingerprints, not authenticity proofs. P0 remains actual .NET build, regression checks, GUI smoke test and GD101 bench / verified Audi route and GRA measurements. Next offline: guided CSV mapping UI, configurable dashboard and multi-module scenario simulator; avoid further release claims until verified.

## v0.9.12 additions
- CSV wizard reads a bounded local text snapshot, explicit mapping, full validation before commit; preview alone never grants acceptance. Saved mapping is private and can contain the old relative-time origin: update it for each new recording. No new native requests. Imported data stays external-unverified.
- Dossier from measurement workbench uses the complete snapshot, not merely visible frames. Existing dossier replacement is explicit and unsaved content should be saved first. Topic/context selected in Adaptive Diagnosis. Investigation cross-links use shared evidence IDs only, preserve existing priorities and distinguish blocked/deferred/reviewed from pending. Never imply causality, probability, or repair. No automatic hardware permission.
- Actual .NET build, Checks, UI smoke test, GD101 bench and verified GRA definitions remain P0. Keep upstream MIT/free, independently implemented; no publication until authorized.
