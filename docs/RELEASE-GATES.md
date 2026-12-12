# Release gates (not passed yet)

- [ ] Build/test on supported operating systems; manually verify GUI startup and workflows, including backup and restore, cancellation, simulation labels.
- [ ] Validate installed GD101 DLL and adapter ABI, real standard OBD evidence, documented OEM route and exact GRA signals. Explicitly document supported vs unsupported scope.
- [ ] Review independent implementation provenance of entire history. No third-party diagnostic code, assets, definitions or DLLs in repository.
- [ ] Generate full distribution SBOM (including native runtime components) and review all licenses/notice requirements; inventory alone is insufficient. Verify direct/transitive vulnerabilities and any native dependency advisories. Do not assume MIT covers dependencies.
- [ ] Review data handling and exported files; no VIN/raw diagnostic data, local databases, personal logs or proprietary files in public archive. Verify no hidden local build metadata leaks.
- [ ] Test portable self-contained packages on clean Windows, matching worker architecture; no vendor driver included. Verify hashes and documented prerequisites.
- [ ] Owner approval before public publication, release tags or GitHub repository creation. No paid AutoDiag features, accounts, ads or cloud dependency.
