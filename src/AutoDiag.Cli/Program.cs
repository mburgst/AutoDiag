using AutoDiag.Core;
using AutoDiag.J2534;
using System.Runtime.InteropServices;
using System.Reflection;
int Run(string[] args)
{
    if(args.Length==0 || args[0] is "help" or "--help") {Console.WriteLine("AutoDiag 0.2 | status | drivers | probe <driver-id> --confirm | scan --demo | faults --demo [--scenario NAME] | cruise --demo [--scenario NAME] [--step ID] [--out FILE] | report FILE | assess FILE | telemetry --demo [--seconds N] [--cold] [--out FILE] | replay FILE [--csv FILE] | obd-snapshot <driver-id> --confirm-stationary [--out FILE]\nScenarios: healthy, resumeFault, brakeStuck, noData. JSON output; errors on stderr. No ECU configuration writes. Experimental standard OBD snapshot only.");return 0;}
    void Print(object value)=>Console.WriteLine(ReportJson.Serialize(value));
    string? Option(string name) {var i=Array.IndexOf(args,name);return i<0?null:i+1<args.Length&&!args[i+1].StartsWith("--")?args[i+1]:throw new ArgumentException("Wert fehlt: "+name);}
    void RequireDemo(){if(!args.Contains("--demo")) throw new ArgumentException("Dieser Befehl unterstützt nur Simulation. --demo explizit angeben.");}
    Scenario GetScenario(){var raw=Option("--scenario")??"healthy";return Enum.TryParse<Scenario>(raw,true,out var s)&&Enum.IsDefined(s)&&!char.IsDigit(raw[0])?s:throw new ArgumentException("Unbekanntes Szenario.");}
    void Worker(string operation,string id,string? output=null){
        var exe=Environment.ProcessPath??throw new InvalidOperationException("Prozesspfad fehlt.");var workerArgs=new List<string>();
        if(Path.GetFileNameWithoutExtension(exe).Equals("dotnet",StringComparison.OrdinalIgnoreCase))workerArgs.Add(Assembly.GetEntryAssembly()!.Location);
        workerArgs.AddRange([operation,id,"--internal-worker"]);
        var result=ProbeWorker.RunAsync(exe,workerArgs,TimeSpan.FromSeconds(25)).GetAwaiter().GetResult();
        if(result.ExitCode!=0)throw new InvalidOperationException(result.Error.Trim());
        if(output is not null){var r=System.Text.Json.JsonSerializer.Deserialize<TelemetryRecording>(result.Output,ReportJson.Options)??throw new InvalidDataException("Leere Worker-Ausgabe.");Telemetry.Save(r,output);}
        Console.WriteLine(result.Output.Trim());
    }
    switch(args[0]) {
        case "status": Print(new {version="0.2.0",os=RuntimeInformation.OSDescription,architecture=RuntimeInformation.ProcessArchitecture.ToString(),liveEcu="experimental-mode01-only",hardwareProbe=true,mode="read-only-development"});break;
        case "drivers": Print(new {source="windows-registry",supported=OperatingSystem.IsWindows(),drivers=Drivers.Discover()});break;
        case "probe": if(args.Length!=3||args[2]!="--confirm") throw new ArgumentException("probe <driver-id> --confirm erforderlich.");Worker("_probe-worker",args[1]);break;
        case "_probe-worker": if(args.Length!=3||args[2]!="--internal-worker")throw new ArgumentException("Interner Worker; öffentliche Befehle verwenden.");Print(Drivers.Probe(args[1]));break;
        case "_obd-worker": if(args.Length!=3||args[2]!="--internal-worker")throw new ArgumentException("Interner Worker; öffentliche Befehle verwenden.");Print(StandardObd.ReadSnapshot(args[1]));break;
        case "obd-snapshot": if(args.Length<3||args[2]!="--confirm-stationary")throw new ArgumentException("obd-snapshot <driver-id> --confirm-stationary [--out FILE] erforderlich. Nur nach erfolgreicher Probe, Motor aus, Fahrzeug steht.");Worker("_obd-worker",args[1],Option("--out"));break;
        case "scan": RequireDemo();Print(new {source=Demo.Source,vehicle=Demo.Vehicle,modules=Demo.Modules});break;
        case "faults": RequireDemo();Print(new {source=Demo.Source,scenario=GetScenario(),faults=Demo.Faults(GetScenario())});break;
        case "cruise": RequireDemo();var session=new CruiseSession(GetScenario());var step=Option("--step");if(step is not null) session.Capture(step);else foreach(var s in CruiseSession.Steps) session.Capture(s.Id);var report=session.Report();var path=Option("--out");if(path is not null) ReportJson.Save(report,path);Print(report);break;
        case "telemetry": RequireDemo();var recording=Telemetry.MakeDemo(int.Parse(Option("--seconds")??"120"),args.Contains("--cold"));var outPath=Option("--out");if(outPath is not null)Telemetry.Save(recording,outPath);Print(recording);break;
        case "replay": if(args.Length<2)throw new ArgumentException("replay FILE [--csv FILE]");var replay=Telemetry.Load(args[1]);var csv=Option("--csv");if(csv is not null)Telemetry.Csv(replay,csv);Print(replay);break;
        case "assess": if(args.Length!=2)throw new ArgumentException("assess FILE");Print(CruiseAnalysis.Evaluate(ReportJson.Load(args[1])));break;
        case "report": if(args.Length!=2) throw new ArgumentException("report FILE");Print(ReportJson.Load(args[1]));break;
        default: throw new ArgumentException("Unbekannter Befehl: "+args[0]);
    }
    return 0;
}
try {return Run(args);}catch(Exception ex){Console.Error.WriteLine(ReportJson.Serialize(new {error=ex.Message,type=ex.GetType().Name}));return 1;}
