# AutoDiag 0.2.0 — lokale Fahrzeugdiagnose-Workbench

**Entwicklungsprototyp, Quellcode. Kein verifizierter Build, kein Hardwaretest.** Vorgesehen für Audi Q5 8R (2010), 2.0 TDI, GODIAG GD101, .NET 10 und Avalonia. Kein Cloud-Dienst und kein Abo erforderlich. Alle Tempomat-, Steuergeräte- und Fehlerspeicheranzeigen bleiben Simulation. Neu: experimentelle standardisierte OBD-Momentaufnahme und echte Adapterprobe inklusive Versorgungsspannung, beide am GD101 noch nicht getestet.

## Build / Start (Windows 11)

.NET 10 SDK und NuGet-Zugang beim ersten Restore. Avalonia 11.3.23 aus v0.1.0 unverändert. In PowerShell im Projektordner:

```powershell
dotnet --info
.\build.ps1
.\start.ps1
```

Oder Solution `AutoDiag.slnx` in Rider / Visual Studio öffnen. Checks sind ein paketfreier Test-Runner, kein xUnit. `AGENTS.md` gibt Codex verbindliche Projektregeln. In dieser Erstellungsumgebung ist kein .NET SDK vorhanden; Quellcode und XML wurden statisch geprüft, Regressionstests wurden geschrieben, aber nicht ausgeführt.

## Neu: Messwerte und Replay

Im Tab Live-Daten Demo starten; 8 Messgrößen (Kühlmittel, Motorlast, absoluter Saugrohrdruck, Drehzahl, Geschwindigkeit, Ansaugluft, Luftmasse, Steuergerätespannung) mit Umschaltung, Zeitkurve und Min/Max/letztem Wert. Kaltlauf-Demo zeigt eine synthetisch zu niedrige Temperatur, keine reale Thermostatdiagnose. Max. 3600 Messrahmen; der Demo-Timer erzeugt ungefähr einen Rahmen pro Sekunde. Replay spielt einen Rahmen pro Sekunde ab, nicht die ursprünglichen Zeitabstände. Die Diagrammachse skaliert auf den sichtbaren Wertebereich; Min/Max werden daneben angezeigt. Fehlende Messwerte werden nicht als 0 dargestellt. JSON- und CSV-Export (bestehende Zieldateien werden überschrieben), Import mit Schema-/Quellen-/Qualitätsprüfung. Importdaten sind nicht kryptografisch authentifiziert.

```powershell
dotnet run --project src/AutoDiag.Cli -- telemetry --demo --seconds 120 --cold --out demo-telemetry.json
dotnet run --project src/AutoDiag.Cli -- replay demo-telemetry.json --csv demo-telemetry.csv
dotnet run --project src/AutoDiag.Cli -- cruise --demo --scenario resumeFault --out cruise-demo.json
dotnet run --project src/AutoDiag.Cli -- assess cruise-demo.json
```

CLI `status`, `drivers`, `scan --demo`, `faults --demo`, `cruise --demo`, `report FILE` weiterhin verfügbar. CLI gibt JSON auf stdout, Fehler auf stderr und Exitcode 1 aus. `assess` liefert Beobachtung, Hypothese und nächsten Prüfschritt. Die Quellenkennzeichnung bleibt Simulation.

## Erster Anschluss des GD101: ausschließlich Probe

1. Offiziellen Treiber passend zum exakten GD101-Modell installieren: https://godiag.com/pages/download/godiag . Keine fremden DLLs verwenden.
2. Fahrzeug steht, Feststellbremse aktiv, Zündung aus. Adapter gemäß Herstelleranleitung einstecken und per USB verbinden. Für ECU-Abfragen später Zündung ein, Motor aus, stabile 12-V-Versorgung. Nicht parallel andere Diagnosesoftware betreiben.
3. Treiber anhand der Registry erkennen; DLL-Architektur (x86/x64) prüfen. Registry bedeutet nicht verbunden.
4. Passend zur DLL den CLI-Worker veröffentlichen (Beispiel x86):

```powershell
.\publish-probe.ps1 -Architecture x86
.\artifacts\probe-x86\AutoDiag.Cli.exe drivers
.\artifacts\probe-x86\AutoDiag.Cli.exe probe '<exakte ID aus drivers>' --confirm
```

Alternativ im GUI-Hardwaretab nach Treibern suchen, passenden Eintrag wählen, bestätigen und Probe ausführen. Die GUI startet den veröffentlichten Worker aus `artifacts/probe-x86` bzw. `probe-x64`. Der 25-Sekunden-Timeout überwacht den nativen Kindprozess. Bei Timeout kein automatischer Retry: Adapterzustand prüfen, ggf. laut Herstelleranleitung neu verbinden. Prozessabbruch garantiert nicht, dass der Treiber alle Ressourcen sauber freigibt. Probe öffnet nur J2534 04.04, liest Versionen und, soweit vom Treiber unterstützt, OBD-Versorgung (READ_VBATT), schließt dann. Kein ECU-Kanal. Versorgung am OBD-Port ist keine kalibrierte Batteriediagnose.

## Experimentelle Standard-OBD-Momentaufnahme (erst nach erfolgreicher Probe und Prüfung!)

Vor Verwendung Quellcode und GD101-Treiberdokumentation lokal mit Codex prüfen. Nicht der erste Hardwarebefehl. Ausschließlich Fahrzeug im Stand, Motor aus, Zündung ein, stabile Versorgung. Explizite Bestätigung pro Aufruf. Keine Dauerabfrage. Keine Fahrversuche. Die Implementierung versucht genau einen standardisierten 11-bit ISO15765-4/500 kbit/s Pfad zum Motor-OBD-Responder 7E0/7E8; dies ist keine bestätigte Q5-spezifische Adressierung. Kein Fallback, kein Adressscan. Bei fehlender Unterstützung abbrechen. Die konservative Freigabe am OBD-Anschluss (11,8–15,5 V) ist ein selbst gewähltes Sicherheitslimit, keine Herstellerspezifikation. Bei fehlender Bitmap oder Treiberfehler Abbruch. Nur unterstützte Mode-01-PIDs; keine anderen Diagnosedienste. Keine DTC-Löschung, Codierung, Stellgliedtests oder Programmierung.

```powershell
.\artifacts\probe-x86\AutoDiag.Cli.exe obd-snapshot '<exakte ID aus drivers>' --confirm-stationary --out snapshot.json
```

`obd-snapshot` speichert eine Momentaufnahme. Import im Live-Daten-Tab; keine automatische reale Abfrage aus der GUI. Fahrzeugidentität bleibt ausdrücklich unbestätigt. Keine konkrete Aussage über Tempomat oder Thermostat ohne OEM-Messwerte und Betriebsbedingungen. Read-only im diagnostischen Sinn: Die standardisierte Abfrage und ISO-TP-Flow-Control senden Daten auf den Bus, ändern aber keine ECU-Konfiguration. Der native Code ist noch ungetestet. Nicht mit einem beliebigen Fahrzeug oder bei eingeschaltetem Motor ausprobieren.

## Was als Nächstes fehlt

- VAG-spezifischer Scan, DTC-Abfrage, ECU-Identifikation und validierte UDS-/KWP-/TP2.0-Messwertdefinitionen, besonders für die Tempomatprüfung. Kein Ratescan über DIDs. Ross-Tech weist ausdrücklich auf ECU-abhängige Messwertblöcke/UDS hin. Motorcode, Schaltung und ECU-Teilenummer/Softwarestand bestimmen.
- Reale fortlaufende Messwerte mit Zeitstempel je Wert, native Transporttests mit Mock-Treiber und GD101, echte Replay-Zeitbasis, robuste Logging-/Session-Datenbank (SQLite), HTML-Berichte.
- Build, GUI-Start und Regressionstests lokal ausführen. Hardwarefehlerbehandlung am GD101 verifizieren.

Quellen: `docs/PROTOCOLS.md`. Änderungen: `docs/CHANGELOG.md`.
