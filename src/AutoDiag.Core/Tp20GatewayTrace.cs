namespace AutoDiag.Core;

// Normalized frames from one observed channel, never an acquisition plan.
public sealed record GatewayTraceCapture(string Schema,string Source,string Origin,string VehicleAlias,
    DateTimeOffset? CapturedAt,Tp20Frame[] Frames);
public sealed record GatewayService(string Request,string Outcome,int Bytes,int? NegativeCode);
public sealed record GatewayTraceReport(string Source,string Origin,string VehicleAlias,DateTimeOffset? CapturedAt,
    string State,string Detail,int FramesChecked,bool ChannelClosed,GatewayService[] Services,
    string? ObservedTarget,string? SetupAnswer,Tp20Pair[] Pairs,string? PartCandidate,string? VersionCandidate,
    string Comparison)
{
    public bool LiveAllowed => false;
    public bool RouteConfirmed => false;
    public string Limit => "Offline · Die Spur belegt weder Verbau noch Erreichbarkeit am eigenen Q5.";
}

public static class Tp20GatewayTrace
{
    public const string Schema="autodiag.tp20-gateway-trace.v1";
    public static GatewayTraceReport Load(string path)=>Parse(ReferenceScans.ReadText(path));
    public static GatewayTraceReport Parse(string text)=>
        Inspect(Gd101Identity.ReadCapture<GatewayTraceCapture>(text,allowUnknownTime:true));

    public static GatewayTraceReport Inspect(GatewayTraceCapture c)
    {
        static bool Label(string? s,int max)=>!string.IsNullOrWhiteSpace(s) && s.Length<=max &&
            s==s.Trim() && !s.Any(char.IsControl);
        if (c==null || c.Schema!=Schema || c.Source is not ("simulation" or "manual-unverified" or "published-unverified") ||
            !Label(c.VehicleAlias,64) || !Label(c.Origin,200) || c.CapturedAt==DateTimeOffset.MinValue ||
            c.CapturedAt>DateTimeOffset.UtcNow.AddMinutes(5))
            throw new InvalidDataException("Ungültige Quelle, Zeit oder Kennzeichnung der Gateway-Spur.");
        Gd101Tp20.ValidateFrames(c.Frames);
        var channel=new Gd101Tp20.Replay(c.Frames);
        var services=new List<GatewayService>();
        bool closed=false;
        GatewayTraceReport Result(string state,string detail,int? target=null,Tp20Pair[]? pairs=null,
            string? part=null,string? version=null,string comparison="unresolved") =>
            new(c.Source,c.Origin,c.VehicleAlias,c.CapturedAt,state,detail,channel.Checked,closed,services.ToArray(),
                target?.ToString("X2"),(target+0x200)?.ToString("X3"),pairs??[],part,version,comparison);

        if (c.Frames.Length==0 || DiagnosticHex.Parse(c.Frames[0].Hex,8) is not [>0,0xC0,..] setup)
            return Result("missing-setup","Kein vollständiger Kanalaufbau ab dem ersten Frame.");
        int dest=setup[0];
        KwpEvidence Read(byte option)
        {
            var reply=channel.ReadIdentity(option);
            services.Add(new($"1A {option:X2}",reply.Outcome,reply.Raw.Length/2,reply.NegativeCode));
            return reply;
        }
        try
        {
            channel.Begin(dest);
            var record=Read(0x9F);
            channel.CheckKeepalive();
            KwpEvidence? identity=null;
            if (!channel.AtDisconnect && record.Outcome=="positive-option-unverified")
            {
                identity=Read(0x9B);
                channel.CheckKeepalive();
                if (!channel.AtDisconnect && identity.Outcome=="positive-option-unverified")
                {
                    // Optional final record in the published comparison. Its contents stay opaque.
                    var tail=Read(0x91);
                    if (tail.Outcome!="positive-option-unverified")
                        return Result(tail.Outcome,"Keine positive Folgeantwort auf 1A 91.");
                    if (!tail.Raw.StartsWith("5A91",StringComparison.Ordinal))
                        return Result("unexpected-tail","Ungeklärte Folgeantwort. Keine Zuordnung übernommen.");
                    channel.CheckKeepalive();
                }
            }
            channel.Close();
            closed=true;
            if (!channel.AtEnd) return Result("extra-frames","Weitere Frames nach dem Kanalabschluss.");
            if (identity!=null && identity.Outcome!="positive-option-unverified")
                return Result(identity.Outcome,"Keine positive Folgeantwort auf 1A 9B.");
            var (state,pairs)=Tp20GatewayObservation.Decode(record);
            if (state is not ("pattern-unverified" or "partial-pattern"))
                return Result(state,"Keine eindeutige Auswertung der Antwort auf 1A 9F.");
            var own=pairs.SingleOrDefault(p=>p.Label=="19");
            if (own==null) return Result("gateway-missing","Im Antwortmuster fehlt das Paar für 19.");
            if (own.CandidateHex!=dest.ToString("X2"))
                return Result("gateway-conflict","Das Paar für 19 widerspricht dem beobachteten Kanalaufbau.");
            if (identity==null)
                return Result("record-only","Kanal und Paar 19 passen zusammen. 1A 9B fehlt.",dest,pairs);
            var (part,version)=Tp20Observation.IdentityPattern(identity);
            if (part==null)
                return Result("opaque-identity","Das Kennungsmuster lässt sich nicht vergleichen.",dest,pairs);
            var comparison=part!="8T0907468T" ? "other-part" :
                version!="0105" ? "other-version" : "same-part-version";
            return Result(state,"Kanal und Paar 19 passen zusammen. Kennungsmuster aus demselben Kanal.",
                dest,pairs,part,version,comparison);
        }
        catch (Gd101Tp20.Stop stop) { return Result(stop.State,stop.Message); }
    }
}
