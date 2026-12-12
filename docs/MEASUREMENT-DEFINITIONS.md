# Local signal definitions (v1, offline only)

See `examples/definitions-demo.json`. It is an original synthetic fixture, not an OEM address map, and its bytes are not intended for transmission. The schema contains `schema: autodiag.definitions.v1` and 1–256 `signals`.

| Field | Semantics |
|---|---|
| id, label, unit | Unique signal identifier, human label and physical unit |
| ecu | Exact module, partNumber, softwareVersion, protocol (`synthetic`, `uds`, `kwp2000`) |
| responsePrefixHex | Expected reassembled application response prefix. UDS requires 62 followed by DID; this is a matching rule, not a send operation. |
| payloadBytes | Exact full payload length, 1–4095 |
| offset, width | Zero-based byte offset from start of full payload, width 1–4, entirely after prefix |
| byteOrder, signed | `big` or `little`, two's-complement if signed |
| factor, bias | Physical = decoded integer × factor + bias; finite, nonzero factor |
| bit | Optional bit position (0 = least significant bit of assembled integer); requires unsigned, factor 1, bias 0 |
| provenance | Original source/observation description; no copied proprietary definitions |
| validation | `synthetic` or `unverified`; no verified/live status in v1 |

Unknown JSON properties, duplicate IDs and invalid field ranges are rejected. Fingerprints compare exact strings. A mismatched ECU, prefix or length produces a missing value with a reason; this is not a negative switch result. Unverified definitions cannot become verified by decoding successfully. No OEM definitions or license-restricted datasets are bundled. Never send these bytes to a vehicle. Real definition promotion requires independently obtained and documented evidence, validation and a separate reviewed live layer. No KWP2000 transport is implemented merely because the format can describe its payloads.

## Trace schema
`autodiag.uds-trace.v1`, `operation` (`part`, `software`, `version`, `faults`), `replies` (up to 64 objects with nondecreasing `elapsedMs` and `hex` application payloads). The evaluator never sleeps or calls hardware; elapsed times model receipt relative to the request. Stops at first matching final response, invalid reply, deadline or pending limit; unrelated responses retained. Traces are always offline-unverified, even for the demo. This is not a generic CAN log parser. Imported data may contain sensitive ECU information: keep private files outside the repository. No upload or telemetry.
