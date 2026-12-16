# Tempomat · Fehlerspeicher von ABS und Lenksäulenelektronik

## Bedienung ohne Adapter

Unter **Fehlerspeicher → Tempomat · ABS und Lenksäulenelektronik** zeigt **Beispiel ansehen** einen erfundenen ABS-Code und eine ausdrücklich leere Liste für die Lenksäule. **Modulbefund öffnen …** liest eine lokale JSON-Datei. Ein AutoDiag-Referenzscan allein zeigt den Prüfbedarf. **Ansicht leeren** entfernt die eingeblendete Aufnahme aus der Ansicht. Die Datei bleibt erhalten. Der Suchfilter gilt für Standard-OBD und die bisherige Demo.

Der obere Button **Fehlerspeicher auslesen** bereitet weiterhin nur die bisherige GD101-Einzelabfrage vor. OBD Mode 03 ist der Dienst für gespeicherte Standardcodes. Die gleich geschriebene logische Adresse 03 im Fahrzeugprofil steht für ABS/ESP. Aus der Antwort 7E8 ergeben sich weder der Diagnoseweg zum ABS noch der zur Lenksäulenelektronik. Ein leerer OBD-Befund beantwortet die Frage nach den beiden Speichern nicht.

## Was die Befunde für den Q5 klären können

| Logisches Ziel | Gesuchte unabhängige Beobachtung | Weiterführende Prüfung |
| --- | --- | --- |
| 19 Gateway | Verbau, Erreichbarkeit, Teilenummer, Software und Protokoll | Die Diagnosewege für beide Ziele separat belegen. |
| 03 ABS / ESP | Eigener Fehlerspeicher und Status der Codes | Bremsinformation mit dem vom Motor erkannten Pedalstatus und möglichen GRA-Sperrgründen vergleichen. |
| 16 Lenksäulenelektronik | Eigener Fehlerspeicher und Status der Codes | Hebelstellungen und die beim Motor ankommenden Schaltzustände vergleichen. |

Für den zeitweiligen Ausfall pro Zündzyklus den Erfassungskontext festhalten. Je Aufnahme nur ein Fahrzeug, ein Werkzeug und ein zusammengehöriger Standtest. Ein gemeldeter Code ist ein Prüfhinweis. Eine leere Antwort sagt nichts darüber aus, ob der Motor ein bestimmtes Schaltsignal erkennt. Eine bestätigte fahrzeugspezifische Signalzuordnung bleibt erforderlich.

## Dateiformat und CLI

```powershell
dotnet run --project src/AutoDiag.Cli -c Release -- gra-module-faults examples/gra-module-faults-demo.json
dotnet run --project src/AutoDiag.Cli -c Release -- gra-module-faults examples/reference-baseline-demo.json
```

Im Windows-Paket liegen die Datei `gra-module-faults-demo.json` und diese Anleitung neben der EXE. Der CLI-Parameter `demo` erzeugt die synthetische Eingabe. Eigene normalisierte Beobachtungen separat anlegen. Keine Herstellerdateien, fremden Beschreibungen, VIN oder personenbezogenen Angaben übernehmen. Lokale Dateien sind unverschlüsselt.

- `autodiag.gra-module-faults.v1` enthält `reference` (eine vollständige Aufnahme nach `autodiag.reference-scan.v1`) und `faults` (höchstens zwei Einträge). Quelle `manual-unverified` für eigene externe Angaben oder `simulation` für Testdaten, Originalzeit mit Offset, Fahrzeugalias, Werkzeug und Version. Unbekannte Identitätsfelder weglassen oder null verwenden, keine Beispielwerte übernehmen. Fehlt die Aufnahmezeit, keine Zeit erfinden. Maximal 128 KiB UTF-8. Siehe im Repository `docs/REFERENCE-SCANS.md`.
- Pro `address` genau eine Beobachtung oder gar keine. Erlaubt sind `03` und `16`. Fehlt der Eintrag, bleibt die Liste unbekannt. Die Zuordnung zu den Referenzmodulen ist manuell und unbestätigt.
- `kind` = `reported-codes` mit `codes` als Liste von 1 bis 128 eindeutigen Rohcodes, jeweils höchstens 24 ASCII-Buchstaben, Ziffern oder Bindestriche mit mindestens einer Ziffer. `reported-empty` ausschließlich bei ausdrücklich bestätigter leerer Liste. Weitere Zustände sind `timeout`, `no-response`, `unsupported` und `negative`. Bei KWP2000 nur solche externen Angaben. Keine Deutung proprietärer Datensätze.
- `uds-1902ff` nur für ausdrücklich zugeordnete UDS-Antworten auf die bestehende Statusabfrage mit Maske FF. `replies` enthält je Nachricht `elapsedMs` relativ zum Beginn dieser Abfrage und `hex` als vollständige Anwendungsantwort ohne CAN-Header oder Padding. Keine Sendefunktion. Der vorhandene Offline-Decoder begrenzt die Wiedergabe auf 64 Nachrichten, 4 Sekunden und acht Zwischenantworten. Fremde oder weitere Antworten, ungültige Datensätze und widersprüchliche Statusbits ergeben keine verwertbare Liste. Eine leere Positivantwort gilt nur für die unterstützten Statusbits. Rohcodes bleiben hexadezimal.
- Ausgabe `autodiag.gra-module-report.v1` mit ursprünglicher Referenz, Gateway-Hinweis, getrennten Modulergebnissen und Folgeprüfung. Unbekannte Listen bleiben null. Eine ungültige Datei verwirft die vorigen Modulzeilen. Kein automatischer Abgleich mit der Motorabfrage oder einer anderen Sitzung.

## Noch offen vor einer echten Abfrage

Für das konkrete Fahrzeug fehlen bestätigte Adressierung über das Gateway, Protokoll und Identität pro Modul sowie der Nachweis des lesenden Dienstes und des Transports mit dem GD101. Logische Adressen, Referenzdaten und Simulationen geben keinen Zugriff frei. Keine Adresssuche, keine automatische Wiederholung, keine Löschung. Eine echte Abfrage benötigt eine separate ausdrückliche Freigabe und stabile Versorgung im Stand.
