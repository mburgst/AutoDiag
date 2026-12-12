# Änderungen 0.2.0

- Vollständige v0.1.0-Projektstruktur erhalten; Version erhöht.
- J2534-Probe um optionale Versorgungsspannung erweitert; native Hardwarezugriffe in separatem CLI-Prozess, Zeitlimit.
- Experimenteller, begrenzter SAE J1979 Mode-01-Snapshot mit Bitmap-basierter PID-Auswahl, expliziter Stand-Bestätigung und Spannungsfreigabe. Kein VAG-spezifischer Scan.
- Telemetrie-Modell, acht Standard-PIDs, Rohantwort und Datenqualität, JSON/CSV, Validierung; UI-Live-Demo, Diagramm, Replay.
- Strukturierte Tempomat-Hypothesen, nächste Prüfungen, verbesserte OFF-Simulation und Berichtskonsistenzprüfung.
- Neue Regressionstestfälle (noch nicht ausgeführt). Keine Änderung der Avalonia-Abhängigkeiten.

## 0.3.0 — workshop and evidence
- Six offline diagnosis plans tailored to Q5; manual multi-channel GRA analysis including release phase and two brake signals.
- Standard Mode 03 CAN DTC decoder (offline), separate experimental read-only CLI command using same fixed responder; no OEM DTCs.
- Telemetry review with coverage and descriptive warm-up heuristics, HTML evidence report, original-time replay with 1 Hz refresh.
- Draft contribution/security docs and Windows/Linux CI; license decision deferred to owner.
- Build, CI, tests and hardware not executed here; static checks only.
- GUI: experimentelle Mode 01/03-Abfragen mit sequenzieller, sitzungsbezogener Freigabe und expliziter Bestätigung, Snapshot-Import in die Live-Daten. Treiberwahl nicht mehr automatisch.
- Offline UDS parsers for 0x19/02 status flags and F187/F188/F189 identity payloads (no transport, no VIN).
