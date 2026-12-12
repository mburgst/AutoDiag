namespace AutoDiag.Core;

public sealed record ModuleHistoryObservation(DateTimeOffset CapturedAt,string ToolVersion,string Reachability,string Installation,string? PartNumber,string? SoftwareVersion,string? Protocol);
public sealed record ModuleHistoryChange(DateTimeOffset Before,DateTimeOffset After,string Field,string OldValue,string NewValue,bool ToolVersionChanged);
public sealed record ModuleHistoryRow(string Address,string Name,IReadOnlyList<ModuleHistoryObservation> Observations,IReadOnlyList<ModuleHistoryChange> Changes,int UntestedCaptures,int IdentityIncompleteCaptures,int ContradictoryCaptures);
public sealed record ModuleHistoryResult(string Schema,string Source,string Tool,int CaptureCount,DateTimeOffset First,DateTimeOffset Last,IReadOnlyList<ModuleHistoryRow> Modules,string Limitation);

// Chronological review of manually associated scan files. No VIN, ECU addresses for transport, or live authorization.
public static class ModuleHistory
{
    public static ModuleHistoryResult Review(IReadOnlyList<ReferenceScanCapture> captures)
    {
        if(captures is null||captures.Count is <2 or >32)throw new InvalidDataException("Zwei bis 32 Referenzaufnahmen erforderlich.");
        foreach(var c in captures)ReferenceScans.Validate(c);
        var first=captures[0];
        for(int i=1;i<captures.Count;i++)
        {
            var c=captures[i];
            if(c.Source!=first.Source||c.VehicleAlias!=first.VehicleAlias||c.Tool!=first.Tool||c.CapturedAt<=captures[i-1].CapturedAt)
                throw new InvalidDataException("Gleiche lokale Fahrzeugkennung, Quelle und Werkzeug sowie streng aufsteigende Erfassungszeiten erforderlich.");
        }
        var indexed=captures.Select(c=>c.Modules.ToDictionary(m=>m.Address,StringComparer.Ordinal)).ToArray();
        var rows=new List<ModuleHistoryRow>();
        foreach(var module in VehicleCatalog.Q5)
        {
            var observations=new List<ModuleHistoryObservation>(captures.Count);
            for(int i=0;i<captures.Count;i++)
            {
                indexed[i].TryGetValue(module.Address,out var m);
                observations.Add(new(captures[i].CapturedAt,captures[i].ToolVersion,m?.Reachability??"not-tested",m?.Installation??"unknown",m?.PartNumber,m?.SoftwareVersion,m?.Protocol));
            }
            var changes=new List<ModuleHistoryChange>();
            for(int i=1;i<observations.Count;i++)
            {
                var a=observations[i-1];var b=observations[i];
                void Compare(string field,string? x,string? y)
                {
                    if(x is null||y is null||(x is "unknown" or "not-tested")||(y is "unknown" or "not-tested")||x==y)return;
                    changes.Add(new(a.CapturedAt,b.CapturedAt,field,x,y,a.ToolVersion!=b.ToolVersion));
                }
                Compare("reachability",a.Reachability,b.Reachability);
                Compare("installation",a.Installation,b.Installation);
                if(a.Reachability=="responded"&&b.Reachability=="responded")
                {
                    Compare("partNumber",a.PartNumber,b.PartNumber);
                    Compare("softwareVersion",a.SoftwareVersion,b.SoftwareVersion);
                    Compare("protocol",a.Protocol,b.Protocol);
                }
            }
            rows.Add(new(module.Address,module.Name,observations.AsReadOnly(),changes.AsReadOnly(),
                observations.Count(o=>o.Reachability=="not-tested"),
                observations.Count(o=>o.Reachability=="responded"&&(o.PartNumber is null||o.SoftwareVersion is null||(o.Protocol is null or "unknown"))),
                observations.Count(o=>o.Reachability=="responded"&&o.Installation=="reported-absent")));
        }
        return new("autodiag.module-history.v1",first.Source=="simulation"?"simulation":"offline-unverified",first.Tool,captures.Count,first.CapturedAt,captures[^1].CapturedAt,rows.AsReadOnly(),
            "Nur benachbarte bekannte Beobachtungen werden verglichen. Fehlende Angaben sind keine Änderung. Geänderte Werkzeugversionen, Bedingungen und Zuordnung prüfen; keine bestätigte Fahrzeugidentität, kein Nachweis eines ECU-Tauschs oder Defekts. Kein vollständiger DTC-Verlauf oder Hardwarezugriff.");
    }
    public static string Summary(ModuleHistoryResult r)
    {
        var text=new System.Text.StringBuilder();
        text.AppendLine($"{r.Source} · {r.Tool} · {r.CaptureCount} Aufnahmen");
        text.AppendLine($"{r.First:O} bis {r.Last:O}");
        foreach(var m in r.Modules)
        {
            text.AppendLine();text.AppendLine($"{m.Address} · {m.Name}");
            text.AppendLine($"{m.UntestedCaptures} ungeprüft · {m.IdentityIncompleteCaptures} Antworten mit unvollständiger Identität · {m.ContradictoryCaptures} widersprüchliche Verbauangaben");
            foreach(var o in m.Observations)
                text.AppendLine($"{o.CapturedAt:O} · {o.Reachability} · {o.Installation} · {o.PartNumber??"–"} / {o.SoftwareVersion??"–"} / {o.Protocol??"–"} · Werkzeug {o.ToolVersion}");
            if(m.Changes.Count==0)text.AppendLine("Keine vergleichbare Änderung beobachtet.");
            else foreach(var c in m.Changes)
                text.AppendLine($"{c.Before:O} → {c.After:O} · {c.Field}: {c.OldValue} → {c.NewValue}"+(c.ToolVersionChanged?" (Werkzeugversion geändert)":""));
        }
        text.AppendLine();text.AppendLine(r.Limitation);return text.ToString();
    }
}
