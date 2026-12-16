# Quellen und Fahrzeugprofil

Aktueller [Q5-Abgleich für Gateway, ABS und Lenksäule](Q5-DIAGNOSEWEGE.md) mit Grenzen der KWP2000- und TP-2.0-Zuordnung.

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

### ELM327 Mode 03 over the GD101 serial interface

The [ELM Electronics ELM327 datasheet](https://www.elmelectronics.com/wp-content/uploads/2017/01/ELM327DS.pdf) documents the AT command set, protocol selection and CAN headers (pp. 10–29, 37, 42–45, 61, 91). This describes ELM command semantics. Actual support on the GD101 and the vehicle is unverified. No third-party diagnostic implementation was used.

The separately supervised fault operation runs in one exclusive serial session. The fixed sequence after the existing ATI/ATRV gate is `ATD ATM0 ATTP6 ATDPN ATCAF1 ATFCSM0 ATCFC1 ATH1 ATSH7E0 ATCRA7E8 0100 ATRV 03`. Each token is one command terminated by CR. Adapter settings are for this test and may remain active after closing the port. No persistent protocol selection or search is requested. Protocol number 6 is required without the auto prefix. Each setup acknowledgement must be complete. Automatic CAN formatting and flow control are handled by the adapter. Headers remain visible for checking the CAN ID, payload length and ISO-TP sequence. The first request expects a nonzero PID bitmap in a positive 41 00 response on 7E8, establishing only a standard OBD route. Both voltage samples must be in the development range. The operator must independently confirm stable power.

One diagnostic request per step, no retry. Reject additional or mixed respondents, missing headers, malformed framing, sequence gaps and missing final prompt. Receive budget 4 seconds per phase including the quiet interval. Less than 256 bytes for preparation, less than 4096 for the final serial reply, at most 512 application bytes. No new fault-operation step after 25 seconds, supervisor deadline 40 seconds. An unconfirmed close prevents publication of a positive result. The application stores ELM and J2534 Mode 03 reports under different source identifiers and refuses cross-transport history comparisons. No Mode 07, Mode 0A, OEM scan or clearing operation.
- Workshop plans are original guidance based on documented module roles, no copied OEM data tables. Manual signal matrix uses abstract, normalized states, not ECU byte or bit definitions. A clutch test may be nonapplicable, and +/- may not be independent signals.
- Offline UDS 0x19/02 response structure and availability mask: https://uds.readthedocs.io/en/stable/pages/knowledge_base/service.html ; ECU ID names: https://mk4-wiki.denkdose.de/artikel/can-bus/protokolle/uds/sid_22 . No UDS requests sent to the vehicle. DTCs retained in 24-bit hex without a confirmed format; F187/F188/F189 raw payload plus printable ASCII preview only.

## GD101 first contact · offline only

The first-contact transcript evaluator uses the existing ELM and UDS facts cited above. Its only ECU operations are the two fixed identity reads F187 and F189. The in-memory link checks each expected command against the recorded exchange. Each identity field must come from the same declared responder. No imported CAN ID is passed to the serial worker. The three virtual pairs are invented test data. No verified Q5 gateway route, discovery service or installation list is implied.

## v0.4.0 — UDS read boundary

Public requirement references (interface facts only, no implementation copied):
- UDS read request and response structure, DTC mask and negative response: https://uds.readthedocs.io/en/stable/pages/knowledge_base/service.html
- Standard identity DID meanings: https://uds.readthedocs.io/en/v5.0.0/pages/knowledge_base/did.html
- J2534 04.04 receive indications and send/filter semantics: https://quantexlab.de/de/develop/j2534/pt_readmsg.html , https://quantexlab.de/de/develop/j2534/pt_writemsg.html , https://quantexlab.de/de/develop/j2534/pt_start_msgfilt.html
- Q5 logical module candidate roles: https://wiki.ross-tech.com/wiki/index.php/Audi_Q5_%288R%29

The new engine experiment uses the existing 11-bit 500 kbit/s candidate pair 7E0/7E8, confirms a structurally valid Mode 01 PID 00 reply in the same channel, and sends exactly one named UDS read (F187/F188/F189 or 19/02 with mask FF). This does not establish that the respondent is the VAG module 01 or supports UDS; no request is sent to any other route. The driver owns ISO-TP segmentation and flow control. No session changes, tester-present, security access, arbitrary DIDs, or address probes. No automatic retry. UDS wait budget 4 s, at most eight pending responses; worker deadline 25 s. Timing values are local conservative experiment limits, not claims about the ECU's P2/P2* parameters. On timeout, unsupported service, framing error or missing reply, stop and retain the evidence. J2534 04.04 specifies ExtraDataIndex equals DataSize without extra data; strict checking may reject a vendor-specific driver behavior. Verify on bench before changing it. No hardware verification yet.

KWP2000 and VW TP2.0 still need an independent protocol requirements review and real ECU route evidence; neither is implemented. No guessed physical mapping for logical VAG addresses 01, 03, 16, 19. The module catalog is a candidate list only.

## v0.8.0
- Manufacturer download: https://godiag.com/pages/download/godiag (GD101 J2534 package; not bundled).
- Read API behavior reference: https://www.scandoc.de/ja/develop/j2534/pt_readmsg.html (message count, timeout, empty buffer, overflow; interface facts only). Single PID 00 test uses the already existing fixed route and ISO-TP driver path; no new OEM operation. Native read now checks count even on timeout and stops on inconsistent buffer-empty/count. This behavior is not yet verified with the GD101.

## v0.9.1
Offline KWP/TP2 and freeze-frame interpretation only; see [LEGACY-PROTOCOLS.md](LEGACY-PROTOCOLS.md). No new ECU transport or request has been enabled.
