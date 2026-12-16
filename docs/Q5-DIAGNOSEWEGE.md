# Audi Q5 8R · Erstidentifikation über den GD101

Stand 16. Dezember 2026 · Recherche und Offline-Vorbereitung. Keine Verbindung zum Fahrzeug. AutoDiag benötigt für diesen Ablauf weder CarPort noch einen importierten Referenzscan.

## Was belegt ist

Das [Audi-Selbststudienprogramm 433 zum Q5, S. 36–37](https://www.vag-technique.fr/ext_files/ssp/vw/SSP_433_Audi_Q5.PDF#page=37) zeigt den Diagnose-CAN und die Vernetzung über J533. Die Diagnosenummern in der folgenden Tabelle sind logische Anzeigeadressen. Die Vergleichsstände stammen aus einem [öffentlich gemeldeten Scan eines Q5 2010 2.0 TDI quattro](https://a4-klub.pl/topic/504862-roz%C5%82%C4%85czanie-skrzyni-bieg%C3%B3w-s-tronic-w-audi-q5). Der Scan liefert keine TP-Kanalaufzeichnung. Keine dieser Identitäten ist für den eigenen Q5 bestätigt.

| Anzeige | Ziel | Vergleichsstand aus Q5-Scan | Unabhängiger Protokollhinweis |
| --- | --- | --- | --- |
| 19 | Diagnoseinterface für Datenbus J533 | 8T0 907 468 T, H09 0105 | [Bericht S. 7](https://www.motor-talk.de/forum/aktion/Attachment.html?attachmentId=804204#page=7) mit gleichem Teilenummern- und Versionsstand |
| 03 | ABS / ESP J104 | 8R0 907 379 M, H06 0020 | [ESP8 quattro S. 2](https://www.motor-talk.de/forum/aktion/Attachment.html?attachmentId=804805#page=2) mit **8R0 907 379 BA, H09 0020**. Der Nachweis für M fehlt. |
| 16 | Lenksäulenelektronik J527 | 8K0 953 568 F, H16 0014 | [Bericht S. 6](https://www.motor-talk.de/forum/aktion/Attachment.html?attachmentId=804204#page=6) mit gleichem Teilenummern- und Versionsstand |

Die genannten Protokollberichte weisen jeweils **KWP2000 CI über VW TP 2.0 auf 11-Bit-CAN mit 500 kbit/s** aus. Ein [weiterer 8R-Bericht](https://www.motor-talk.de/forum/aktion/Attachment.html?attachmentId=804805) zeigt sogar Motor-UDS und TP 2.0 bei anderen Steuergeräten im selben Fahrzeug. Eine generische OBD-Antwort auf 7E8 oder ein positiver Test mit UDS F187/F189 legt daher keinen Diagnoseweg für 19, 03 oder 16 fest. Die öffentlichen Berichte dienen nur dem Faktenabgleich. Keine Übernahme von Software, Fremddefinitionen, Identifikationsdaten von Personen oder vollständigen Scans.

## Was die Adressen bedeuten

[ACTIA beschreibt TP 2.0](https://www.ime-actia.de/en/vehicle-diagnostics/tp1-6-2-0/) als verbindungsorientierten Transport. Die [öffentliche Beschreibung des Telegrammformats](https://icanhack.nl/knowledge-base/diagnostics/vw-tp20/) beruht auf Beobachtungen und ist keine verbindliche Audi-Spezifikation.

1. In diesem Profil geht der Kanalwunsch an CAN-ID `0x200`. Er enthält eine eigene TP-Zielnummer. Die Aufbauantwort wird auf `0x200 + TP-Zielnummer` erwartet.
2. Erst die passende Bestätigung legt das Paar für den anschließenden Datenaustausch fest. Die Sitzung handelt zusätzlich Blockgröße und Zeitparameter aus. Alle Richtungen in AutoDiag gelten aus Sicht des Testers.
3. Die angezeigten Nummern 19, 03 und 16 belegen keine konkreten TP-Zielbytes. Auch die Aufbauantwort ist keine dauerhafte Datenadresse. Ein [Prüfstandsbeispiel eines anderen VW-Gateways](https://www.mikrocontroller.net/topic/559904#7514406) zeigt 1F und 21F für 3C0 907 530 C. Das rechtfertigt keine Übertragung auf J533 im Q5.
4. Eine KWP-Identifikation mit Dienst 1A und Option 9B ist im öffentlichen Beispiel erst nach einem Sitzungswechsel zu sehen. Für den Q5 fehlen der Nachweis in der Standardsitzung und das konkrete Antwortformat. AutoDiag prüft nur einen fiktiven Dialog ohne Sitzungswechsel. Eine Antwort mit 5A wird als ungeklärter Datensatz behandelt. Es gibt keine automatische Zuordnung von Teilenummer oder Softwarestand.

## Vorbereitung des echten Weges

[GODIAG](https://godiag.com/products/godiag-gd101-j2534-passthru-diagnostic-cable-for-ford-mazda-honda-toyota-renault-forscan-scanmaster-sdd-pcm-flash-elm327-j1979) nennt J2534 und ELM327. Für den TP-Kanal ist ein separater [J2534-CAN-Kanal](https://www.quantexlab.com/en/develop/j2534/pt_connect.html) vorgesehen. Damit bleiben die TP-Steuerframes sichtbar. Die vorhandenen ISO15765-Motorfunktionen und die ELM-UDS-Simulation sind dafür ungeeignet.

- Vor dem ersten Senden den konkreten TP-Zielwert, die Zuordnung zum Steuergerät und eine einzelne Identitätsabfrage in der Standardsitzung durch belastbare technische Unterlagen oder eine rechtmäßig vorliegende, eindeutig zugeordnete Busaufzeichnung belegen. Vorrang hat 19. Für 03 und 16 gilt die Prüfung separat. Kein Raten, Adresssuchlauf, Protokollwechsel oder Wiederholen.
- Zunächst nach gesonderter Freigabe den GD101 mit passendem überwachten Worker, Treiberbindung, Version, Versorgung und ordentlichem Abschluss prüfen. Der frühere Timeout bleibt relevant. Ein funktionierender ELM-Modus bestätigt die native Roh-CAN-Schnittstelle nicht.
- Separat zu qualifizieren sind Kanalaufbau, [exakter PASS_FILTER](https://quantexlab.com/en/develop/j2534/pt_start_msgfilt.html) für die Aufbauantwort, Wechsel auf die bestätigte Empfangskennung, tatsächliche Laufzeiten und Freigabe der Ressourcen. Der Offline-Empfangsparser prüft die [CAN-Nachrichtenstruktur](https://law.resource.org/pub/us/cfr/ibr/005/sae.j2534.2002.pdf#page=16) mit vier Kennungsbytes, 1–8 Datenbytes, ohne Statusflags oder Zusatzdaten. Er öffnet keinen Kanal. Eine native Sendeanbindung für TP 2.0 ist noch nicht vorhanden.
- Erst nach diesen Nachweisen und expliziter Freigabe für genau ein Ziel im Stand wäre die Identifikation zulässig. Keine konkurrierenden Tester. Versorgung unmittelbar davor und im Verlauf überwachen. Abbruch bei Instabilität, Kommunikationsfehler oder ungeklärtem Abschluss. Keine Folgedienste. Keine DTC-Abfrage, Signalauswertung oder Schlussfolgerung zum Tempomat aus einer Identitätsantwort.

## Offline ausprobieren

**Steuergeräte → Diagnosewege anzeigen** zeigt den Vergleich. **TP 2.0 simulieren** prüft drei getrennte, erfundene Dialoge. **TP-Aufnahme öffnen …** ersetzt die Ansicht durch eine einzelne lokale Datei. Die bisherige ELM-UDS-Simulation bleibt getrennt.

```powershell
$cli = 'src/AutoDiag.Cli/bin/Release/net10.0/AutoDiag.Cli.dll'
dotnet $cli gd101-tp20 plan
dotnet $cli gd101-tp20 simulate 19
dotnet $cli gd101-tp20 sample 03
dotnet $cli gd101-tp20 review examples/gd101-tp20-16.json
```

Die drei Beispieldateien enthalten frei erfundene TP-Ziele und CAN-Paare. Im Entwicklungspaket liegen die Dateien direkt neben der Anwendung. Keine Verwendung als Fahrzeugprofil.

Das Format `autodiag.gd101-tp20.v1` enthält genau ein Ziel, Quelle `simulation` oder `manual-unverified`, lokalen Alias, Aufnahmezeit mit Zeitzone, Herkunft der TP-Zuordnung, Zielbyte, Spannungswert in Volt und gemeldeten Treiberabschluss. Die Beispiele verwenden einen synthetischen Zeitnullpunkt. Fehlende Originalzeiten dürfen nicht ersetzt werden. Die normalisierten Frames enthalten Mikrosekunden ab Aufnahmebeginn, Richtung tx/rx, ganzzahlige CAN-ID und Hex-Nutzdaten ohne Kennung. Keine vollständigen Busmitschnitte importieren. Maximal 128 Frames, fünf Sekunden, 128 KiB. Der Einzelwert von 11,8 bis 15,5 V ist nur eine Bereichsprüfung.

Das enge Prüfprofil verlangt C0/D0, A0/A1, eine Identitätsanfrage, korrekte Sequenz und Länge, passende Blockbestätigungen, T1 für Bestätigungen, T3 zwischen Antwort-Datenframes und beidseitiges A8. Keine allgemeine Zeit- oder Normkonformitätsprüfung. Fehlende Frames bleiben unvollständig. Ablehnung, ausstehende Antwort, ungültige Daten und offener Abschluss bleiben unterscheidbar. `complete` bezieht sich ausschließlich auf die positive, abgeschlossene Aufzeichnung. `liveAllowed` bleibt immer falsch.
