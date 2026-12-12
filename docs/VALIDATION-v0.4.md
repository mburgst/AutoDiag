# Validation v0.4.0

Source-only development checkpoint. No .NET SDK found in the execution environment. No Windows native driver, GD101, or vehicle connected. The build, C# offline tests, Avalonia startup, GitHub Actions and real hardware path have not been executed. The strict envelope check may reject drivers that report an unexpected ExtraDataIndex. Do not remove the check without verifying the actual ABI. Actual engine route, ECU protocol, VAG routing and measurement definitions remain unverified. No full OEM scan, KWP2000/TP2.0 implementation or live cruise diagnosis yet.

New checks are included for typed read requests, all four UDS demo scenarios for each operation, wrong DID/service, empty vs missing DTC evidence, malformed DTC reply, RX envelope/indication/wrong ID/extra index, and module catalog provenance. These are source tests only until run. CI workflow extends offline smoke checks. No external repository was created or published. MIT is selected; historical provenance and dependency audit still required before public release.

Static packaging validation: see `docs/STATIC-CHECKS-v0.4.txt`.
