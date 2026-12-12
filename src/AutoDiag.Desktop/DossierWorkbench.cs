using AutoDiag.Core;
using System.Windows.Input;

namespace AutoDiag.Desktop;

public sealed partial class MainViewModel
{
    private DossierInput? _dossier;
    private DossierReview? _dossierReview;
    private HypothesisReview? _hypotheses;
    private InvestigationReview? _investigation;
    private WorkflowPackage? _workflowPackage;
    private WorkflowReview? _workflowReview;
    public string WorkflowSummary=>_workflowReview is {} w?DeclarativeWorkflow.Summary(w):"Keine passende Workflow-Regel geladen. Für Tempomatakten steht das mitgelieferte Regelwerk bereit.";
    public void ImportWorkflow(WorkflowPackage package)
    {
        var review=DeclarativeWorkflow.FromCase(package,_dossierReview??throw new InvalidOperationException("Zuerst Akte beginnen."));
        _workflowPackage=package;_workflowReview=review;Notify(nameof(WorkflowSummary));
    }
    public void ResetWorkflow()
    {
        _workflowPackage=null;_workflowReview=_dossierReview is {Topic:"cruise"} review?DeclarativeWorkflow.FromCase(DeclarativeWorkflow.CruiseDefault(),review):null;Notify(nameof(WorkflowSummary));
    }
    public IReadOnlyList<InvestigationItem> InvestigationPending=>_investigation?.Pending??[];
    public string InvestigationSummary=>_investigation is {} plan?$"{plan.Pending.Count} offen · {plan.Documented.Count} dokumentiert / blockiert / zurückgestellt · Quelle: {plan.PrimarySource} · Revision {plan.EvidenceRevision[..12]}":"Keine Akte ausgewertet.";
    public ICommand InvestigationSelectCommand{get;private set;}=null!;
    public ICommand DossierWorkspaceCommand{get;private set;}=null!;
    private bool _showOpenHypotheses;
    public bool ShowOpenHypotheses{get=>_showOpenHypotheses;set{if(_showOpenHypotheses==value)return;_showOpenHypotheses=value;Notify();Notify(nameof(DossierHypotheses));}}
    public string DossierHypotheses=>_hypotheses is {} h?HypothesisWorkbench.Summary(h,ShowOpenHypotheses):"Keine Akte ausgewertet.";
    private string _dossierStatus="Neue Akte beginnen oder gespeicherte Akte öffnen.";
    public string DossierStatus{get=>_dossierStatus;private set{_dossierStatus=value;Notify();}}
    public string DossierSummary=>_dossierReview is {} r?DiagnosticDossier.Summary(r):"Keine Akte ausgewertet.";
    public string DossierNext=>_dossierReview?.NextUnreviewed is {} s?s.Reason+"\n→ "+s.Action:"–";
    public string DossierProgress=>_dossierReview is {} r?$"{r.Steps.Count(s=>s.ReviewState!="unreviewed")} / {r.Steps.Count} dokumentiert · {r.StaleNotes} ältere Notizen":"–";
    private string _dossierDiff="Kein Vergleich ausgewählt.";
    public string DossierDiff{get=>_dossierDiff;private set{_dossierDiff=value;Notify();}}
    public void CompareDossier(DossierInput before){DossierDiff="Keine gültige Auswertung.";DossierDiff=DossierComparison.Summary(DossierComparison.Compare(before,ExportDossier()));}
    public bool DossierReady=>_dossier is not null;
    public IReadOnlyList<DossierStep> DossierSteps=>_dossierReview?.Steps??[];
    private DossierStep? _dossierSelected;
    public DossierStep? DossierSelected{get=>_dossierSelected;set{_dossierSelected=value;DossierNoteText=value?.Note?.Text??"";DossierDisposition=value?.Note?.Disposition??"reviewed";Notify();}}
    private string _dossierNoteText="";
    public string DossierNoteText{get=>_dossierNoteText;set{_dossierNoteText=value;Notify();}}
    public string[] DossierDispositions{get;}=["reviewed","blocked","deferred"];
    private string _dossierDisposition="reviewed";
    public string DossierDisposition{get=>_dossierDisposition;set{_dossierDisposition=value;Notify();}}
    public ICommand DossierDemoCommand{get;private set;}=null!;
    public ICommand DossierCruiseCommand{get;private set;}=null!;
    public ICommand DossierTelemetryCommand{get;private set;}=null!;
    public ICommand DossierFaultCommand{get;private set;}=null!;
    public ICommand DossierRefreshSignalsCommand{get;private set;}=null!;
    public ICommand DossierAnnotateCommand{get;private set;}=null!;
    public ICommand DossierDigitalCommand{get;private set;}=null!;
    private void InitializeDossier()
    {
        void Try(Func<DossierInput> action){try{ImportDossier(action());}catch(Exception ex){DossierStatus="Keine Änderung an der Akte: "+ex.Message;}}
        InvestigationSelectCommand=new ActionCommand(_=>{if(_investigation?.Next is {} item)DossierSelected=item.Step;});
        DossierWorkspaceCommand=new ActionCommand(_=>Try(()=>DiagnosticDossier.NewTelemetry(AgentTopic,_measurementSnapshot??throw new InvalidOperationException("Keine Messwert-Workbench geladen."),AgentContext)));
        DossierDemoCommand=new ActionCommand(_=>Try(DiagnosticDossier.Demo));
        DossierCruiseCommand=new ActionCommand(_=>Try(()=>DiagnosticDossier.NewCruise(SignalText,AgentGearbox)));
        DossierTelemetryCommand=new ActionCommand(_=>Try(()=>DiagnosticDossier.NewTelemetry(AgentTopic,_recording??throw new InvalidOperationException("Keine Messwerte geladen."),AgentContext)));
        DossierFaultCommand=new ActionCommand(_=>Try(()=>ExportDossier() with{Faults=FaultCases.Parse(FaultCaseJson)}));
        DossierRefreshSignalsCommand=new ActionCommand(_=>Try(()=>{
            var current=ExportDossier();if(current.Topic!="cruise"||current.Source!="manual-unverified")throw new InvalidOperationException("Nur manuelle Tempomatakte aktualisierbar.");
            return current with{Signals=SignalText,Context=AgentGearbox,DigitalCaptures=null};}));
        DossierDigitalCommand=new ActionCommand(_=>Try(()=>DiagnosticDossier.MergeDigital(ExportDossier(),_digitalCapture)));
        DossierAnnotateCommand=new ActionCommand(_=>Try(()=>{
            var selected=DossierSelected??throw new InvalidOperationException("Prüfschritt auswählen.");
            return DiagnosticDossier.Annotate(ExportDossier(),_dossierReview!.EvidenceRevision,selected.Id,DossierDisposition,DossierNoteText); }));
    }
    public void ImportDossier(DossierInput input)
    {
        var (review,hypotheses)=HypothesisWorkbench.EvaluateCase(input); // commit only after successful validation
        var investigation=InvestigationPlan.FromCase(review,hypotheses);
        var custom=_workflowPackage?.Topic==review.Topic?_workflowPackage:null;
        var package=custom??(review.Topic=="cruise"?DeclarativeWorkflow.CruiseDefault():null);
        var workflow=package is null?null:DeclarativeWorkflow.FromCase(package,review);
        _workflowPackage=custom;_workflowReview=workflow;
        _dossier=input;_dossierReview=review;_hypotheses=hypotheses;_investigation=investigation;DossierDiff="Akte geändert oder neu geöffnet; Vergleich erneut auswählen.";
        foreach(var name in new[]{nameof(DossierSummary),nameof(DossierNext),nameof(DossierProgress),nameof(DossierReady),nameof(DossierSteps),nameof(DossierHypotheses),nameof(InvestigationPending),nameof(InvestigationSummary),nameof(WorkflowSummary)})Notify(name);
        DossierSelected=review.NextUnreviewed??review.Recommended;
        DossierStatus="Private Offline-Akte · "+review.Source+" · nicht automatisch gespeichert.";
    }
    public DossierInput ExportDossier()=>_dossier??throw new InvalidOperationException("Zuerst Akte beginnen.");
    public string DossierHtml()=>WorkshopHtml.Render("AutoDiag · Diagnoseakte",ExportDossier().Source,DossierSummary);
    public void DossierFileStatus(string value)=>DossierStatus=value;
}
