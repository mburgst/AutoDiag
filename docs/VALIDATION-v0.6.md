# Validation 0.6.0

Source checkpoint. Independent Python SQLite schema/query smoke test executed successfully, including schema version, persistence after reopen, ordering, foreign key rejection, invalid mileage/kind, restricted vehicle deletion and entry deletion. See `tools/check_history_schema.py` and `STATIC-CHECKS-v0.6.txt`. This does not test the .NET provider or application.

XML/XAML well-formedness, project/solution references, GUI command identifier references, navigation indices, example JSON and workflow YAML parsed statically. Native J2534 source and MIT license match v0.5.0 byte-for-byte. No new vehicle commands.

.NET SDK unavailable (`dotnet: command not found`); NuGet DNS failed. C# compilation, package restore and transitive license/security audit, SQLite provider integration tests, GUI start, history UI interaction and all adapter/vehicle tests remain pending. CI workflow prepared, not executed. No public repository or release created. No claim of independently audited clean-room process.

On Windows: restore, build, run Checks, smoke-test UI with synthetic history; then separately verify GD101. First actual hardware interaction only after explicit user approval under the existing safe stationary workflow. Check engine ECU identity and gateway protocol before implementing real GRA signal acquisition.
