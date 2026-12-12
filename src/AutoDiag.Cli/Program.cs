using AutoDiag.Core;
using AutoDiag.J2534;
using System.Runtime.InteropServices;
int Run(string[] args)
{
    if(args.Length==0 || args[0] is "help" or "--help") {Console.WriteLine("AutoDiag 0.1 | status | drivers | probe <driver-id> --confirm | scan --demo | faults --demo [--scenario NAME] | cruise --demo [--scenario NAME] [--step ID] [--out FILE] | report FILE\nScenarios: healthy, resumeFault, brakeStuck, noData. JSON output; errors on stderr. No ECU write or live ECU support.");return 0;}
    void Print(object value)=>Console.WriteLine(ReportJson.Serialize(value));
    string? Option(string name) {var i=Array.IndexOf(args,name);return i<0?null:i+1<args.Length&&!args[i+1].StartsWith("--")?args[i+1]:throw new ArgumentException("Wert fehlt: "+name);}
    void RequireDemo(){if(!args.Contains("--demo")) throw new ArgumentException("Echte ECU-Diagnose ist nicht implementiert. --demo explizit angeben.");}
    Scenario GetScenario(){var raw=Option("--scenario")??"healthy";return Enum.TryParse<Scenario>(raw,true,out var s)&&Enum.IsDefined(s)&&!char.IsDigit(raw[0])?s:throw new ArgumentException("Unbekanntes Szenario.");}
    switch(args[0]) {
        case "status": Print(new {version="0.1.0",os=RuntimeInformation.OSDescription,architecture=RuntimeInformation.ProcessArchitecture.ToString(),liveEcu=false,hardwareProbe=true,mode="read-only-development"});break;
        case "drivers": Print(new {source="windows-registry",supported=OperatingSystem.IsWindows(),drivers=Drivers.Discover()});break;
        case "probe": if(args.Length!=3||args[2]!="--confirm") throw new ArgumentException("probe <driver-id> --confirm erforderlich.");Print(Drivers.Probe(args[1]));break;
        case "scan": RequireDemo();Print(new {source=Demo.Source,vehicle=Demo.Vehicle,modules=Demo.Modules});break;
        case "faults": RequireDemo();Print(new {source=Demo.Source,scenario=GetScenario(),faults=Demo.Faults(GetScenario())});break;
        case "cruise": RequireDemo();var session=new CruiseSession(GetScenario());var step=Option("--step");if(step is not null) session.Capture(step);else foreach(var s in CruiseSession.Steps) session.Capture(s.Id);var report=session.Report();var path=Option("--out");if(path is not null) ReportJson.Save(report,path);Print(report);break;
        case "report": if(args.Length!=2) throw new ArgumentException("report FILE");Print(ReportJson.Load(args[1]));break;
        default: throw new ArgumentException("Unbekannter Befehl: "+args[0]);
    }
    return 0;
}
try {return Run(args);}catch(Exception ex){Console.Error.WriteLine(ReportJson.Serialize(new {error=ex.Message,type=ex.GetType().Name}));return 1;}
