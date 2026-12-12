namespace AutoDiag.Core;

public sealed record GuidedSignalStep(string Step,string State,int Known,int Required,string Instruction);
public sealed record GuidedSignalReview(string Schema,string Source,string Context,IReadOnlyList<GuidedSignalStep> Steps,string? Next,string Limitation);

// Completeness of normalized observations, not component health or hardware authorization.
public static class GuidedSignalPlan
{
    private static readonly string[] Order=["on","set","resume","plus","minus","cancel","off","brake-light","brake-pedal","clutch"];
    public static GuidedSignalReview Review(DossierInput input)
    {
        if(input.Topic!="cruise")throw new InvalidDataException("Tempomatakte erforderlich.");
        var report=DiagnosticDossier.Review(input);
        var rows=SignalMatrix.Analyze(input.Signals!).Evidence.ToDictionary(r=>(r.Step,r.Channel));
        var steps=new List<GuidedSignalStep>();
        foreach(var step in Order)
        {
            int required=DigitalSignals.Pedal(step)?3:6, known=0;
            foreach(var channel in DigitalSignals.Pedal(step)?new[]{"01"}:new[]{"01","16"})
                if(rows.TryGetValue((step,channel),out var r))known+=(r.Before.HasValue?1:0)+(r.During.HasValue?1:0)+(r.After.HasValue?1:0);
            string state=step=="clutch"&&input.Context=="automatic"?"not-applicable":step=="clutch"&&input.Context=="unknown"?"context-required":known==required?"complete":known==0?"missing":"partial";
            string hint=step switch{"on"=>"Ausgang AUS, EIN betätigen, EIN beibehalten.","off"=>"Ausgang EIN, AUS betätigen, AUS beibehalten.","clutch" when state=="context-required"=>"Getriebevariante bestätigen; keine Kupplungsprüfung voraussetzen.","clutch" when state=="not-applicable"=>"Für gewählte Automatik nicht anwendbar.",_=>"Ausgangszustand erfassen, Bedienhandlung ausführen, anschließend loslassen und erneut erfassen."};
            steps.Add(new(step,state,known,required,hint));
        }
        return new("autodiag.guided-signals.v1",report.Source,input.Context,steps,steps.FirstOrDefault(s=>s.State is "missing" or "partial")?.Step,"Nur normalisierte Standprüfungen. Vollständigkeit ist kein Nachweis funktionierender GRA. Reihenfolge ist eine Bedienhilfe, keine Hardwarefreigabe. Getriebe und Quelle nicht unabhängig verifiziert.");
    }
    public static string Summary(GuidedSignalReview r)=>$"{r.Steps.Count(s=>s.State=="complete")} vollständige Prüfschritte · {r.Steps.Count(s=>s.State is "missing" or "partial")} offen · {r.Source}\n"+string.Join("\n",r.Steps.Select(s=>$"{s.Step}: {s.State} ({s.Known}/{s.Required}) · {s.Instruction}"))+"\n"+r.Limitation;
}
