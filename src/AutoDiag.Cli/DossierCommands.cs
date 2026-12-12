using AutoDiag.Core;

namespace AutoDiag.Cli;
internal static class DossierCommands
{
    public static object Run(string[] args)
    {
        object Save(string path,DossierInput input)
        {
            DiagnosticDossier.SaveNew(path,input);
            return new {source=input.Source,path,privacy="private-review-before-sharing"};
        }
        if(args.Length<2||args[1]=="help")return new {commands=new[]{"demo","review FILE","diff BEFORE AFTER","cruise CSV GEARBOX NEW_FILE","telemetry TOPIC FILE CONTEXT NEW_FILE","attach-faults CASE FAULTS NEW_FILE","attach-events CASE PACKAGE NEW_FILE","attach-workflow CASE PACKAGE NEW_FILE","remove-workflow CASE NEW_FILE","remove-reference CASE NEW_FILE","archive-signals CASE EARLIER LABEL NEW_FILE","signal-archive CASE","merge-digital CASE DIGITAL NEW_FILE","note CASE REVISION STEP_ID DISPOSITION TEXT NEW_FILE","html CASE NEW_HTML"},mode="offline-only"};
        switch(args[1])
        {
            case "demo" when args.Length==2:return DiagnosticDossier.Demo();
            case "diff" when args.Length==4:return DossierComparison.Compare(DiagnosticDossier.Load(args[2]),DiagnosticDossier.Load(args[3]));
            case "review" when args.Length==3:return DiagnosticDossier.Review(DiagnosticDossier.Load(args[2]));
            case "cruise" when args.Length==5:
                using(var stream=File.OpenRead(args[2])){if(stream.Length>64000)throw new InvalidDataException("Signalmatrix zu groß.");using var reader=new StreamReader(stream);var buffer=new char[16001];int n=reader.ReadBlock(buffer,0,buffer.Length);if(n>16000)throw new InvalidDataException("Signalmatrix zu groß.");return Save(args[4],DiagnosticDossier.NewCruise(new string(buffer,0,n),args[3]));}
            case "telemetry" when args.Length==6:return Save(args[5],DiagnosticDossier.NewTelemetry(args[2],Telemetry.Load(args[3]),args[4]));
            case "attach-faults" when args.Length==5:return Save(args[4],DiagnosticDossier.Load(args[2]) with{Faults=FaultCases.Load(args[3])});
            case "attach-events" when args.Length==5:return Save(args[4],DiagnosticDossier.Load(args[2]) with{EventPackage=OfflineDiagnosticPackages.Load(args[3])});
            case "attach-workflow" when args.Length==5:return Save(args[4],DiagnosticDossier.Load(args[2]) with{Workflow=DeclarativeWorkflow.Load(args[3])});
            case "remove-workflow" when args.Length==4:return Save(args[3],DiagnosticDossier.Load(args[2]) with{Workflow=null});
            case "remove-reference" when args.Length==4:return Save(args[3],DiagnosticDossier.Load(args[2]) with{ReferenceSnapshot=null});
            case "archive-signals" when args.Length==6:return Save(args[5],SignalObservationArchive.Attach(DiagnosticDossier.Load(args[2]),DiagnosticDossier.Load(args[3]),args[4]));
            case "signal-archive" when args.Length==3:return DiagnosticDossier.Review(DiagnosticDossier.Load(args[2])).SignalArchive??throw new InvalidDataException("Kein Signalarchiv vorhanden.");
            case "merge-digital" when args.Length==5:return Save(args[4],DiagnosticDossier.MergeDigital(DiagnosticDossier.Load(args[2]),DigitalSignals.Load(args[3])));
            case "note" when args.Length==8:return Save(args[7],DiagnosticDossier.Annotate(DiagnosticDossier.Load(args[2]),args[3],args[4],args[5],args[6]));
            case "html" when args.Length==4:
                var caseForHtml=DiagnosticDossier.Load(args[2]);
                DiagnosticDossier.SaveNewText(args[3],MeasurementAcquisitionPlan.CaseHtml(caseForHtml));
                return new {source=caseForHtml.Source,path=args[3],privacy="private-review-before-sharing"};
            default:throw new ArgumentException("dossier help | demo | review FILE | diff BEFORE AFTER | cruise CSV GEARBOX NEW_FILE | telemetry TOPIC FILE CONTEXT NEW_FILE | attach-faults CASE FAULTS NEW_FILE | attach-events CASE PACKAGE NEW_FILE | attach-workflow CASE PACKAGE NEW_FILE | remove-workflow CASE NEW_FILE | remove-reference CASE NEW_FILE | archive-signals CASE EARLIER LABEL NEW_FILE | signal-archive CASE | merge-digital CASE DIGITAL NEW_FILE | note CASE REVISION STEP_ID reviewed|blocked|deferred TEXT NEW_FILE | html CASE NEW_HTML");
        }
    }
}
