using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoDiag.Core;

public sealed record CsvColumn([property:JsonRequired] string Header,[property:JsonRequired] string Metric,[property:JsonRequired] string Unit);
public sealed record CsvMapping([property:JsonRequired] string Schema,[property:JsonRequired] string Separator,
    [property:JsonRequired] string DecimalSeparator,[property:JsonRequired] string TimeHeader,
    [property:JsonRequired] string TimeFormat,DateTimeOffset? Start,
    [property:JsonRequired] IReadOnlyList<CsvColumn> Columns);

// Explicit mapping only; no guessing units, timestamp, column meaning or ECU identity.
public static class ExternalMeasurements
{
    public const string Source="external-csv-unverified";
    private const int MaxBytes=4*1024*1024;
    private static readonly JsonSerializerOptions Strict=new(ReportJson.Options){UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,PropertyNameCaseInsensitive=false};
    public static CsvMapping LoadMapping(string path)
    {
        using var s=File.OpenRead(path);if(s.Length>32768)throw new InvalidDataException("CSV-Zuordnung zu groß.");
        using var doc=JsonDocument.Parse(s);CheckJson(doc.RootElement);
        var m=doc.RootElement.Deserialize<CsvMapping>(Strict)??throw new InvalidDataException("CSV-Zuordnung fehlt.");
        if(m.TimeFormat=="elapsed-seconds"&&(!doc.RootElement.TryGetProperty("start",out var start)||start.ValueKind!=JsonValueKind.String||!HasOffset(start.GetString()!)))throw new InvalidDataException("Startzeit benötigt expliziten UTC-Offset.");
        Validate(m);return m;
    }
    internal static void CheckJson(JsonElement e)
    {
        if(e.ValueKind==JsonValueKind.Object){var names=new HashSet<string>(StringComparer.Ordinal);foreach(var p in e.EnumerateObject()){if(!names.Add(p.Name))throw new InvalidDataException("Doppeltes JSON-Feld.");CheckJson(p.Value);}}
        else if(e.ValueKind==JsonValueKind.Array)foreach(var x in e.EnumerateArray())CheckJson(x);
    }
    private static bool HasOffset(string t)=>t.EndsWith('Z')||t.Length>=6&&(t[^6]=='+'||t[^6]=='-')&&t[^3]==':';
    public static void Validate(CsvMapping m)
    {
        if(m.Schema!="autodiag.csv-mapping.v1"||m.Separator is not (";" or "," or "\t")||m.DecimalSeparator is not ("." or ",")||m.TimeFormat is not ("iso-offset" or "elapsed-seconds")||string.IsNullOrWhiteSpace(m.TimeHeader)||m.TimeHeader.Length>200||m.Columns is null||m.Columns.Count is <1 or >8||m.TimeFormat=="elapsed-seconds"&&(m.Start is null||m.Start==default(DateTimeOffset)))throw new InvalidDataException("Ungültige CSV-Zuordnung.");
        var headers=new HashSet<string>(StringComparer.Ordinal){m.TimeHeader};var keys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var c in m.Columns)
        {
            if(c is null||string.IsNullOrWhiteSpace(c.Header)||c.Header.Length>200||!headers.Add(c.Header)||!keys.Add(c.Metric))throw new InvalidDataException("Doppelte oder ungültige Spaltenzuordnung.");
            _=ConvertUnit(c.Metric,c.Unit,0);
        }
    }
    public static TelemetryRecording Load(string path,CsvMapping mapping)
    {
        using var s=File.OpenRead(path);if(s.Length>MaxBytes)throw new InvalidDataException("CSV-Datei zu groß (4 MiB).");
        using var r=new StreamReader(s,new UTF8Encoding(false,true),detectEncodingFromByteOrderMarks:true);return Parse(r.ReadToEnd(),mapping);
    }
    public static TelemetryRecording Parse(string csv,CsvMapping m)
    {
        Validate(m);if(Encoding.UTF8.GetByteCount(csv)>MaxBytes)throw new InvalidDataException("CSV-Datei zu groß.");
        using var r=new StringReader(csv);var header=Row((r.ReadLine()??throw new InvalidDataException("CSV leer.")).TrimStart('\uFEFF'),m.Separator[0]);
        if(header.Length!=header.Distinct(StringComparer.Ordinal).Count()||header.Any(string.IsNullOrWhiteSpace))throw new InvalidDataException("Leere oder doppelte Spaltenüberschrift.");
        int Find(string name){int i=Array.IndexOf(header,name);return i>=0?i:throw new InvalidDataException("Zugeordnete Spalte fehlt: "+name);}
        var time=Find(m.TimeHeader);var columns=m.Columns.ToDictionary(c=>c.Metric,c=>(Column:c,Index:Find(c.Header)),StringComparer.Ordinal);
        var culture=(NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();culture.NumberDecimalSeparator=m.DecimalSeparator;
        double Number(string s){if(!double.TryParse(s,NumberStyles.Float,culture,out var n)||!double.IsFinite(n))throw new InvalidDataException("Ungültige Zahl.");return n;}
        var frames=new List<TelemetryFrame>();string? line;int row=1;
        while((line=r.ReadLine()) is not null)
        {
            row++;if(string.IsNullOrWhiteSpace(line))continue;
            if(frames.Count>=Telemetry.MaxFrames)throw new InvalidDataException("Maximal 3600 Messrahmen; Datei vorher aufteilen.");
            try
            {
                var cells=Row(line,m.Separator[0]);if(cells.Length!=header.Length)throw new InvalidDataException("Spaltenzahl weicht ab.");
                DateTimeOffset stamp;
                if(m.TimeFormat=="elapsed-seconds") {double seconds=Number(cells[time]);if(seconds<0||seconds>604800)throw new InvalidDataException("Relative Zeit außerhalb 0–604800 Sekunden.");stamp=m.Start!.Value.AddSeconds(seconds);}
                else {var t=cells[time];if(!HasOffset(t)||!DateTimeOffset.TryParseExact(t,["yyyy-MM-dd'T'HH:mm:ssK","yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"],CultureInfo.InvariantCulture,DateTimeStyles.None,out stamp))throw new InvalidDataException("ISO-Zeitstempel mit explizitem Offset erwartet.");}
                if(frames.Count>0&&stamp<frames[^1].CapturedAt)throw new InvalidDataException("Zeitstempel nicht chronologisch.");
                var values=ObdMode01.Pids.Select(p=>{
                    if(!columns.TryGetValue(p.Key,out var c)||string.IsNullOrWhiteSpace(cells[c.Index]))return ObdMode01.Missing(p,"external-missing");
                    var n=ConvertUnit(p.Key,c.Column.Unit,Number(cells[c.Index]));
                    if(!double.IsFinite(n)||Math.Abs(n)>MeasurementWorkbench.MaxMagnitude)throw new InvalidDataException("Messwert außerhalb des Darstellungsbereichs.");
                    return new Measurement(p.Key,p.Label,p.Unit,n,"external-unverified");
                }).ToArray();frames.Add(new(stamp,values));
            }
            catch(Exception e) when(e is InvalidDataException or ArgumentOutOfRangeException){throw new InvalidDataException($"CSV-Zeile {row}: {e.Message}",e);}
        }
        var recording=new TelemetryRecording("autodiag.telemetry.v1",Source,"Extern zugeordnet (Identität unbestätigt)",frames);Telemetry.Validate(recording);return recording;
    }
    private static double ConvertUnit(string key,string unit,double n)
    {
        var p=ObdMode01.Pids.SingleOrDefault(x=>x.Key==key)??throw new InvalidDataException("Unbekannte Messgröße.");
        if(unit==p.Unit)return n;
        return (key,unit) switch {("coolant" or "iat","°F")=>(n-32)*5/9,("rpm","rpm")=>n,("speed","mph")=>n*1.609344,("map","bar-absolute")=>n*100,("map","mbar-absolute")=>n/10,("voltage","mV")=>n/1000,("maf","kg/h")=>n/3.6,_=>throw new InvalidDataException("Nicht unterstützte Einheit; keine automatische Umdeutung: "+key+" / "+unit)};
    }
    // Single-line CSV records, doubled quotes; reject multiline fields and malformed quotes.
    private static string[] Row(string line,char separator)
    {
        if(line.Length>65536)throw new InvalidDataException("CSV-Zeile zu lang.");
        var cells=new List<string>();var b=new StringBuilder();bool quoted=false,closed=false;
        for(int i=0;i<line.Length;i++)
        {
            char c=line[i];
            if(quoted){if(c=='"'){if(i+1<line.Length&&line[i+1]=='"'){b.Append('"');i++;}else{quoted=false;closed=true;}}else b.Append(c);continue;}
            if(c==separator){cells.Add(b.ToString());b.Clear();closed=false;if(cells.Count>128)throw new InvalidDataException("Zu viele CSV-Spalten.");continue;}
            if(closed)throw new InvalidDataException("Zeichen nach geschlossenem CSV-Feld.");
            if(c=='"'){if(b.Length!=0)throw new InvalidDataException("Ungültige CSV-Anführungszeichen.");quoted=true;}else b.Append(c);
        }
        if(quoted)throw new InvalidDataException("Offenes CSV-Feld; mehrzeilige Felder werden nicht unterstützt.");cells.Add(b.ToString());return cells.ToArray();
    }
}
