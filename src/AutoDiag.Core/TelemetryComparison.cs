namespace AutoDiag.Core;

public record SeriesStatistics(string Id,string Unit,int Frames,int Available,double? Minimum,double? Maximum,double? Mean,double? Last,double? LastAgeSeconds);
public record ComparisonResult(string Schema,string Source,string Vehicle,double DurationSeconds,
    SeriesStatistics Primary,SeriesStatistics Secondary, int PairedFrames,double? MeanDifference,double? MaximumAbsoluteDifference,string Limitation);
public static class TelemetryComparison
{
    public static IReadOnlyList<TelemetryFrame> Window(IReadOnlyList<TelemetryFrame> frames,int seconds)
    {
        if(seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        if(seconds==0||frames.Count==0)return frames;
        var end=frames[^1].CapturedAt;
        return frames.Where(x=>(end-x.CapturedAt).TotalSeconds<=seconds).ToArray();
    }
    public static SeriesStatistics Describe(IReadOnlyList<TelemetryFrame> frames,string id)
    {
        var pid=ObdMode01.Pids.SingleOrDefault(p=>p.Key==id)??throw new InvalidDataException("Unbekannter Messwert.");
        int count=0;
        double min=double.PositiveInfinity,max=double.NegativeInfinity,mean=0,last=0;
        DateTimeOffset lastAt=default;
        foreach(var frame in frames)
        {
            var sample=frame.Values.SingleOrDefault(v=>v.Id==id)?.Value;
            if(sample is not double value)continue;
            count++; min=Math.Min(min,value); max=Math.Max(max,value);
            mean+=(value-mean)/count; last=value; lastAt=frame.CapturedAt;
        }
        return new(id,pid.Unit,frames.Count,count,count==0?null:min,count==0?null:max,count==0?null:mean,
            count==0?null:last,count==0?null:(frames[^1].CapturedAt-lastAt).TotalSeconds);
    }
    public static ComparisonResult Compare(TelemetryRecording recording,string primary,string secondary,int seconds=0)
    {
        Telemetry.Validate(recording);var frames=Window(recording.Frames,seconds);var a=Describe(frames,primary);var b=Describe(frames,secondary);
        // A shared frame is not proof of simultaneous physical sampling. Only compatible units; no interpolation.
        var pairs=frames.Select(f=>(A:f.Values.Single(v=>v.Id==primary).Value,B:f.Values.Single(v=>v.Id==secondary).Value)).Where(p=>p.A.HasValue&&p.B.HasValue).ToArray();
        var differences=a.Unit==b.Unit?pairs.Select(p=>p.A!.Value-p.B!.Value).ToArray():Array.Empty<double>();
        return new("autodiag.comparison.v1",recording.Source,recording.Vehicle,(frames[^1].CapturedAt-frames[0].CapturedAt).TotalSeconds,a,b,pairs.Length,
            differences.Length==0?null:differences.Average(),differences.Length==0?null:differences.Max(x=>Math.Abs(x)),
            "Deskriptiver Vergleich innerhalb derselben Aufzeichnung. Messrahmen können sequenzielle Abfragen enthalten; kein Nachweis gleichzeitiger Messung, keine Kausalitäts- oder Bauteildiagnose. Differenzen nur bei gleicher Einheit.");
    }
}

public record PlotPreset(string Schema,string Primary,string Secondary,int WindowSeconds);
public static class PlotPresets
{
    public static void Validate(PlotPreset p){
        if(p.Schema!="autodiag.plot-preset.v1" || !ObdMode01.Pids.Any(x=>x.Key==p.Primary) || !ObdMode01.Pids.Any(x=>x.Key==p.Secondary) || p.WindowSeconds is not (0 or 60 or 300 or 900))throw new InvalidDataException("Ungültiger Diagramm-Favorit.");
    }
    public static PlotPreset Load(string path){if(new FileInfo(path).Length>4096)throw new InvalidDataException("Favoritendatei zu groß.");var p=System.Text.Json.JsonSerializer.Deserialize<PlotPreset>(File.ReadAllText(path),ReportJson.Options)??throw new InvalidDataException("Leerer Favorit.");Validate(p);return p;}
    public static void Save(PlotPreset preset,string path){Validate(preset);File.WriteAllText(path,ReportJson.Serialize(preset));}
}
