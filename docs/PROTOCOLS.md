# Quellen und Fahrzeugprofil

Stand 0.2.0: nicht verifizierte Implementierung. Herstellerdokumentation hat Vorrang.

- J2534 v04.04 READ_VBATT: https://www.scandoc.org/en/develop/j2534/pt_ioctl.html (mV, Device-ID, ohne Kanal)
- Flow-Control-Filter: https://www.scandoc.org/en/develop/j2534/pt_start_msgfilt.html (RX-Pattern und TX-Flow-Control-ID)
- ISO15765-Transfer: https://www.scandoc.net/de/develop/j2534/pt_writemsg.html
- J2534 v04.04 Header: https://github.com/joeyoravec/j2534-logger/blob/master/ptshim32/j2534_v0404.h
- Mode 01 PID-Skalierungen: https://obd-data.com/pids/
- Tempomat-Messwertlogik: https://wiki.ross-tech.com/wiki/index.php/Checking_Cruise_Control_using_Measuring_Values

Audi Q5 8R 2010 2.0 TDI 170 PS quattro (Nutzerangabe). Motorcode, Getriebe, Teilenummern und ECU-Softwarestand offen. VAG-Adressen 01, 03, 16, 19 sind zunächst nur Profileinträge. Kein Nachweis der tatsächlichen Busadressierung. Klassische Diesel-Messwertgruppe 006 kann je nach ECU hilfreich sein; UDS-Steuergeräte benötigen andere Messwertdefinitionen. Keine blind übernommenen DIDs oder Bitzuordnungen. SET/− sowie RESUME/+ können zusammengefasste Signale sein, nicht notwendigerweise getrennt erfassbar. Kein Teiletausch allein aus einem fehlenden Signal.
