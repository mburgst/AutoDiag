# Independent reference observations (v0.9.22)

CarPort documents GD101 as one of its tested J2534 adapters, with J2534 04.04 and manufacturer-specific CAN diagnostics. Source (accessed 2026-12-12): https://carport-obd.com/de/docs/supported-hardware . Its J2534 K-line support does not include KWP1281. This is a useful independent compatibility indication, not validation of AutoDiag or the delivered adapter. CarPort is entirely optional; AutoDiag does not launch, depend on, automate, or redistribute it.

## First vehicle session

1. Run `validate-offline.ps1` on Windows with .NET 10 installed; review failures before proceeding. No native driver operations are performed by this script. Restore requires internet or cached packages.
2. Install the original driver from the manufacturer. Follow `FIRST-HARDWARE-TEST.md` and the existing stationary consent checks. Do not have two diagnosis applications accessing the adapter at the same time.
3. If desired, independently observe reachable modules using CarPort's available read-only functions. Do not change settings, clear faults, actuate components, or purchase a license for AutoDiag development. Close the other tool before using AutoDiag.
4. Record your own observations only. Do not copy proprietary label files, diagnostics databases, raw proprietary catalogs, VIN, serial numbers, or personal identifiers. Note the actual observation time, software version, and a local pseudonym for the vehicle. Do not infer installation from reachability.
5. Prioritize logical VAG addresses 01 (engine), 03 (ABS), 16 (column), 19 (gateway). The ten-module catalog is not a full inventory and does not provide physical CAN routes. AutoDiag currently has no verified live VAG inventory scan; candidate observations must be explicitly available and correctly scoped. Standard OBD is not sufficient to label other modules unresponsive.

## Format

`autodiag.reference-scan.v1` includes source (`manual-unverified` or `simulation`), tool (`carport`, `autodiag`, `other`), toolVersion, vehicleAlias, capturedAt (offset required) and a bounded list of modules. Per module: logical address; reachability (`responded`, `negative`, `no-response`, `not-tested`); independent installation observation (`reported-present`, `reported-absent`, `unknown`); optional observed part number, software version and protocol (`uds`, `kwp2000`, `unknown` or null). Identity fields are only accepted when a response was observed. Use null rather than a guessed identity. Keep a negative response distinct from silence. An omitted module counts as not tested. Input fields are textual and must be manually reviewed for private information before sharing. A template's generated timestamp and alias are placeholders; replace with actual capture time and chosen local alias.

Two captures must have identical nominal vehicle alias and source class, different tool labels and distinct capture times. These fields do not independently authenticate the vehicle, tool, or acquisition. Compare operating conditions and scope manually. Exact textual equality is not verified identity. Different versions or formatting can account for disagreements. No route, hardware privilege, or confirmed fault can be derived from this data.

## CLI and desktop

```powershell
dotnet run --project src/AutoDiag.Cli -- reference-template carport
dotnet run --project src/AutoDiag.Cli -- reference-review examples/reference-baseline-demo.json
dotnet run --project src/AutoDiag.Cli -- reference-compare examples/reference-baseline-demo.json examples/reference-candidate-demo.json
```

In the existing Steuergeräte page, expand `Unabhängiger Steuergerätevergleich (offline)`. Load two JSON files or paste normalized data, compare, and optionally save to a new private JSON file. The result is invalidated on input changes. The example is wholly synthetic. This version does not parse a vendor-specific scan export; no external proprietary report format was reverse engineered. There is no automatic conversion of standard OBD evidence into VAG module reachability.
