using System.Text.Json;
using System.Text.Json.Serialization;
namespace AutoDiag.Core;

// A local data definition is not a transport route or permission to send a request.
public record EcuFingerprint(string Module, string PartNumber, string SoftwareVersion, string Protocol);
public record SignalDefinition(string Id, string Label, string Unit, EcuFingerprint Ecu,
    string ResponsePrefixHex, int PayloadBytes, int Offset, int Width, string ByteOrder,
    bool Signed, double Factor, double Bias, int? Bit, string Provenance, string Validation);
public record DefinitionCatalog(string Schema, IReadOnlyList<SignalDefinition> Signals);
public record DecodedSignal(string Source, string DefinitionId, EcuFingerprint Ecu, double? Value,
    string Unit, string Quality, string RawHex, string Provenance);

public static class MeasurementDefinitions
{
    public static DefinitionCatalog Load(string path)
    {
        if (new FileInfo(path).Length > 256_000) throw new InvalidDataException("Definitionsdatei zu groß.");
        var options = new JsonSerializerOptions(ReportJson.Options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        var catalog = JsonSerializer.Deserialize<DefinitionCatalog>(File.ReadAllText(path), options)
            ?? throw new InvalidDataException("Leere Definitionsdatei.");
        Validate(catalog); return catalog;
    }
    private static bool Text(string? s, int max=200) => !string.IsNullOrWhiteSpace(s) && s.Length<=max && !s.Any(char.IsControl);
    private static bool Fingerprint(EcuFingerprint? e) => e is not null && Text(e.Module,20) && Text(e.PartNumber) && Text(e.SoftwareVersion) && e.Protocol is "synthetic" or "uds" or "kwp2000";
    public static void Validate(DefinitionCatalog c)
    {
        if(c.Schema!="autodiag.definitions.v1" || c.Signals is null || c.Signals.Count is <1 or >256) throw new InvalidDataException("Ungültiger Definitionskatalog.");
        var ids=new HashSet<string>(StringComparer.Ordinal);
        foreach(var d in c.Signals)
        {
            if(d is null || !Text(d.Id,80) || !ids.Add(d.Id) || !Text(d.Label) || !Text(d.Unit,30) || !Fingerprint(d.Ecu) || !Text(d.Provenance,1000)
               || d.Validation is not ("synthetic" or "unverified") || (d.Validation=="synthetic")!=(d.Ecu.Protocol=="synthetic")
               || d.PayloadBytes is <1 or >4095 || d.Width is <1 or >4 || d.Offset<0 || d.Offset>d.PayloadBytes-d.Width
               || d.ByteOrder is not ("big" or "little") || !double.IsFinite(d.Factor) || d.Factor==0 || !double.IsFinite(d.Bias)
               || (d.Bit is int bit && (bit<0 || bit>=d.Width*8 || d.Signed || d.Factor!=1 || d.Bias!=0)))
                throw new InvalidDataException("Ungültige oder doppelte Messwertdefinition.");
            var prefix=Hex(d.ResponsePrefixHex);
            if(prefix.Length>d.Offset || (d.Ecu.Protocol=="uds" && (prefix.Length!=3 || prefix[0]!=0x62)))
                throw new InvalidDataException("Antwortpräfix und Feldposition passen nicht; nur UDS 62 + DID für UDS-Definitionen.");
        }
    }
    private static byte[] Hex(string? value)
    {
        if(value is null || value.Length>16000) throw new InvalidDataException("Ungültiges Hexfeld.");
        var s=string.Concat(value.Where(c=>!char.IsWhiteSpace(c)));
        if(s.Length==0 || s.Length%2!=0 || !s.All(Uri.IsHexDigit)) throw new InvalidDataException("Ungültiges Hexfeld.");
        return Convert.FromHexString(s);
    }
    public static DecodedSignal Decode(DefinitionCatalog c, string id, EcuFingerprint identity, string response)
    {
        Validate(c);
        var d=c.Signals.SingleOrDefault(x=>x.Id==id)??throw new InvalidDataException("Messwertdefinition nicht gefunden.");
        var bytes=Hex(response); var raw=Convert.ToHexString(bytes);
        DecodedSignal Result(double? n,string q)=>new(d.Validation=="synthetic"?"simulation":"manual-unverified",d.Id,identity,n,d.Unit,q,raw,d.Provenance);
        if(identity!=d.Ecu) return Result(null,"identity-mismatch");
        if(bytes.Length!=d.PayloadBytes || !bytes.AsSpan().StartsWith(Hex(d.ResponsePrefixHex))) return Result(null,"response-mismatch");
        ulong value=0;
        for(int i=0;i<d.Width;i++) value=(value<<8)|bytes[d.Offset+(d.ByteOrder=="big"?i:d.Width-1-i)];
        double number;
        if(d.Bit is int bit) number=(value>>bit)&1;
        else if(d.Signed && (value&(1UL<<(d.Width*8-1)))!=0) number=(long)value-(1L<<(d.Width*8));
        else number=value;
        number=number*d.Factor+d.Bias;
        return double.IsFinite(number)?Result(number,d.Validation=="synthetic"?"synthetic":"unverified-definition"):Result(null,"numeric-overflow");
    }
}
