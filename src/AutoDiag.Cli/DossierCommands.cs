using AutoDiag.Core;
using System.Text;

namespace AutoDiag.Cli;
internal static class DossierCommands
{
    public static object Run(string[] args)
    {
        object Save(string path,DossierInput input)
        {
            _=DiagnosticDossier.Review(input);
            var json=ReportJson.Serialize(input);
            if(Encoding.UTF8.GetByteCount(json)>DiagnosticDossier.MaxBytes)throw new InvalidDataException("Akte zu groß.");
            // No in-place overwrite: an older case file remains available.
            using var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write);using var writer=new StreamWriter(stream,new UTF8Encoding(false));writer.Write(json);
            return new {source=input.Source,path,privacy="private-review-before-sharing"};
        }
        if(args.Length<2||args[1]=="help")return new {commands=new[]{"demo","review FILE","diff BEFORE AFTER","cruise CSV GEARBOX NEW_FILE","telemetry TOPIC FILE CONTEXT NEW_FILE","attach-faults CASE FAULTS NEW_FILE","attach-events CASE PACKAGE NEW_FILE","merge-digital CASE DIGITAL NEW_FILE","note CASE REVISION STEP_ID DISPOSITION TEXT NEW_FILE","html CASE NEW_HTML"},mode="offline-only"};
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
            case "merge-digital" when args.Length==5:return Save(args[4],DiagnosticDossier.MergeDigital(DiagnosticDossier.Load(args[2]),DigitalSignals.Load(args[3])));
            case "note" when args.Length==8:return Save(args[7],DiagnosticDossier.Annotate(DiagnosticDossier.Load(args[2]),args[3],args[4],args[5],args[6]));
            case "html" when args.Length==4:
                var report=DiagnosticDossier.Review(DiagnosticDossier.Load(args[2]));
                using(var stream=new FileStream(args[3],FileMode.CreateNew,FileAccess.Write))using(var writer=new StreamWriter(stream,new UTF8Encoding(false)))writer.Write(WorkshopHtml.Render("AutoDiag · Diagnoseakte",report.Source,DiagnosticDossier.Summary(report)));
                return new {source=report.Source,path=args[3],privacy="private-review-before-sharing"};
            default:throw new ArgumentException("dossier help | demo | review FILE | diff BEFORE AFTER | cruise CSV GEARBOX NEW_FILE | telemetry TOPIC FILE CONTEXT NEW_FILE | attach-faults CASE FAULTS NEW_FILE | attach-events CASE PACKAGE NEW_FILE | merge-digital CASE DIGITAL NEW_FILE | note CASE REVISION STEP_ID reviewed|blocked|deferred TEXT NEW_FILE | html CASE NEW_HTML");
        }
    }
}
