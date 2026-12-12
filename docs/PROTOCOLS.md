# Quellen und Fahrzeugprofil

Stand 0.2.0: nicht verifizierte Implementierung. Herstellerdokumentation hat Vorrang.

- J2534 v04.04 READ_VBATT: https://www.scandoc.org/en/develop/j2534/pt_ioctl.html (mV, Device-ID, ohne Kanal)
- Flow-Control-Filter: https://www.scandoc.org/en/develop/j2534/pt_start_msgfilt.html (RX-Pattern und TX-Flow-Control-ID)
- ISO15765-Transfer: https://www.scandoc.net/de/develop/j2534/pt_writemsg.html
- J2534 v04.04 Header: https://github.com/joeyoravec/j2534-logger/blob/master/ptshim32/j2534_v0404.h
- Mode 01 PID-Skalierungen: https://obd-data.com/pids/
- Tempomat-Messwertlogik: https://wiki.ross-tech.com/wiki/index.php/Checking_Cruise_Control_using_Measuring_Values

Audi Q5 8R 2010 2.0 TDI 170 PS quattro (Nutzerangabe). Motorcode, Getriebe, Teilenummern und ECU-Softwarestand offen. VAG-Adressen 01, 03, 16, 19 sind zunächst nur Profileinträge. Kein Nachweis der tatsächlichen Busadressierung. Klassische Diesel-Messwertgruppe 006 kann je nach ECU hilfreich sein; UDS-Steuergeräte benötigen andere Messwertdefinitionen. Keine blind übernommenen DIDs oder Bitzuordnungen. SET/− sowie RESUME/+ können zusammengefasste Signale sein, nicht notwendigerweise getrennt erfassbar. Kein Teiletausch allein aus einem fehlenden Signal.

## v0.3.0
- Platform module overview: https://wiki.ross-tech.com/wiki/index.php/Audi_Q5_%288R%29
- Mode 03 ISO15765 application payload, DTC count and encoding: https://icanhack.nl/knowledge-base/diagnostics/obd-ii/ and https://phprell.github.io/obd-diag/en/technik/antwortformate.html . Parser deliberately expects exact ISO-TP application length (no padding). Negative, truncated or nonstandard responses are errors, never zero DTCs.
- Standard Mode 03 experiment uses the existing fixed 7E0/7E8 channel, explicit confirmation, separate worker; no OEM scan or clears. Verify actual GD101 delivery of reassembled payload and RxStatus before use.
- Workshop plans are original guidance based on documented module roles, no copied OEM data tables. Manual signal matrix uses abstract, normalized states, not ECU byte or bit definitions. A clutch test may be nonapplicable, and +/- may not be independent signals.
- Offline UDS 0x19/02 response structure and availability mask: https://uds.readthedocs.io/en/stable/pages/knowledge_base/service.html ; ECU ID names: https://mk4-wiki.denkdose.de/artikel/can-bus/protokolle/uds/sid_22 . No UDS requests sent to the vehicle. DTCs retained in 24-bit hex without a confirmed format; F187/F188/F189 raw payload plus printable ASCII preview only.
