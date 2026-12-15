namespace AutoDiag.Core;
public record ObdFaultReport(string Source,string Responder,string Status,IReadOnlyList<string> Codes,string Raw,string Limitation);
public static class ObdFaults
{
    public static string HistorySource(ObdFaultReport report)
    {
        if(report.Responder!="7E8" || report.Status!="positive-response" || report.Raw==null || report.Codes==null ||
            !ParseHex(report.Raw).Codes.SequenceEqual(report.Codes))
            throw new InvalidDataException("Keine konsistente positive experimentelle Mode-03-Antwort.");
        return report.Source switch
        {
            "obd-mode03-experimental"=>"unverified-obd-mode03-7E8",
            "elm-mode03-experimental"=>"unverified-elm-mode03-7E8",
            _=>throw new InvalidDataException("Unzulässige Quelle für die Mode-03-Antwort.")
        };
    }
    public static string Decode(byte high,byte low){char family="PCBU"[high>>6];return $"{family}{((high>>4)&3)}{(high&15):X1}{low:X2}";}
    // Input is reassembled ISO-TP application payload, not a raw CAN frame.
    public static ObdFaultReport Parse(ReadOnlySpan<byte> payload,string source="offline-unverified",string responder="not-verified")
    {
        if(payload.Length<2||payload[0]!=0x43)throw new InvalidDataException("Keine positive Mode-03-CAN-Antwort.");
        int count=payload[1];if(payload.Length!=2+2*count)throw new InvalidDataException("DTC-Anzahl passt nicht zur Nutzdatenlänge (ISO-TP-Payload ohne Padding erforderlich).");
        var codes=new List<string>();for(int i=0;i<count;i++){byte a=payload[2+i*2],b=payload[3+i*2];if(a==0&&b==0)throw new InvalidDataException("Null-DTC innerhalb der angegebenen Anzahl.");codes.Add(Decode(a,b));}
        return new(source,responder,"positive-response",codes,Convert.ToHexString(payload),"Nur bestätigte abgasbezogene Standard-OBD-DTCs des Antwortgebers. Kein vollständiger VAG-Fehlerscan; leere Liste beweist kein fehlerfreies Fahrzeug.");
    }
    public static ObdFaultReport ParseHex(string hex){if(hex.Length>2048)throw new InvalidDataException("Payload zu groß.");return Parse(Convert.FromHexString(string.Concat(hex.Where(c=>!char.IsWhiteSpace(c)))));}
}
