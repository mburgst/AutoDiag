using System.Windows.Input;
using AutoDiag.J2534;

namespace AutoDiag.Desktop;

public sealed partial class MainViewModel
{
    private string _probeResultPath="",_probeJournalPath="";
    private string _probeEvidenceText="Noch kein gespeicherter Adapterbefund ausgewertet.";
    private string _probeResponseFileStatus="";
    private int _probeEvidenceRevision;

    public ProbeResult? LastProbeResponse{get;private set;}
    public bool ProbeCanSaveResponse=>LastProbeResponse is not null;
    public string ProbeResponseFileStatus{get=>_probeResponseFileStatus;private set{_probeResponseFileStatus=value;Notify();}}
    public string ProbeEvidenceText{get=>_probeEvidenceText;private set{_probeEvidenceText=value;Notify();}}
    public string ProbeResultPath
    {
        get=>_probeResultPath;
        set{if(_probeResultPath==value)return;_probeResultPath=value;Notify();InvalidateProbeEvidence();}
    }
    public string ProbeJournalPath
    {
        get=>_probeJournalPath;
        set{if(_probeJournalPath==value)return;_probeJournalPath=value;Notify();InvalidateProbeEvidence();}
    }
    public bool ProbeCanReviewEvidence=>!string.IsNullOrWhiteSpace(ProbeResultPath)||!string.IsNullOrWhiteSpace(ProbeJournalPath);
    public ICommand ReviewProbeEvidenceCommand{get;private set;}=null!;

    private void InvalidateProbeEvidence()
    {
        _probeEvidenceRevision++;
        ProbeEvidenceText="Auswahl geändert. Befund auswerten.";
        Notify(nameof(ProbeCanReviewEvidence));
    }

    private void InitializeProbeEvidence()
    {
        ReviewProbeEvidenceCommand=new ActionCommand(async _=>
        {
            if(!ProbeCanReviewEvidence)return;
            string? result=string.IsNullOrWhiteSpace(ProbeResultPath)?null:ProbeResultPath;
            string? journal=string.IsNullOrWhiteSpace(ProbeJournalPath)?null:ProbeJournalPath;
            int revision=++_probeEvidenceRevision;
            ProbeEvidenceText="Dateien werden ausgewertet …";
            try
            {
                var report=await Task.Run(()=>ProbeEvidenceReview.Load(result,journal));
                if(revision==_probeEvidenceRevision)ProbeEvidenceText=ProbeEvidenceReview.Summary(report);
            }
            catch(Exception ex)
            {
                if(revision==_probeEvidenceRevision)ProbeEvidenceText="Auswertung fehlgeschlagen: "+ex.Message;
            }
        });
    }

    private void SetProbeResponse(ProbeResult? response)
    {
        LastProbeResponse=response;
        ProbeResponseFileStatus="";
        Notify(nameof(ProbeCanSaveResponse));
    }

    public void SetProbeResponseFileStatus(string value)=>ProbeResponseFileStatus=value;
}
