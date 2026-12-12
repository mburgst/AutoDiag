using System.Globalization;
using System.Text;
using System.Text.Json;
namespace AutoDiag.Core;

public record Measurement(string Id, string Label, string Unit, double? Value, string Quality, string? Raw = null);
public record TelemetryFrame(DateTimeOffset CapturedAt, IReadOnlyList<Measurement> Values);
public record TelemetryRecording(string Schema, string Source, string Vehicle, IReadOnlyList<TelemetryFrame> Frames);
public static class ObdMode01
{
    public record Pid(byte Id, string Key, string Label, string Unit, int Bytes);
    public static IReadOnlyList<Pid> Pids { get; } = Array.AsReadOnly(new Pid[] {
        new(0x04,"load","Motorlast","%",1), new(0x05,"coolant","Kühlmittel","°C",1),
        new(0x0B,"map","Saugrohrdruck absolut","kPa",1), new(0x0C,"rpm","Drehzahl","1/min",2),
        new(0x0D,"speed","Geschwindigkeit","km/h",1), new(0x0F,"iat","Ansaugluft","°C",1),
        new(0x10,"maf","Luftmasse","g/s",2), new(0x42,"voltage","Steuergerätespannung","V",2) });
    public static bool Supports(byte page, ReadOnlySpan<byte> response, byte pid)
    {
        if(page%32!=0 || response.Length!=6 || response[0]!=0x41 || response[1]!=page) throw new InvalidDataException("Ungültige PID-Bitmap.");
        int bit=pid-page-1; return bit>=0 && bit<32 && (response[2+bit/8] & (0x80>>(bit%8)))!=0;
    }
    public static Measurement Decode(Pid pid, ReadOnlySpan<byte> response)
    {
        var raw=Convert.ToHexString(response);
        if(response.Length!=pid.Bytes+2 || response[0]!=0x41 || response[1]!=pid.Id)
            return new(pid.Key,pid.Label,pid.Unit,null,"invalid-response",raw);
        int a=response[2], ab=pid.Bytes==2?a*256+response[3]:a;
        double value=pid.Id switch {0x04=>a*100.0/255,0x05 or 0x0F=>a-40,0x0B or 0x0D=>a,0x0C=>ab/4.0,0x10=>ab/100.0,0x42=>ab/1000.0,_=>throw new NotSupportedException()};
        return new(pid.Key,pid.Label,pid.Unit,value,"ok",raw);
    }
    public static Measurement Missing(Pid p,string quality)=>new(p.Key,p.Label,p.Unit,null,quality);
}
public static class Telemetry
{
    public const int MaxFrames=3600;
    public static TelemetryFrame DemoFrame(int second, bool coldRunning=false)
    {
        double temp=20+70*(1-Math.Exp(-second/80.0));
        if(coldRunning) temp=20+50*(1-Math.Exp(-second/65.0));
        var numbers=new Dictionary<string,double>{{"load",20+4*Math.Sin(second/6.0)},{"coolant",temp},{"map",100+5*Math.Sin(second/8.0)},{"rpm",810+18*Math.Sin(second/3.0)},{"speed",0},{"iat",20+second/60.0},{"maf",11+Math.Sin(second/3.0)},{"voltage",14.1+0.12*Math.Sin(second/8.0)}};
        return new(DateTimeOffset.UtcNow,ObdMode01.Pids.Select(p=>new Measurement(p.Key,p.Label,p.Unit,Math.Round(numbers[p.Key],2),"synthetic")).ToArray());
    }
    public static TelemetryRecording MakeDemo(int count,bool cold=false)
    {
        if(count<1||count>MaxFrames)throw new ArgumentOutOfRangeException(nameof(count));
        var start=DateTimeOffset.UtcNow;
        return new("autodiag.telemetry.v1","simulation",Demo.Vehicle,Enumerable.Range(0,count).Select(i=>DemoFrame(i,cold) with {CapturedAt=start.AddSeconds(i)}).ToArray());
    }
    public static TelemetryRecording Load(string path)
    {
        if(new FileInfo(path).Length>16*1024*1024)throw new InvalidDataException("Aufzeichnung zu groß.");
        var r=JsonSerializer.Deserialize<TelemetryRecording>(File.ReadAllText(path),ReportJson.Options)??throw new InvalidDataException("Leere Aufzeichnung.");
        Validate(r);return r;
    }
    public static void Validate(TelemetryRecording r)
    {
        if(r.Schema!="autodiag.telemetry.v1"||r.Source is not ("simulation" or "obd-mode01-experimental" or ExternalMeasurements.Source)||r.Frames is null||r.Frames.Count<1||r.Frames.Count>MaxFrames||string.IsNullOrWhiteSpace(r.Vehicle))throw new InvalidDataException("Unbekannte oder ungültige Aufzeichnung.");
        DateTimeOffset previous=DateTimeOffset.MinValue;
        foreach(var f in r.Frames){if(f is null||f.CapturedAt<previous||f.Values is null||f.Values.Count!=ObdMode01.Pids.Count||f.Values.Any(v=>v is null)||f.Values.Select(v=>v.Id).Distinct().Count()!=f.Values.Count)throw new InvalidDataException("Ungültiger Messrahmen.");previous=f.CapturedAt;
            foreach(var v in f.Values){var p=ObdMode01.Pids.SingleOrDefault(x=>x.Key==v.Id);if(p is null||p.Unit!=v.Unit||p.Label!=v.Label||(v.Value is double n&&!double.IsFinite(n))||(r.Source=="simulation"?v.Quality!="synthetic"||v.Value is null:r.Source==ExternalMeasurements.Source ? v.Raw is not null||v.Quality is not ("external-unverified" or "external-missing")||(v.Quality=="external-unverified")!=(v.Value is not null) : v.Quality is not ("ok" or "unsupported" or "no-response" or "invalid-response")||(v.Quality=="ok")!=(v.Value is not null)))throw new InvalidDataException("Ungültige Messwertqualität oder Quelle.");}}
    }
    public static void Save(TelemetryRecording r,string path){Validate(r);File.WriteAllText(path,ReportJson.Serialize(r));}
    public static void Csv(TelemetryRecording r,string path)
    {
        Validate(r);using var w=new StreamWriter(path,false,new UTF8Encoding(true));w.WriteLine("source;timestamp;id;unit;value;quality;raw");
        foreach(var f in r.Frames)foreach(var v in f.Values)w.WriteLine(string.Join(';',r.Source,f.CapturedAt.ToString("O"),v.Id,v.Unit,v.Value?.ToString(CultureInfo.InvariantCulture)??"",v.Quality,SafeRaw(v.Raw)));
    }
    private static string SafeRaw(string? raw)=>raw is not null&&raw.All(Uri.IsHexDigit)?raw:"";
}
