# GD101 / Q5: first hardware test (v0.8)

Status: development source, not a verified diagnostic product. No live hardware test was conducted during development. Do not execute live commands merely to test software. The vehicle remains parked, secured, engine off, ignition on for ECU reads. Do not interact with diagnostics while driving. Disconnect other diagnostic tools. No retries or alternative bus scans when a step fails.

## A. Offline preparation

1. Install .NET 10 SDK and the GD101 Windows driver from the manufacturer: https://godiag.com/pages/download/godiag . Do not use third-party repackaged DLLs. No driver is bundled. Review publisher and file origin before native execution.
2. From project root run `dotnet run --project src/AutoDiag.Cli -- drivers` (after successful restore/build) or `./prepare-hardware.ps1 -Architecture x86`. The default x86 is an assumption, not a known property of your actual GD101. Select x64/arm64 if the registry/PE report requires it. The script runs restore, build, offline checks, publish, status and registry discovery; it never opens hardware. Local logs go to `%LOCALAPPDATA%/AutoDiag/preflight/`. Logs can contain paths and other local identifiers; review before sharing.
3. Launch GUI via `dotnet run --project src/AutoDiag.Desktop -c Release --no-build`. Verify navigation, theme, demo workflow and history. On hardware tab select the exact installed J2534 04.04 driver; worker path must match architecture. Click static DLL inspection (no adapter access).
4. Review SHA-256, API, architecture and candidate status. A hash identifies the file bytes only; it is not a signature/trust check. Confirm GD101 ABI from vendor evidence. Do not use unsigned/untrusted DLLs just because the parser accepts them.

## B. Individual supervised tests (each explicitly authorized)

In GUI use the Hardware page. CLI equivalents, with the architecture from A:

```powershell
$worker = '.\artifacts\probe-x86\AutoDiag.Cli.exe'
& $worker drivers
$id = 'REPLACE WITH EXACT REGISTRY ID'
& $worker driver-check $id
```

Once attached and authorized, `& $worker probe $id --confirm` reads adapter firmware, API and OBD supply voltage, but opens no CAN channel. API must be 04.04 and voltage in the conservative development range 11.8–15.5 V; this is not a battery health test. If the check fails, stop and investigate.

After a successful probe and explicit approval for a separate stationary ECU request, run `& $worker obd-route $id --confirm-stationary`. This transmits one existing standard Mode 01 PID 00 request on the fixed candidate engine route (11-bit CAN ISO15765, 500 kbit/s, 7E0/7E8). A positive six-byte bitmap identifies this route only. Timeout, negative response, malformed reply, or driver error stops the workflow. No automatic alternative protocol or address scan. Pending without final reply becomes no-final-response; pending-limit is an error. GUI requires positive route evidence before snapshot. CLI sequences are operator-controlled, not a persistent authorization gate.

After review, explicitly authorize the existing `obd-snapshot` command separately, then `obd-faults` only after a successful complete snapshot. Positive empty standard DTC response is not a full vehicle scan. `engine-uds` remains an additional experimental CLI-only path, not part of this initial gate. Do not invoke it until the standard route and driver behavior have been reviewed.

## C. Evidence for actual GRA diagnosis

Record engine code, gearbox (manual/automatic), exact ECU identity and software version, source of module routing, exact signal definitions including polarity, and original raw evidence. The logical addresses 01/03/16/19 are candidates, not CAN arbitration IDs. No KWP2000/TP2.0 or VAG gateway path is currently implemented. Do not send guessed OEM queries. If you have legitimate access to another diagnostic tool, manually recorded values may be imported into the existing signal matrix, clearly labelled manual-unverified. The current tool alone cannot yet perform a real GRA signal capture.

## D. Failure interpretation

- Missing driver: verify installation, registry view, API and absolute DLL path.
- Architecture mismatch: publish correct worker, not a random replacement DLL.
- Native worker timeout: no automatic retry; ensure worker exited, inspect connection, then manually reconnect if appropriate.
- Unsupported/unstable voltage: no ECU queries; check vehicle supply.
- No route reply: protocol, filter, ignition and adapter behavior are open hypotheses; not proof of a defective ECU or cruise switch.
- Positive route but later incomplete snapshot: stop, preserve evidence and inspect; no OEM request escalation.

Share only reviewed, relevant logs. Do not publish VIN, file paths, identifying details, or raw dumps indiscriminately.
