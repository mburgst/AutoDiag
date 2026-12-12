using AutoDiag.Core;
namespace AutoDiag.Desktop;

public sealed partial class MainViewModel
{
    private OfflineDiagnosticPackage? _eventPackage;
    private OfflineEventReview? _eventReview;
    private string _eventStatus="Zuerst ein lokales Diagnosepaket und eine Messwertaufzeichnung laden.";
    public string EventPackageInfo=>_eventPackage is not {} p?"Kein Paket geladen":$"{p.Title} · {p.Id} v{p.Version} · {p.Rules.Count} Regeln · Lizenzangabe {p.License} · Autor: {p.Author}\nHerkunft: {p.Provenance}";
    public string EventStatus=>_eventStatus;
    public IReadOnlyList<string> EventRows=>_eventReview is not {} r?[]:r.Rules.Select(x=>$"{x.Title}: {x.EventCount} Ereignisse · {x.MatchingFrames} passende / {x.EligibleFrames} untersuchte Rahmen · {x.UnknownFrames} unbekannt · {x.OmittedEvents} nicht einzeln angezeigt\n{x.Rationale}\nNächste Prüfung: {x.NextCheck}").Concat(r.Events.Select(e=>$"{e.RuleId} · #{e.FirstFrame}–{e.LastFrame} · {e.ObservedSpanSeconds:F2} s zwischen {e.MatchingFrames} Stichproben")).ToArray();
    public void EventFileStatus(string message){_eventStatus=message;Notify(nameof(EventStatus));}
    public void SetEventPackage(OfflineDiagnosticPackage package)
    {
        OfflineDiagnosticPackages.Validate(package);_eventPackage=package;Notify(nameof(EventPackageInfo));InvalidateEventReview();
    }
    private void InvalidateEventReview()
    {
        _eventReview=null;Notify(nameof(EventRows));EventFileStatus("Auswertung offen; Paket und vollständige Aufnahme prüfen.");
    }
    public void AnalyzeMeasurementEvents()
    {
        InvalidateEventReview();
        try
        {
            var package=_eventPackage??throw new InvalidOperationException("Kein Diagnosepaket geladen.");
            var recording=_measurementSnapshot??throw new InvalidOperationException("Keine Messwertaufzeichnung geladen.");
            _eventReview=OfflineDiagnosticPackages.Review(package,recording);Notify(nameof(EventRows));
            EventFileStatus($"{_eventReview.Source} · gesamte Aufzeichnung ({_eventReview.TotalFrames} Rahmen) · {_eventReview.Rules.Sum(r=>r.EventCount)} Ereignisse. Paket-SHA256 (normalisiert): {_eventReview.PackageSha256}\n{_eventReview.Limitation}");
        }
        catch(Exception ex){EventFileStatus(ex.Message);}
    }
    public OfflineEventReview ExportEventReview()=>_eventReview??throw new InvalidOperationException("Keine aktuelle Ereignisauswertung.");
    public void AddMeasurementEventMarkers()
    {
        if(_eventReview is not {} review){EventFileStatus("Zuerst aktuelle Ereignisauswertung erstellen.");return;}
        int added=0,skipped=0;
        foreach(var e in review.Events.OrderBy(x=>x.FirstFrame))
        {
            var label="Heuristik "+review.PackageSha256[..12]+": "+e.RuleId;
            if(_measurementMarkers.Any(x=>x.Frame==e.FirstFrame&&x.Label==label))continue;
            if(_measurementMarkers.Count>=MeasurementWorkbench.MaxMarkers){skipped++;continue;}
            _measurementMarkers.Add(new(e.FirstFrame,label));added++;
        }
        RefreshMeasurement();EventFileStatus($"{added} Ereignisstart-Markierungen ergänzt; {skipped} wegen Markierungslimit ausgelassen. In der Auswertung nicht einzeln gespeicherte Ereignisse werden nicht markiert. Bestehende Markierungen bleiben erhalten.");
    }
}
