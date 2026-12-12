# AutoDiag — Entwicklungsstand

## 12. Dezember 2026 — Windows-Offline-Baseline nach v0.9.26

Der lokale Stand auf `main` begann mit `db1d023` (Übergabe); der importierte Tag `v0.9.26` zeigt weiterhin auf `28ddce7`. Die Solution enthält Core, History (SQLite), J2534, JSON-CLI, Avalonia Desktop und den ausführbaren C#-Regressionsrunner. Zu Beginn war der Arbeitsbaum sauber. Der Bericht `VALIDATION-v0.9.26.md` dokumentiert den historischen Quellstand vor dieser Laufzeitprüfung.

| Prüfung | Beobachtung |
| --- | --- |
| `dotnet --list-sdks`, `dotnet --info` | Exit 0. Native Windows-x64-Umgebung, PowerShell 7.7.0, ausgewähltes SDK 10.0.116, Runtime 10.0.16. |
| `./validate-offline.ps1` | Direkter Aufruf mit Exit 1. Windows markiert die Datei als Internetdownload. Die lokale RemoteSigned-Richtlinie lehnte sie ab. |
| `pwsh -NoProfile -ExecutionPolicy Bypass -File .\validate-offline.ps1` | Prozessbezogener Aufruf ohne Änderung der Systemrichtlinie. Restore und erster Release-Build der sechs Projekte erfolgreich, fünf Nullable-Warnungen. Checks stoppten zunächst beim erlaubten `InvalidOperationException`-Vertrag für den verweigerten Wartungsnotiz-Export und danach an einem Vergleich von Anzeigetext mit HTML-Quelltext (jeweils C#-Exit `-532462766`). |
| Vollständige Wiederholung mit demselben Prozessaufruf nach Korrekturen | Exit 0, Release-Build 0 Fehler / 0 Warnungen, 729 protokollierte `PASS`-Zeilen, alle 13 Offline-CLI-Aufrufe des Skripts. Die Datenschutzabwehr und das HTML-Escaping wurden beibehalten. |
| `dotnet run --project src/AutoDiag.Cli -c Release --no-build -- status` und `-- bench 5` | Exit 0. Lokaler Median bei 3.600 synthetischen Rahmen: 14,74 ms Aufzeichnungsanalyse, 12,66 ms Vier-Spur-Workbench, 0,079 ms Aktenprüfung. Einzelmessreihe auf diesem Rechner, ohne UI, Hardware oder Vergleichsbaseline. |
| `python tools/verify_source.py`, `git diff --check` | Exit 0. Statische Ergänzung zur tatsächlich ausgeführten C#-Suite. |

**Avalonia unter Windows:** Das tatsächliche `App`/`MainWindow` lief in einem isolierten Win32-Desktop mit 900 × 650 DIP. Ein lokaler Testtreiber betätigte Avalonia-Schaltflächen, änderte Auswahl und Eingaben und prüfte Ergebnisse. Abgedeckt waren alle 19 Ansichten, der Sprung zum letzten Navigationseintrag, Dunkel/Hell, Simulationsfortschritt und Reset, Demo-JSON und Replay, Diagnoseakte, geführte Drei-Phasen-Erfassung mit Testdaten, Checkpoint-Wiederöffnung, HTML mit maskierter Notiz, vier Diagramme, der CSV-Assistent mit Fahrenheit-Konvertierung sowie synthetische SQLite-Historie, Backup-Prüfung und Restore in eine neue Datei. Gerenderte Ansichten wurden visuell geprüft. Die linke Navigation scrollt einspaltig und gibt der Arbeitsfläche bei Mindestgröße rund 180 DIP mehr Breite. Die Kopfzeile verwendet auch im hellen Theme lesbare Schaltflächen, und eine leere Schrittauswahl erzeugt keine Binding-Warnung mehr.

**Prüfgrenzen:** Der UI-Testtreiber prüfte den CSV-Dialog und die Verarbeitungsstufen mit lokalen Testdateien. Die nativen Windows-Dateiauswahldialoge, 150 %-Skalierung, vollständige Tastaturbedienung und ein portables Paket stehen aus. Die privaten Skriptprotokolle liegen unter `%LOCALAPPDATA%/AutoDiag/offline-validation`, der GUI-Testtreiber samt Screenshots unter `%LOCALAPPDATA%/AutoDiag/gui-smoke-20261212`. Beides liegt außerhalb von Git.

**Offen:** GD101, ABI und realer Audi bleiben ungetestet. Motorcode, Getriebevariante, tatsächliche ECU-Fingerprints, Routen und GRA-Definitionen sind offen. Kein Treiber wurde geöffnet und keine Abfrage am Fahrzeug ausgeführt. Als nächstes folgen gezielte Verbesserungen am geführten Tempomatablauf und der Beobachtungsherkunft. Lizenz-, Provenienz- und Datenschutzprüfung, SBOM, Distributionsprüfung und Eigentümerfreigabe bleiben Veröffentlichungsvoraussetzungen.
