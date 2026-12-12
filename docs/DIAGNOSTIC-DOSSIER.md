# Diagnoseakte / Diagnostic dossier (v0.9.8)

Goal: the offline assistant should maintain an explicit, inspectable working case instead of just showing isolated results. Everything works without an AI service. Codex may consume the JSON, but it does not gain a hardware permission.

## UI workflow (German detail page)

1. In Adaptive Diagnose select gearbox (`unknown`, `manual`, `automatic`) for cruise, or topic `coolant`/`battery` and matching operating context for the current telemetry recording.
2. In Diagnoseakte start a case from the signal matrix or the telemetry recording. Alternatively load the separate synthetic demo or open a saved case. Starting/opening replaces the current in-memory case; save first if needed.
3. For cruise: complete all three phase markers in Digitalsignale. Choose **Digitale Phasen übernehmen** in the case. The latest capture for this step is retained, and its three normalized phase samples replace the matching signal rows. No continuous signal is inferred. Updating the entire matrix explicitly clears retained digital associations. Save distinct revisions if you want to retain the replaced raw capture.
4. Optionally select a compatible Werkstattbefund and explicitly attach it. The software does not authenticate that the evidence belongs to the same vehicle or time. Simulation and manually assigned/experimental records are kept separate.
5. The recommendation is independent of the notebook. Select a step and record `reviewed` (documented, not necessarily passed), `blocked`, or `deferred`. The next undocumented step is displayed separately from the top recommendation. Changing evidence or context changes the SHA-256 revision and invalidates prior review associations; prior notes stay visible. A repeated note for the same revision and step replaces that note, so the journal is not an immutable event log.
6. Save a private JSON case to a local path. HTML output contains symptom, observations, freeze frames, next checks, notes, provenance and limitations; review it before sharing. Neither file is anonymized or encrypted. No automatic save/upload. Do not commit cases to GitHub.

### Local vehicle association

For a manual dossier, open **Lokales Fahrzeugprofil** in Diagnoseakte, load profiles from Fahrzeughistorie and select the intended profile. IDs are displayed alongside profile labels. **Gesamte Akte diesem Profil zuordnen** explicitly associates the entire current dossier and its existing archive with that ID. Verify that each observation belongs to that vehicle and context before assigning it. The cockpit and private reports display the ID. The association creates a new revision and retains earlier notes as historical. An assigned case cannot be moved to another profile through this workflow. Begin a separate case for a different vehicle. The association is a local operator declaration. It gives no ECU identity, VIN verification or vehicle-access authorization.

`history bind-dossier VEHICLE_ID CASE NEW_FILE [--db PATH]` checks that the profile exists in the selected database and saves a new private dossier. A bound file can be read on another computer as a declared association. Optional `vehicleProfileId` fields are omitted for older unbound dossiers and archives, preserving their revision. A pre-association reader will reject files containing the new field. If one file is bound, the other needs the same ID for `dossier diff`, `repeat-signals` and `dossier archive-signals`. Existing unbound files can still be compared under the previous source and topic checks. Simulation remains separate.

## CLI examples (PowerShell, from repository root)

```powershell
dotnet run --project src/AutoDiag.Cli -- dossier review examples/dossier-demo.json
dotnet run --project src/AutoDiag.Cli -- dossier merge-digital examples/dossier-demo.json examples/digital-resume-demo.json AutoDiag-case.json
dotnet run --project src/AutoDiag.Cli -- dossier html AutoDiag-case.json AutoDiag-case.html
```

`dossier help` describes the other operations. The `note` operation requires the full current revision (returned by `review`), step ID, disposition, note text, and a new output file. CLI writes never overwrite existing files. The GUI uses the native save dialog and overwrite prompt. Use actual operator evidence only for a manual case, not copied demo signal CSV. Manual input provenance is not independently verified. Revision hashes are change detection, not signatures or authentication. The rule revision must be incremented when changing the rule semantics. Older notes do not prove a check was performed. No automatic cross-session causal inference, vehicle identity authentication or part replacement decision.

## Implementation and provenance

New code uses existing original AutoDiag Core rules, DigitalSignals, SignalMatrix, Telemetry and FaultCases. No competitor implementation, label database or assets. No new package dependency. The data format is `autodiag.dossier.v1`; `autodiag.dossier-review.v1` is analysis output, not editable input. Import is capped at 16 MiB, 10 digital captures (one per step), 200 notes; nested telemetry/digital/fault limits apply. Unknown/duplicate JSON properties are rejected on the dossier path. A successful offline evaluation grants no hardware authorization. A complete case is not a complete vehicle scan.

## Revision comparison

Use `dossier diff BEFORE AFTER` or **Frühere Akte zum Vergleich öffnen**. The selected file is the earlier revision by operator choice, not a verified timestamp. Comparison covers normalized primary evidence and added/removed/changed recommendations or journal entries; it does not compare all raw bytes or all freeze frames. Only matching source and topic accepted; no independently confirmed vehicle identity. A recommendation that no longer appears does not establish a successful repair.
