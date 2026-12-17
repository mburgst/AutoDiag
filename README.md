# AutoDiag 0.9.26 — lokale Fahrzeugdiagnose-Workbench

**GD101-Treiber prüfen** · Unter **Hardware → Treiberdatei offline prüfen** den lokalen DLL-Pfad eingeben und **Datei prüfen** wählen. Stimmt die Datei mit dem geprüften V2.3-Abbild und allen zehn Adressen überein, zeigt AutoDiag den [echten Sandbox-Ladebefund vom 17.12.2026](docs/Q5-DIAGNOSEWEGE.md). Die Prüfung liest nur die Datei. Der [native Entwicklertest](docs/DRIVER-LIFECYCLE.md) verwendet eine separate Testbibliothek.

**Gateway 19 offline testen** · Im lokalen Windows-Paket unter **Steuergeräte → Gateway 19 überwacht simulieren** den Ablauf mit einer einzelnen Identitätsanfrage ausprobieren. **Gateway-Spur öffnen …** prüft eine [einzelne 1A-9B-Anfrage](examples/gd101-gateway-first.json) oder die [längere Spur ab 1A 9F](examples/gd101-gateway-trace.json). Beide Beispiele sind erfunden. Der [konkrete Audi-Kanal](docs/Q5-DIAGNOSEWEGE.md) bleibt unbestätigt und für Live-Abfragen gesperrt.

**GD101 offline testen** · Unter **Steuergeräte → J2534 simulieren** prüft AutoDiag den nativen Aufrufweg mit lokalen Testfunktionen. **TP-Aufnahme öffnen …** zeigt mögliche Zielnummern aus einer einzelnen Aufzeichnung. Ein Beispiel ist [gd101-tp20-observation.json](examples/gd101-tp20-observation.json).

**Q5 8R ohne CarPort** · Unter **Steuergeräte → Diagnosewege anzeigen** stehen die [Protokollhinweise für 19, 03 und 16](docs/Q5-DIAGNOSEWEGE.md). **TP 2.0 simulieren** prüft den KWP2000-Dialog offline. Die [ELM-UDS-Simulation](docs/GRA-MODULBEFUNDE.md) ist separat verfügbar. Der reale GD101-Zugriff auf diese drei Ziele bleibt gesperrt.

**Tempomat und Fehlerspeicher** · Unter **Fehlerspeicher → Tempomat** spielen **03 ABS simulieren** und **16 Lenksäule simulieren** die [Identifikation und Fehlerabfrage am virtuellen Modul](docs/GRA-MODULBEFUNDE.md) durch. Vorhandene normalisierte CAN-Aufnahmen und externe Referenzbefunde lassen sich getrennt öffnen. Die echten Audi-Diagnosewege bleiben offen.

**Wo verbinde ich den GD101?** Oben **OBD-Adapter verbinden** anklicken. Beim ersten Einstieg öffnet sich die USB-Auswahl. **Anschlüsse suchen** zeigt passende Geräte unter Windows. Den eigenen GD101 auswählen, die einmalige Prüfung im Stand bestätigen und **Kennung und Spannung lesen** drücken. [Anleitung und Grenzen](docs/ELM327.md).

**Fehlerspeicher auslesen** auf der Übersicht öffnet die [ELM327-Vorbereitung](docs/ELM327.md). Den GD101 auswählen und die einmalige Fahrzeugabfrage im Stand ausdrücklich bestätigen. Nach passender PID-00-Antwort und Spannungsprüfung liest AutoDiag gespeicherte abgasbezogene Standardcodes von 7E8. Kein Audi-Komplettscan. Die Live-Abfrage von Tempomathebel und Bremspedal am Q5 steht noch aus.

**ELM327-Einzelbefund** · [Kennung, Spannung und Abschluss offline prüfen](docs/ELM327.md). Desktop und CLI lesen eine private Antwortdatei, gleichen Werte mit den empfangenen Bytes ab und erstellen auf Wunsch ein Prüfblatt. Das Standprotokoll kann den einzelnen Spannungspunkt direkt übernehmen.

**Vor dem Anschließen** · [Worker offline prüfen](docs/GD101-STANDTEST.md) unter **Hardware**. Der Test misst den lokalen Start der gewählten AutoDiag-CLI und prüft ihre Statusantwort. Im entpackten Paket unterstützt die CLI `worker-check j2534` und `worker-check elm`. Das Ergebnis liefert keine Hardwarefreigabe.

**Q5-Standtest dokumentieren** · [Digitales Standprotokoll](docs/Q5-STANDPROTOKOLL.md) unter **Berichte → Q5 · Standprotokoll und Gegenprobe**. Über **Zwei Starts simulieren** das unterschiedliche Verhalten bei gleicher Ausgangsstellung durchspielen. Eine vorhandene Spannungsreihe lässt sich über **Aktuelle Messreihe übernehmen** als feste Kopie zuordnen.

**J2534-Abbruch einordnen** · Optional die nächste vorbereitete Adapterprobe lokal protokollieren. [Probenjournal auswerten](docs/GD101-STANDTEST.md) oder mit der CLI über `probe-review --journal DATEI.jsonl` prüfen. Ein Zeitlimit des Workers allein belegt keinen Fehlercode des Treibers.

**Für den Standtest ausdrucken** · [Q5-Standprotokoll](docs/Q5-STANDPROTOKOLL.html). Unter **Berichte** eine gespeicherte Spannungsreihe auswerten. Unter **Signalvergleich** einen privaten Prüfplan aus zwei GRA-Zyklen erstellen.

**Sporadischer Tempomatausfall** · Unter **Signalvergleich → Vergleich simulieren** prüfen, ob eine Auffälligkeit nur beim gemeldeten Ausfall, nur bei funktionierender GRA oder in beiden Zyklen vorliegt. [Signalmonitor mit sechs Offline-Beispielen](docs/GRA-ZYKLEN.md).

**Für den nächsten Q5-Termin** unter **Hardware → J2534 → Standtest simulieren** den Ablauf ohne Kabel üben. [Kurzanleitung zum GD101](docs/GD101-STANDTEST.md). Die Hardwareansicht trennt Adapterprobe, Spannungsreihe und einzeln bestätigte Fahrzeugabfragen. Für alle experimentellen CLI-Fahrzeugabfragen sind DLL-Pfad und SHA-256 der geprüften Treiberdatei erforderlich.

**Steuergeräte und Tempomatsignale offline prüfen** unter **UDS / OEM → Ablauf simulieren**. Neun Fälle zeigen den Abgleich von Teilenummer und Softwarestand, Hebelwerten in 01 und 16 sowie zwei Bremskanälen in 01. [Aufnahmen, Einzelantworten und CLI](docs/GRA-CAPTURE.md). Die tatsächliche Audi-Belegung und die Live-Erfassung fehlen noch.

**Entwicklungsprototyp, Windows-Offline-Build geprüft.** Vorgesehen für Audi Q5 8R (2010), 2.0 TDI, GODIAG GD101, .NET 10 und Avalonia. Kein Cloud-Dienst und kein Abo erforderlich. Die OEM-Tempomatdiagnose bleibt Simulation bzw. manuelle Auswertung. Die Steuergeräteliste enthält unbestätigte Kandidaten, keinen Scan. Beide J2534-Adapterproben endeten beim Öffnen mit Timeout. Die experimentellen Fahrzeugabfragen über AutoDiag stehen noch aus. Der [Entwicklungsstand](docs/CODEX-STATUS.md) dokumentiert die Laufzeitprüfungen und offenen Gates.

**GD101 offline ausprobieren** geht unter **Hardware → ELM327 · GD101 über USB → Simulieren**. Dieser zweite Verbindungsweg zeigt die ELM-Kennung und die Versorgungsspannung. Die Windows-Suche öffnet keinen Anschluss. Erst die bestätigte Einzelprobe sendet ATI und bei gültiger Kennung ATRV. [Anleitung und CLI](docs/ELM327.md)

Im aktuellen Entwicklungsstand lässt sich die manuelle GRA-Standprüfung gezielt starten und der Originalakte zuordnen. Eingabezeiten und gemeldete Nichtunterstützung bleiben pro Phase nachvollziehbar. Die Akte kann ausdrücklich mit einem lokalen Fahrzeugprofil verbunden werden. [Geführte Standprüfung](docs/GUIDED-RECOVERY.md) · [Diagnoseakte](docs/DIAGNOSTIC-DOSSIER.md)

## Neu in 0.9.26: Diagnose-Cockpit und Steuergerätehistorie

Die adaptive Diagnoseakte enthält eine gemeinsame, revisionsgebundene Arbeitsübersicht mit offenen, dokumentierten, blockierten und zurückgestellten Prüfungen, Datenqualität und zwei getrennten Empfehlungen (Prüfjournal und Messwertplan). Zeitliche Einordnung des Fehlerbefunds gegenüber der Messwertaufnahme, ohne Gleichzeitigkeit oder Kausalität zu behaupten. Steuergerätehistorie aus zwei bis 32 Aufnahmen desselben Werkzeugs (GUI zwei, CLI bis 32). Keine zusätzliche native Anfrage. [Dokumentation](docs/SESSION-AND-MODULE-HISTORY.md).

## Neu in 0.9.25: Recorderplanung, Triggeranalyse und elektrische Prüfhilfe

Virtuelle Mehrfach-Abtastraten mit begrenztem Auswahlbudget, Offline-Schwellenübertritte mit Hysterese und tatsächlichen Vor-/Nachlaufrahmen, Marker in der Messwert-Workbench, evidenzbezogene elektrische Prüfhilfe in Diagnoseakte und Bericht. Keine neuen ECU-Anfragen oder echte kontinuierliche Aufzeichnung. [Dokumentation](docs/RECORDER-AND-TRIGGERS.md).

## Neu in 0.9.24: Gezielte Messwerterfassung und ECU-Profile

Die adaptive Diagnoseakte enthält jetzt einen Messwertplan mit Abdeckung, fehlenden Signalphasen, explizit nicht unterstützten Werten und vorhandenen Messrahmenzeiten. Exakte ECU-Definitionsprofile, strikter Definitionsimport, GUI-/CLI-Integration und private HTML-Berichte. Keine zusätzlichen ECU-Anfragen. [Dokumentation](docs/MEASUREMENT-ACQUISITION.md).

## Neu in 0.9.23: Symptombezogene Prüfplanung und Standard-OBD-Befunde

Offline-Dokumentationsplan für Tempomat, Kühlsystem, Bordnetz oder allgemeine Diagnose aus unabhängigen Referenzbeobachtungen. Getrennte Auswertung von bestätigten, ausstehenden und permanenten DTC-Gruppen, Readiness/MIL und qualifizierten Prüfhinweisen. Keine neuen ECU-Anfragen. [Dokumentation und Quellen](docs/SELECTIVE-DIAGNOSIS.md).

## Neu in 0.9.21: Geführte Erfassung, Wiederherstellung und Worker-Journal

Die Diagnoseakte führt durch fehlende normalisierte Tempomatphasen; manuelle Aufnahme und Übernahme sind an die ursprüngliche Akte gebunden. Teilaufnahmen dürfen keine bekannten Phasenwerte entfernen. Optionaler lokaler Wiederherstellungspunkt pro übernommener Aktenänderung (zwei alternierende Dateien pro Sitzung, kein automatisches Öffnen). Strikte Signal-JSON-Prüfung und nicht überschreibender Export. Offline-Auswertung des Worker-Phasenjournals mit fehlenden Abschlüssen und abgebrochenen Zeilen. Keine neuen ECU-Anfragen. [Dokumentation](docs/GUIDED-RECOVERY.md).

## Neu in 0.9.19: Gemeinsame Empfangslogik und virtuelles Adapterlabor

Die bisherige native Empfangsschleife liegt jetzt in einer internen, mit synthetischen Treiberrückgaben testbaren Komponente. 16 deterministische PID-00-Szenarien prüfen Fehlerstatus, Nachrichtenanzahl, Envelope, Pending, Zeitlimit und Trace-Limit. GUI und CLI unterstützen das Offline-Labor. Die Hardwareansicht führt durch die Erstinbetriebnahme und überprüft Worker-Version, Architektur und Nachrichtenlayout vor den bisherigen Live-Funktionen. Keine zusätzlichen ECU-Anfragen, kein verifizierter GD101-Treiber oder OEM-Scan. [Dokumentation](docs/ADAPTER-LAB.md).

## Neu in 0.9.18: Persistente Evidenz und Diagnoseabläufe

Workflow-Pakete gehören zur jeweiligen Diagnoseakte und anwendbare Phasen erscheinen im Prüfjournal. Ein Archiv wiederholter normalisierter Tempomatprüfungen hält veränderte, unveränderte und fehlende Beobachtungen auseinander, ohne aktuelle Primärevidenz zu ersetzen. Zusätzliche Prüfhinweise und Hypothesen, zwei weitere Beispiel-Workflows (Kühlsystem/Bordnetz), Ctrl+K-Funktionssuche und nicht überschreibende, gestufte Akten-/HTML-Speicherung. [Dokumentation](docs/PERSISTENT-EVIDENCE.md).

## Neu in 0.9.17: Korrelation, Funktionssuche und virtuelles Messlabor

Paarweise Pearson-Korrelation von Messwertniveaus und Änderungsraten mit expliziter Stichprobenqualität. Sechs reproduzierbare Kühlsystem-/Bordnetz-Szenarien in Workbench und Akte. Zweisprachige gruppierte Funktionssuche über alle 19 vorhandenen Ansichten. Strengere Validierung eigenständiger Telemetrie-Dateien. Keine neue Hardwareabfrage. [Dokumentation](docs/CORRELATION-AND-NAVIGATION.md).

## Neu in 0.9.16: Deklarative Diagnoseabläufe und Wiederholungsprüfung

Offene JSON-Workflow-Pakete mit bedingten Phasen und Evidenz-Gates, Standardpaket für RESUME, lokaler Import in die Diagnoseakte, JSON-CLI. Wiederholte normalisierte Tempomatsignale werden in veränderte, gleiche und unzureichende Beobachtungen eingeteilt. Kein Hardwarezugriff. [Dokumentation](docs/DECLARATIVE-WORKFLOWS.md).

## Neu in 0.9.15: Instrumente und Zeitreihenqualität

Vier Messwertprofile für Kühlsystem, Bordnetz, Luft/Ladedruck und Verbrauch/Betrieb. Instrumentenkacheln zeigen Cursor B, dessen tatsächlichen Zeitstempel und Qualität. Die Offline-Zeitreihenanalyse erkennt Lücken, doppelte Zeitstempel, konstante Stichprobenfolgen und die größte beobachtete Änderung; keine Interpolation oder automatische Bauteildiagnose. [Dokumentation](docs/INSTRUMENTS-AND-SERIES.md).

## Neu in 0.9.14: Ereignisevidenz und Reparaturvergleich

Gleiches Offline-Regelpaket auf zwei zeitlich getrennte Aufnahmen anwenden. Unbekannte Werte, Zeitlücken und zu kurze Beobachtungen begrenzen die Aussage. Ereignisregeln in Messwertakten übernehmen, neu berechnen und im Hypothesenmanager, Prüfjournal und HTML-Bericht anzeigen. Kein Reparaturnachweis. [Dokumentation](docs/REPAIR-COMPARISON.md).

## Neu in 0.9.13: virtuelles Gesamtfahrzeug (GRA)

Sieben zusammenhängende synthetische Szenarien; elf schrittweise erfassbare Beobachtungen. Die bestehende Akte, Hypothesen und Prüfschritte werden tatsächlich im Core ausgewertet. Ein separater, rein synthetischer Modellvergleich zeigt, welche noch nicht ausgeführten Prüfungen die verbliebenen Labormodelle unterscheiden können. Keine Aussage über reale Fehlerwahrscheinlichkeiten oder Audi-CAN-Adressen. [Dokumentation](docs/VIRTUAL-VEHICLE.md).

## Neu in 0.8: Vorbereitung des ersten Hardwaretests

- Statische DLL-Prüfung inklusive Architektur und SHA-256 (kein Laden des Treibers).
- Einzelner standardisierter PID-00-Verbindungstest vor der Momentaufnahme in der GUI.
- Windows-Preflight `./prepare-hardware.ps1 -Architecture x86`: Build, Checks, Worker und private Logs; keine Hardwarezugriffe.
- `driver-check`, `obd-route`, `route-decode` als zusätzliche CLI-Befehle.
- [Erster Hardwaretest](docs/FIRST-HARDWARE-TEST.md) — noch keine verifizierte Fahrzeugkommunikation oder echte GRA-Abfrage.

## Neu in 0.7: adaptiver Diagnoseassistent

Lokaler, deterministischer Regelassistent mit typisierten Befunden, Quellen, priorisierten Prüfschritten und Begründungen. Unterstützt GRA (manuelle normalisierte Signale oder separate Demo), Kühlmittel, Batterie und historische Standard-OBD-Fehlerantworten. Keine KI oder Internetverbindung erforderlich; Codex kann die JSON-Ausgabe auswerten. Kein automatischer Hardwarezugriff. Details: [Adaptive Diagnose](docs/ADAPTIVE-DIAGNOSIS.md).

## Neu in 0.6: Fahrzeughistorie

Lokale SQLite-Datenbank, manuelle Fahrzeugprofile (Q5-Vorgaben), Archiv für Telemetrie, Tempomat-Demos und positive Standard-OBD-Fehlerspeicherantworten, Wartungsnotizen, Vorher-/Nachher-Vergleich, private Einzelexporte und datensparsame Support-Zusammenfassungen. Die Historie hat keine Hardwarezugriffe. Sie führt keine echte Tempomatdiagnose durch. Datenbank unverschlüsselt, kein Cloud-Zwang. `history help` zeigt die JSON-CLI. Siehe [Historie und Datenschutz](docs/HISTORY.md) für Beispiele und Einschränkungen.

## Build / Start (Windows 11)

.NET 10 SDK und NuGet-Zugang beim ersten Restore. Avalonia 11.3.23 aus v0.1.0 unverändert. In PowerShell im Projektordner:

```powershell
dotnet --info
.\build.ps1
.\start.ps1
```

Oder Solution `AutoDiag.slnx` in Rider / Visual Studio öffnen. Checks sind ein eigener Test-Runner (kein xUnit); ab 0.6 wird auch der SQLite-Provider benötigt. `AGENTS.md` gibt Codex verbindliche Projektregeln. In dieser Erstellungsumgebung ist kein .NET SDK vorhanden; Quellcode und XML wurden statisch geprüft, Regressionstests wurden geschrieben, aber nicht ausgeführt.

## Neu: Messwerte und Replay

Im Tab Live-Daten Demo starten; 8 Messgrößen (Kühlmittel, Motorlast, absoluter Saugrohrdruck, Drehzahl, Geschwindigkeit, Ansaugluft, Luftmasse, Steuergerätespannung) mit Umschaltung, Zeitkurve und Min/Max/letztem Wert. Kaltlauf-Demo zeigt eine synthetisch zu niedrige Temperatur, keine reale Thermostatdiagnose. Max. 3600 Messrahmen; der Demo-Timer erzeugt ungefähr einen Rahmen pro Sekunde. Replay berücksichtigt die ursprünglichen Zeitabstände mit einer Anzeigeaktualisierung pro Sekunde. Die Diagrammachse skaliert auf den sichtbaren Wertebereich; Min/Max werden daneben angezeigt. Fehlende Messwerte werden nicht als 0 dargestellt. JSON- und CSV-Export (bestehende Zieldateien werden überschrieben), Import mit Schema-/Quellen-/Qualitätsprüfung. Importdaten sind nicht kryptografisch authentifiziert.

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

Alternativ im GUI-Hardwaretab nach Treibern suchen, passenden Eintrag wählen, bestätigen und Probe ausführen. Die GUI startet den veröffentlichten Worker aus `artifacts/probe-x86` bzw. `probe-x64`. Die GUI überwacht den J2534-Prozess für maximal 35 Sekunden, die CLI für 25 Sekunden. Bei Timeout kein automatischer Retry: Adapterzustand prüfen, ggf. laut Herstelleranleitung neu verbinden. Prozessabbruch garantiert nicht, dass der Treiber alle Ressourcen sauber freigibt. Probe öffnet nur J2534 04.04, liest Versionen und, soweit vom Treiber unterstützt, OBD-Versorgung (READ_VBATT), schließt dann. Kein ECU-Kanal. Versorgung am OBD-Port ist keine kalibrierte Batteriediagnose.

## Experimentelle Standard-OBD-Momentaufnahme (erst nach erfolgreicher Probe und Prüfung!)

Die geprüfte ID und die ursprüngliche Treiberprüfung aus dem [Hardwareablauf](docs/FIRST-HARDWARE-TEST.md) verwenden. Erst nach erfolgreicher Adapterprobe und positiver PID-00-Antwort. Ausschließlich Fahrzeug im Stand, Motor aus, Zündung ein, stabile Versorgung. Explizite Bestätigung pro Aufruf. Keine Dauerabfrage. Keine Fahrversuche. Die Implementierung versucht genau einen standardisierten 11-bit ISO15765-4/500 kbit/s Pfad zum Motor-OBD-Responder 7E0/7E8; dies ist keine bestätigte Q5-spezifische Adressierung. Kein Fallback, kein Adressscan. Bei fehlender Unterstützung abbrechen. Die konservative Freigabe am OBD-Anschluss (11,8–15,5 V) ist ein selbst gewähltes Sicherheitslimit, keine Herstellerspezifikation. Bei fehlender Bitmap oder Treiberfehler Abbruch. Für den Snapshot nur unterstützte Mode-01-PIDs; der separate Mode-03-Befehl wird unten beschrieben. Keine DTC-Löschung, Codierung, Stellgliedtests oder Programmierung.

```powershell
.\artifacts\probe-x86\AutoDiag.Cli.exe obd-snapshot $id --confirm-stationary --sha256 $inspection.sha256 --dll-path $inspection.registeredLibraryPath --out snapshot.json
```

`obd-snapshot` speichert eine Momentaufnahme. Import im Live-Daten-Tab; alternativ explizit bestätigte Einzelabfrage im Hardware-Tab. Fahrzeugidentität bleibt ausdrücklich unbestätigt. Keine konkrete Aussage über Tempomat oder Thermostat ohne OEM-Messwerte und Betriebsbedingungen. Read-only im diagnostischen Sinn: Die standardisierte Abfrage und ISO-TP-Flow-Control senden Daten auf den Bus, ändern aber keine ECU-Konfiguration. Der native Code ist noch ungetestet. Nicht mit einem beliebigen Fahrzeug oder bei eingeschaltetem Motor ausprobieren.

## Was als Nächstes fehlt

- VAG-spezifischer Scan, DTC-Abfrage, ECU-Identifikation und validierte UDS-/KWP-/TP2.0-Messwertdefinitionen, besonders für die Tempomatprüfung. Kein Ratescan über DIDs. Ross-Tech weist ausdrücklich auf ECU-abhängige Messwertblöcke/UDS hin. Motorcode, Schaltung und ECU-Teilenummer/Softwarestand bestimmen.
- Reale fortlaufende Messwerte mit Zeitstempel je Wert, native Transporttests mit Mock-Treiber und GD101, echte Replay-Zeitbasis, robuste Logging-/Session-Datenbank (SQLite), HTML-Berichte.
- Build, GUI-Start und Regressionstests lokal ausführen. Hardwarefehlerbehandlung am GD101 verifizieren.

Quellen: `docs/PROTOCOLS.md`. Änderungen: `docs/CHANGELOG.md`.

## v0.3.0 — Q5-Diagnoseassistent und Open-Source-Vorbereitung

Diese Ergänzung aktualisiert die Angaben zu v0.2.0 oben. Sechs Offline-Prüfpläne (Tempomat, Kühlsystem, Verbrauch, Batterie, Ladedruck, Einspritzung) in der GUI und als JSON. Der neue Tab Signale nimmt manuell übernommene, auf aktiv=1 normalisierte Vorher-/Während-/Nachher-Werte auf; **keine OEM-Messwertdefinitionen**. Die Matrix unterscheidet fehlende Daten, unveränderte Signale, unerwartete Signalrichtung und plausible Weiterleitung. Beide Bremssignale und Kupplung getrennt; Kupplung bei Automatik ggf. nicht anwendbar, +/- können mit SET/RESUME zusammenfallen. Vorlage `examples/signal-matrix.csv` enthält keine echten Daten. HTML-Bericht speichert Eingabe und Befund lokal; Ziel wird überschrieben. Live-Daten-Auswertung liefert Statistik und Datenabdeckung; Warmlauf-Heuristik ist keine Audi-Spezifikation. Replay respektiert jetzt Originalzeit mit 1-Hz-Anzeigeaktualisierung.

```powershell
dotnet run --project src/AutoDiag.Cli -- plan cruise
dotnet run --project src/AutoDiag.Cli -- signal-assess examples/signal-matrix.csv
dotnet run --project src/AutoDiag.Cli -- workshop-html examples/signal-matrix.csv AutoDiag-workshop.html
dotnet run --project src/AutoDiag.Cli -- telemetry-review demo-telemetry.json
dotnet run --project src/AutoDiag.Cli -- dtc-decode '43 02 04 20 01 33'
```

Neu: `obd-faults <driver-id> --confirm-stationary --sha256 HASH --dll-path PATH` liest experimentell bestätigte abgasbezogene Standard-DTCs vom selben festen 7E0/7E8-Pfad. Erst nach erfolgreicher GD101-Probe, verifiziertem Mode-01-Pfad, Treiberprüfung und ausdrücklicher Zustimmung im Stand (Motor aus, Zündung an). Keine zusätzlichen Adressen, keine Fehlerlöschung. Negative Antwort, Timeout, unerwartete Payload-Länge sind Fehler; **keine Aussage über Fehlerfreiheit**. Ein VAG-Komplettscan bzw. echte Tempomatabfrage ist weiterhin nicht implementiert.

GitHub-Vorbereitung: Workflow für .NET 10 unter Windows/Linux, Contribution- und Security-Richtlinien, Issue-Vorlage, Ausschluss üblicher privater Dateien. MIT-Lizenz festgelegt; siehe `LICENSE` und `docs/CLEAN-ROOM.md`. Vor öffentlicher Freigabe Build und Tests ausführen, Provenienz und Abhängigkeiten prüfen und alle privaten Dateien kontrollieren. Gitignore verhindert nicht jede versehentliche Veröffentlichung. Kein Repository angelegt, nichts hochgeladen. Die hier erstellte Version konnte nicht kompiliert werden (SDK fehlt, Netzwerkzugriff für Installation nicht verfügbar). CI ist nicht ausgeführt.

Die GUI erlaubt jetzt auch die beiden experimentellen Standard-OBD-Abfragen im Hardware-Tab. Sie verlangt eine erfolgreiche Probe desselben ausgewählten Treibers mit Versorgung im konservativen Bereich, anschließend einen vollständigen Mode-01-Snapshot mit mindestens einem gültigen Wert, erst dann Mode 03. Jede Abfrage benötigt eine neue Bestätigung. Treiber-/Worker-Wechsel oder Fehler invalidieren die Freigabe. GUI-Freigaben sind nur Ablaufhilfen, keine hardwareseitigen Sicherheitsnachweise. CLI-Aufrufe erfordern dieselbe manuelle Prüfsequenz. Bei jedem Fehler abbrechen und Ursache prüfen.

Vorbereitung der OEM-Auswertung: `uds-dtc-decode '59 02 0F 12 34 56 09'` interpretiert offline synthetische UDS-DTC-Datensätze inklusive unterstützter Statusbits. `uds-identity-decode '62 F1 89 30 30 31 32'` dekodiert offline ein synthetisches ECU-Softwarefeld. Keine UDS-Übertragung, keine bestätigte ECU-Adresse, keine OEM-DID-Datenbank. VIN/Seriennummern sind ausgeschlossen. Dies sind Parser-Bausteine für den späteren VAG-Scan, keine reale VAG-Unterstützung.


## v0.4.0 — unabhängige UDS-Grundlage

AutoDiag bleibt unter MIT vollständig frei, kostenlos und ohne Abonnement, Bezahlfunktionen, Benutzerkonto oder Cloud-Zwang. Die MIT-Lizenz erlaubt Dritten auch kommerzielle Nutzung/Weitergabe. Hardware und optionale externe Dienste sind nicht automatisch kostenlos. Kein Code, keine Datenbanken und keine UI-Assets anderer Diagnoseprogramme als Vorlage übernehmen. Siehe `docs/CLEAN-ROOM.md`; ein unabhängiges Audit ist noch nicht erfolgt.

Neu: zehn logische Q5-Steuergerätekandidaten (nicht gescannt), UDS-Workbench mit vier fest definierten lesenden Anfragen, synthetische Szenarien und manuelle Antwortdekodierung. GUI bleibt bei UDS offline. Positive, negative, ausstehende, nicht zugehörige und verkürzte Antworten getrennt; Rohdaten und Herkunft in JSON.

```powershell
dotnet run --project src/AutoDiag.Cli -- modules
dotnet run --project src/AutoDiag.Cli -- uds-demo part positive
dotnet run --project src/AutoDiag.Cli -- uds-demo faults unsupported
dotnet run --project src/AutoDiag.Cli -- uds-offline version "62 F1 89 30 30 31 32"
```

`engine-uds DRIVER OP --confirm-stationary --confirm-engine-route --sha256 HASH --dll-path PATH` is an experimental CLI-only path (OP `part`, `software`, `version`, `faults`). Do not execute before successful local build/checks, verified GD101 driver and adapter probe, verified standard Mode 01 communication and explicit operator approval. Vehicle stationary, engine off, ignition on. It sends a Mode 01 PID 00 preflight and, only if its structure is valid, one named UDS request through the fixed 7E0/7E8 engine candidate route. No address discovery, no ECU session changes or security, no retries. A successful response is not proof of logical VAG module 01. No ECU-specific GRA DIDs, KWP2000, TP2.0 or gateway scanning yet. A negative/no response is never proof of a fault-free ECU. Strict J2534 framing may expose driver incompatibility. See `docs/PROTOCOLS.md` and `docs/VALIDATION-v0.4.md`.

## v0.5.0 — Messwert-Workbench und Offline-Transporttests

Zwei frei wählbare Diagramme auf gemeinsamer Zeitachse mit separater Y-Skalierung, Zeitfenster (gesamt/60/300/900 s), Messwertabdeckung, Mittelwert und Alter des letzten verfügbaren Werts am Fensterende. Drei Schnellansichten für Kühlmittel/Drehzahl, Spannung/Drehzahl und Motorlast/Luftmasse; eigene Auswahl als lokale JSON-Favoritendatei speicherbar (überschreibt den angegebenen Pfad). Diese Funktionen verwenden vorhandene Aufzeichnungen oder Simulation; keine kontinuierliche ECU-Abfrage. Keine Sollwerte erfunden, keine Differenzen zwischen unterschiedlichen Einheiten, keine Zeitinterpolation im Vergleichsbericht. Der Mittelwert ist ein ungewichteter Stichprobenmittelwert.

Lokale Messwertdefinitionen sind strikt an einen ECU-Fingerprint (Modul, Teilenummer, Softwareversion, Protokoll) gebunden. Exaktes Antwortpräfix und erwartete Länge, Offset, Bytebreite, Endianness, Vorzeichen, Skalierung oder Bitmaske und Herkunft sind Pflicht. Das Schema erlaubt ausschließlich synthetische oder nicht verifizierte Definitionen; keine Live-Freigabe, keine Route, keine Anfrageerzeugung. Mitgeliefert werden nur synthetische Fixtures. Die GUI prüft den Definitionskatalog und wertet lokale UDS-Traces aus; einzelne Signaldekodierung ist per CLI möglich. Keine tatsächlichen Q5-GRA-Definitionen enthalten.

```powershell
dotnet run --project src/AutoDiag.Cli -- definitions examples/definitions-demo.json
dotnet run --project src/AutoDiag.Cli -- signal-decode examples/definitions-demo.json demo-switch DEMO DEMO-A 0001 synthetic AA0104
dotnet run --project src/AutoDiag.Cli -- uds-trace examples/uds-trace-demo.json
dotnet run --project src/AutoDiag.Cli -- telemetry --demo --seconds 120 --out AutoDiag-telemetry.json
dotnet run --project src/AutoDiag.Cli -- telemetry-compare AutoDiag-telemetry.json coolant rpm --window 60
```

UDS-Trace-JSON enthält relative Empfangszeiten in Millisekunden und reassemblierte Nutzdaten ohne CAN-/ISO-TP-Header. Der Offline-Harness behandelt nicht passende Antworten, Pending, finale negative und positive Antworten, ungültige Antworten, 4-s-Deadline und acht Pending-Antworten. Keine Hardwarekommunikation und kein Mitschnittimport beliebiger CAN-Frames. Dies ist ein deterministischer Modelltest, noch kein gemeinsamer nativer Transport. Das vorhandene Hardwareverhalten wurde nicht erweitert. Nächste Schritte siehe `docs/ROADMAP.md`, Schema und Grenzen siehe `docs/MEASUREMENT-DEFINITIONS.md`.

## 0.9.0 — Quality checkpoint (source only)

Private SQLite snapshot, verification and restore to a new file via GUI and `history backup`, `history verify-backup`, `history restore`. Deletion preserves a private snapshot; not secure erasure. Optional metadata-only operational log (`AUTODIAG_OPERATION_LOG=1`) and `support-info`. `package-windows.ps1` prepares local self-contained packages; not cleared for redistribution. See [backup/privacy](docs/BACKUP-AND-PRIVACY.md), [local package](docs/LOCAL-PACKAGE.md), [release gates](docs/RELEASE-GATES.md) and [validation](docs/VALIDATION-v0.9.md). No new ECU requests; actual GRA and build/hardware tests remain open.

## 0.9.1 — offline legacy protocols (source only)

Added the Protokolle view, KWP2000 local/identity response decoder, limited directional TP2.0 message reassembler, and Mode 02 freeze-frame decoder. See [protocol reference and examples](docs/LEGACY-PROTOCOLS.md) and [Q5 evidence checklist](docs/Q5-EVIDENCE.md). No live legacy protocol support or new ECU requests. The initial local build, checks, UI and vehicle validation remain required. MIT, permanently free upstream, original implementation only.

## 0.9.2 — PID 00 communication timeline (source only)
- Existing experimental `obd-route` output adds a bounded host-side timeline (write accepted, empty read, ignored envelope, unrelated reply, pending, final reply or deadline), without adding ECU requests. The hardware page shows it and can save the last completed live test to a new local file.
- Offline `route-review FILE` validates the final payload and timeline, normalizes provenance and reports elapsed time, event counts and any omitted events. `examples/route-trace-synthetic.json` is an original synthetic fixture. Old route evidence has no timing, not zero timing.
- No raw CAN capture, no live gateway scan, no new VAG services, no general native transport abstraction, no verified hardware. See `docs/ROUTE-TIMELINE.md` and `docs/VALIDATION-v0.9.2.md` before use.

## 0.9.3 — ECU inventory and workbench UX (source only)

- Manual gateway/ECU evidence, searchable candidate list, native file dialogs and strict offline UDS identity validation; `inventory-template` / `inventory-review FILE`. No live VAG scan. See `docs/ECU-INVENTORY.md`.
- Single left navigation, dashboard shortcuts, hardware busy feedback and input lock, reused plot frames and one-pass descriptive statistics.
- Build, C# checks, actual GUI and GD101 validation pending. MIT and independent implementation unchanged.

## 0.9.4 — digital signal workbench (source only)
- Manual per-step GRA/pedal capture, explicit unknown states, phase markers, digital sample chart with zoom/pan, offline JSON import/export and CLI review. No live OEM signal acquisition. See [digital signal documentation](docs/DIGITAL-SIGNALS.md).
- Reuse telemetry render brushes/pens and avoid temporary arrays in numeric chart drawing and summary. No benchmark or GUI runtime claim.
- Build, C# checks, actual Avalonia UI and GD101 validation still required; no new native calls.

## 0.9.5 — Dashboard, preferences and fault view (source only)

- Einstellungen: Dark/Light/System, Deutsch oder englische Navigation/Übersicht, drei ein-/ausblendbare Schnellzugriffsgruppen und Fenstergröße. Änderungen sofort sichtbar, dauerhaft erst nach ausdrücklichem Speichern. Lokales, streng begrenztes JSON; keine Diagnosefreigaben oder Fahrzeugdaten.
- Fehlerspeicher: vorhandene gültige experimentelle Mode-03-Antwort getrennt von synthetischen DEMO-Codes; Suche nach Standardcode bzw. Demo-Adresse/Code/Beschreibung, mit Treffer-/Gesamtzahl. Keine neue ECU-Abfrage, kein OEM-Scan.
- [Bedienung und Einstellungen](docs/UI-PREFERENCES.md). [Validierungsstatus](docs/VALIDATION-v0.9.5.md).

## 0.9.6 — Messwert-Workbench (source only)
- Vier synchronisierte numerische Diagramme, Zoom/Pan, zwei rahmenbasierte Cursor, manuelle Referenz und Ereignismarker. Private JSON-Analyse; keine neue native Kommunikation. Neue offline CLI `measurement-review FILE SELECTION_JSON`.
- [Bedienung und Format](docs/MEASUREMENT-WORKBENCH.md), [Validierungsstatus](docs/VALIDATION-v0.9.6.md).

## 0.9.7 — Werkstattbefunde (source only)
- Vergleich zweier Standard-OBD-Fehlerspeicher, manuell zugeordnete Freeze Frames, eng begrenzte Prüfhilfe, druckbarer lokaler HTML-Bericht. Auswertung ohne Adapter oder KI. Historie kann zwei passende Fehlersitzungen als Befund übernehmen.
- [Bedienung, Datenformat und Quellen](docs/FAULT-CASES.md), [Validierung](docs/VALIDATION-v0.9.7.md). Keine neue Live-Diagnose und noch keine echte OEM-Tempomatmessung.


## 0.9.8 — Adaptive Diagnoseakte und Qualität (source only)
- Zusammenhängende private Fälle für GRA, Kühlsystem oder Bordnetz; explizite Übernahme von Signalmatrix, digitalen Phasen, Messwertaufzeichnung und Standard-Fehlerbefund. Keine automatische ECU-Korrelation.
- Revisionsgebundenes Prüfjournal mit dokumentiert/blockiert/zurückgestellt; neue Evidenz entwertet alte Zuordnungen, nicht die Notizen. Empfehlung bleibt unabhängig vom Journal. Lokale JSON-Akte und HTML-Bericht, Vergleich gespeicherter Aktenrevisionen, Avalonia-Ansicht und `dossier help`.
- Zentrale Versionsquelle für CLI, UI und Windows-Skripte; optimierte deskriptive Statistik; `bench 5` (synthetische Offline-Benchmarks), `tools/verify_source.py`, erweiterte CI. Kein neuer nativer Fahrzeugzugriff.
- Siehe [Diagnoseakte](docs/DIAGNOSTIC-DOSSIER.md), [Build- und Testablauf](docs/DEVELOPMENT-CHECKS.md) und [Validierung](docs/VALIDATION-v0.9.8.md). SDK-Build und Hardwarevalidierung offen.

## 0.9.9 — Virtuelles ECU-Labor und Hypothesen (source only)

- Virtuelle Anwendungsschicht für die vier vorhandenen UDS-Lesedienste; 49 deterministische Testkombinationen. Keine native Schnittstelle, kein CAN-Bus und keine bestätigte Fahrzeugadressierung.
- Qualitative Hypothesen in der Diagnoseakte: Prüfhinweis, Gegenbefund, offen (und gemischte Hinweise bei künftigen Regeln). Kein Wahrscheinlichkeitsmodell. Kühlmittel- und Batteriehypothesen bleiben mangels spezifischer Evidenz offen.
- `lab list`, `lab run part delayed`, `lab suite`, `hypotheses examples/dossier-demo.json` für die JSON-CLI. Alle offline; Laborsuite liefert Exitcode 1 bei Abweichung.
- Siehe [Labor und Hypothesen](docs/VIRTUAL-LAB.md), [Validierung](docs/VALIDATION-v0.9.9.md). C#-Ausführung und Hardwarevalidierung offen.

## 0.9.10 — Externe Messwerte und Workspaces

- CSV/TSV mit expliziter JSON-Spaltenzuordnung, normalisierten Einheiten und separater Herkunft.
- Private Workspaces speichern Aufzeichnung, vier Messgrößen, Zoom, Cursor, Referenz und Marker.
- DTC-/Freeze-Frame-Hinweise in der Hypothesenansicht, ohne Ursachen- oder Gleichzeitigkeitsschluss.
- Namenskollision zweier C#-Typen korrigiert, einfache statische Prüfung ergänzt.
- Siehe [Import und Workspaces](docs/EXTERNAL-MEASUREMENTS.md), [Validierung](docs/VALIDATION-v0.9.10.md).

## Neu in 0.9.11: offene Diagnosepakete und Ereignisse

Reine JSON-Pakete mit MIT-Lizenzangabe, Herkunft, versionierten Offline-Regeln und normierten Messgrößen. Ereignisdetektor mit UND-Bedingungen, Mindestanzahl von Stichproben, beobachteter Zeitspanne und maximalem Abstand. Die Messwert-Workbench kann Ergebnisse als Markierungen übernehmen oder privat exportieren. Keine OEM-Sollwerte und kein Hardwarezugriff. [Dokumentation](docs/OFFLINE-PACKAGES.md).

## Neu in 0.9.12: CSV-Importassistent und Prüfpfad
- In der Messwert-Workbench CSV-Importassistent öffnen, Trennzeichen auswählen, Spalten anzeigen, Zeitformat / Dezimalzeichen / Messgrößen / Einheiten zuordnen. Erst nach vollständiger Prüfung übernehmen. Vorhandene JSON-Zuordnungen bleiben nutzbar; bei relativen Zeitwerten die Startzeit für jede neue Aufnahme aktualisieren.
- In der Diagnoseakte kann die komplette Workbench-Aufnahme als neue Messwertakte übernommen werden (Thema coolant oder battery und passender Kontext unter Adaptive Diagnose). Die aktuelle Akte vorher speichern.
- Prüfpfad verbindet offene Prüfschritte, Hypothesen und fehlende Messwerte über gemeinsame Evidenz-IDs. Keine Änderung der fachlichen Prioritäten, kein berechneter Informationsgewinn, keine Kausalitätsbehauptung.
- CLI: `csv-preview CSV semicolon|comma|tab`, `investigation FILE`. Beide offline; siehe docs/IMPORT-AND-INVESTIGATION.md.
- Build, GUI und Fahrzeugkommunikation weiter unvalidiert; siehe docs/VALIDATION-v0.9.12.md.

## v0.9.20 – Hardware lifecycle preparation

- Shared native/virtual driver resource lifecycle and 11 offline failure scenarios (`lifecycle-lab suite`).
- Cancel button for supervised GUI workers; direct-child exit confirmation, no automatic retry, session lock on unconfirmed termination. Optional local stage journal, disabled by default.
- Adjustable **simulated** acquisition intervals (250/500/1000/2000 ms) with skipped-slot accounting. No continuous native polling.
- See [DRIVER-LIFECYCLE.md](docs/DRIVER-LIFECYCLE.md) for limitations, commands, and first-test precautions. No actual C# build or hardware validation in this environment.

### v0.9.22 – independent reference comparisons

Optional, offline manual comparison of reference-tool and AutoDiag module observations; strict JSON, provenance and separate reachability/installation/identity fields. Existing Steuergeräte view, CLI, safe new-file export. See [reference scans](docs/REFERENCE-SCANS.md). `validate-offline.ps1` runs build and offline suites without opening a driver. No new native requests; actual C# build and GD101 tests pending.
