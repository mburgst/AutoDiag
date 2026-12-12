# AutoDiag 0.1.0 — lokale Fahrzeugdiagnose-Workbench

**Status: Entwicklungsprototyp, Quellcode. Keine echte ECU-Diagnose implementiert.**

Erstes Ziel: Audi Q5 8R (2010), 2.0 TDI, GODIAG GD101. Oberfläche und CLI teilen sich dieselbe Diagnose- und Berichtsschicht. Keine Cloud, kein Abo. Die GUI startet immer in einem klar markierten Simulationsmodus.

## Start unter Windows 11

Voraussetzung: .NET 10 SDK (nicht nur Runtime), NuGet-Zugang beim ersten Restore. Avalonia 11.3.23 ist bewusst fest gepinnt (stabile 11er-Linie). In Rider/Visual Studio die `AutoDiag.slnx` öffnen oder PowerShell im entpackten Ordner starten:

```powershell
dotnet --info
dotnet build AutoDiag.slnx
dotnet run --project src/AutoDiag.Desktop
dotnet run --project tests/AutoDiag.Checks
```

Alternativ `./build.ps1` bzw. `./start.ps1` ausführen. Lokale Execution Policy beachten; keine globalen Sicherheitsregeln ändern. Der Check-Runner ist ein eigenständiges, paketfreies Testprogramm (kein xUnit-Runner). Für Linux lässt sich der Demo-Modus grundsätzlich ebenfalls bauen; hier nicht geprüft.

## CLI / Codex

```powershell
dotnet run --project src/AutoDiag.Cli -- status
dotnet run --project src/AutoDiag.Cli -- scan --demo
dotnet run --project src/AutoDiag.Cli -- faults --demo --scenario resumeFault
dotnet run --project src/AutoDiag.Cli -- cruise --demo --scenario resumeFault --out AutoDiag-demo.json
dotnet run --project src/AutoDiag.Cli -- cruise --demo --scenario noData --step resume
dotnet run --project src/AutoDiag.Cli -- report AutoDiag-demo.json
dotnet run --project src/AutoDiag.Cli -- drivers
```

`cruise` ohne `--step` simuliert alle Schritte. Mit `--step` genau einen Schritt; jede CLI-Ausführung beginnt eine neue Sitzung. JSON-Berichte können in der GUI auf der Seite Bericht geladen werden. Die UI hält eine lokale Demo-Sitzung im Speicher. Replay ist zunächst statische Berichtsanzeige, keine zeitbasierte Wiedergabe. Fehlerspeicher und Steuergeräteübersicht sind rein synthetisch.

## Wenn der GD101 da ist

1. Offiziellen Treiber passend zum exakten GD101-Modell installieren: https://godiag.com/pages/download/godiag (Modell und Treiberversion überprüfen). Keine unbekannten DLLs aus Drittquellen.
2. Fahrzeug steht, Feststellbremse aktiv, Zündung aus. Adapter gemäß Herstelleranleitung einstecken und per USB verbinden. Für die spätere ECU-Diagnose: Zündung ein, Motor aus, auf stabile 12-V-Versorgung achten. Kein Fahren während der Bedienung. Keine andere Diagnosesoftware gleichzeitig betreiben.
3. `drivers` aufrufen. Registry-Einträge, DLL-Pfade und PE-Architektur prüfen. Ein Eintrag bedeutet NICHT, dass der Adapter verbunden ist.
4. Wenn die DLL x86 ist, die separate CLI in x86 veröffentlichen; bei x64 entsprechend x64. Beispiel:

```powershell
./publish-probe.ps1 -Architecture x86
./artifacts/probe-x86/AutoDiag.Cli.exe drivers
./artifacts/probe-x86/AutoDiag.Cli.exe probe '<exakte ID aus drivers>' --confirm
```

Der letzte Befehl lädt ausschließlich die explizit gewählte, registrierte native J2534-04.04-DLL und ruft `PassThruOpen`, `PassThruReadVersion`, `PassThruClose` auf. Kein CAN-Kanal, keine ECU-Nachricht, kein Schreiben oder Löschen. Treiber 05.00 werden angezeigt, aber nicht geöffnet. Die DLL ist Drittanbieter-Code und ihr internes Verhalten wird nicht garantiert. Bei Fehler/Timeout abbrechen und Log prüfen. Falls der Hersteller eine andere Initialisierung fordert, diese zuerst dokumentieren. Keine zufälligen DLLs oder Registry-Einträge ausprobieren. Der Prozess muss die gleiche Architektur wie die DLL haben. Der Probe-Modus besitzt noch keinen externen Timeout-Watchdog; ein hängender Treiber kann den CLI-Prozess blockieren.

## Was noch fehlt

- Reale CAN/ISO-TP/UDS/KWP/TP2.0-Transportschicht, fahrzeugspezifische Adressierung und Messwertdefinitionen, echter ECU-Scan/DTC-Leser.
- Echte Live-Messwerte, Kurven, Freigabebedingungen, Fahrzeugprofil (Motorcode/Schaltung/ECU-Identifikation), dynamische Prüfpläne.
- SQLite, zeitbasierte Aufzeichnung/Replay, CSV/HTML-Export, GUI-Anbindung an isolierten Hardwareprozess.
- Verifikation des Builds auf einem Rechner mit .NET 10 SDK und aller nativen Aufrufe am GD101. In der Erstellungsumgebung fehlte das SDK und Internetzugang zum Restore. Kein Binärrelease.

## Struktur

- `AutoDiag.Core` — Modelle, synthetische Signalquelle, Prüfsitzung, JSON.
- `AutoDiag.J2534` — Windows-Registry, PE-Architektur, minimaler Versionsprobe-Wrapper.
- `AutoDiag.Cli` — maschinenlesbare Befehle mit Fehlern auf stderr und Exitcode 1.
- `AutoDiag.Desktop` — Avalonia, MVVM mit `INotifyPropertyChanged` / `ICommand`.
- `AutoDiag.Checks` — kleine Regressionstests ohne zusätzliche Pakete.
- `AGENTS.md` — Arbeitsregeln für Codex; `docs/ROADMAP.md` — nächste Schritte.

Referenzen: https://www.nuget.org/packages/Avalonia.Desktop/11.3.23 ; https://www.scandoc.de/en/develop/j2534/j2534_functions.html ; https://wiki.ross-tech.com/wiki/index.php/Checking_Cruise_Control_using_Measuring_Values
