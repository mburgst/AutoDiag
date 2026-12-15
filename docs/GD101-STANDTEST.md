# AutoDiag · Standtest am Q5

## Ohne Fahrzeug üben

Starte **AutoDiag.Desktop.exe → Hardware → J2534 → Standtest simulieren**. Die Auswahl **Spannungsabfall auf 11,79 V** zeigt den Stopp vor dem ersten Fahrzeugkontakt. **Motoridentität vollständig** endet mit einem frei erfundenen Beispiel. Die Simulation öffnet keinen Anschluss, lädt keine Hersteller-DLL und erteilt keine Freigabe.

| Simulation | Was am Ende offen bleibt |
|---|---|
| Timeout beim Öffnen | Kein Gerätehandle, keine Spannungsmessung und keine ECU-Antwort |
| Spannungsabfall auf 11,79 V | Die Ursache bleibt offen. Keine Weiterleitung zu PID 00 |
| Keine Antwort auf PID 00 | Kein Nachweis einer funktionierenden Motorroute |
| Teilenummer ohne finale Antwort | Keine vollständige Motoridentität |
| Motoridentität vollständig | Das Messwertprofil für die GRA ist weiterhin zu belegen |

Offline aus dem entpackten Paket in PowerShell testen.

```powershell
$cli = '.\artifacts\probe-x64\AutoDiag.Cli.exe'
& $cli stand-lab suite
& $cli stand-lab run open-timeout
& $cli stand-lab run voltage-drop
& $cli motor-preview 101 62F18744454D4F 62F1885357 62F1893031
```

Die letzte Zeile wertet erfundene Antwortbytes lokal aus. Die allgemeine Vorschau bezeichnet ihre Eingabe als ungeprüft. Eigene Simulationen bleiben in der Akte getrennt vom Fahrzeug.

## Beim nächsten Termin

**Jeder reale Zugriff braucht eine eigene ausdrückliche Freigabe.** Vorher das Fahrzeug sichern, im Stand bleiben, Motor aus, andere Diagnosesoftware schließen. Keine Diagnosesitzung während der Fahrt. Für Fahrzeugabfragen Zündung ein, stabile Versorgung und geprüfte Treiberschnittstelle voraussetzen. Bei unklarer Versorgung oder Kommunikationsfehlern stoppen. Der Wechsel des Verbindungswegs ist ein neuer Vorgang.

1. **Versorgung klären.** Der letzte externe Einzelwert betrug 11,79 V. Das liegt unter der AutoDiag-Untergrenze von 11,8 V. Vor dem Fahrzeugtest den aktuellen Zustand klären. Ein Adapterwert allein erlaubt keine Beurteilung des Batteriezustands.
2. **Bei eigener Freigabe die serielle Adapterprobe durchführen.** [ELM327 über USB](ELM327.md) prüft den ausgewählten Anschluss, die Adapterkennung und bei gültiger Kennung die Spannung. Keine ECU-Abfrage. Das Programm ermittelt den Anschluss neu. Keine feste Annahme über COM4.
3. **Ergebnis sichern.** Die Spannungsreihe zeigt bis zu vier Werte in Reihenfolge, dazu Minimum und Maximum aus höchstens 16 Einzelproben. Fragezeichen oder „Spannung unbekannt“ bedeuten eine Lücke. Zeitangaben sind UTC. Es gibt keine automatische Wiederholung und keine Überwachung zwischen Messungen. **Messreihe privat speichern** sichert die vorhandenen Punkte als neue unverschlüsselte JSON-Datei. Ein Wechsel des Verbindungswegs setzt die Reihe zurück. Bei Fahrzeug- oder Zündwechsel nach dem Speichern die Messreihe und Vorbereitung zurücksetzen. Der Adapter identifiziert das Fahrzeug dabei nicht.
4. **J2534 separat vorbereiten.** Im J2534-Modus die installierten Treiber suchen und den registrierten GODIAG-Eintrag der API 04.04 für x86 auswählen. Die statische Prüfung liest die Treiberdatei. Nach gesonderter Freigabe der Adapterprobe können Version und Versorgung gelesen werden. Bei einem Fehler in PassThruOpen stoppen. Es gibt dann keine Steuergerätedaten. Die beiden früheren Treiber-Timeouts traten bereits nach rund 16 Sekunden auf.
5. **Erst nach positiver Prüfung und eigener Freigabe** ist der einzelne PID-00-Test der nächste Fahrzeugschritt. Die Oberfläche benennt genau die nächste Abfrage. Eine positive Antwort bestätigt ausschließlich die Standard-OBD-Route. Die nachfolgenden Schritte bleiben getrennt. Siehe [Hardwareverfahren](FIRST-HARDWARE-TEST.md).
6. **Steuergeräteidentifikation getrennt behandeln.** Unter **UDS / OEM → Gespeicherte Antworten oder Aufnahme auswerten** können bereits vorliegende Motorantworten derselben Sitzung geprüft werden. Benötigt werden die Antwort-ID, Teilenummer F187 und Softwarestand F189. Die optionale Software-Nummer F188 bleibt separat. Ein vorhandener Definitionskatalog wird formal abgeglichen. Die Seite sendet keine Anfragen. [Anleitung zur GRA-Auswertung](GRA-CAPTURE.md)

## Grenzen der Vorbereitung

Der aktuelle ELM-Weg endet nach der Adapterprüfung. Der Standtest enthält keine Live-Erfassung von Hebel und Bremse. Für den konkreten Q5 fehlen die bestätigte OEM-Route und die unabhängig belegten Signaldefinitionen zum tatsächlichen Softwarestand. Den beobachteten sporadischen Ausfall später mit getrennten Aufzeichnungen für unterschiedliche Zündzyklen vergleichen. Im Stand kann die Prüfung der Eingänge den Fahrbetrieb und eine Prüfung der tatsächlichen GRA-Freigabe nicht ersetzen.
