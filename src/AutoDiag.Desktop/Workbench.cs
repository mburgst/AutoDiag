using System.Globalization;
using System.Windows.Input;
using System.Text.Json;
using Avalonia.Threading;
using AutoDiag.Core;
using AutoDiag.J2534;
namespace AutoDiag.Desktop;
public sealed partial class MainViewModel
{
    private readonly DispatcherTimer _timer=new(){Interval=TimeSpan.FromSeconds(1)};
    private TelemetryRecording? _recording;
    private int _replayIndex;
    private bool _replaying;
    private readonly System.Diagnostics.Stopwatch _replayClock=new();
    private string _telemetryStatus="Keine Aufzeichnung geladen.";
    public string TelemetryStatus{get=>_telemetryStatus;private set{_telemetryStatus=value;Notify();}}
    public string TelemetrySource=>_recording?.Source switch{"simulation"=>"SIMULATION · synthetische Messwerte","obd-mode01-experimental"=>"EXPERIMENTELL · OBD-Standardwerte · Herkunft nicht unabhängig geprüft",ExternalMeasurements.Source=>"EXTERN · CSV · Herkunft nicht unabhängig geprüft",_=>"Keine Daten"};
    private IReadOnlyList<TelemetryFrame> _visibleFrames=[];
    public IReadOnlyList<TelemetryFrame> VisibleFrames=>_visibleFrames;
    public IReadOnlyList<Measurement> LatestValues=>VisibleFrames.LastOrDefault()?.Values??[];
    public IReadOnlyList<ObdMode01.Pid> Metrics=>ObdMode01.Pids;
    private int _metricIndex=1;public int MetricIndex{get=>_metricIndex;set{if(value<0||value>=Metrics.Count)return;_metricIndex=value;Notify();Notify(nameof(MetricKey));Notify(nameof(MetricSummary));RefreshComparison();}}
    public string MetricKey=>Metrics[MetricIndex].Key;
    public string MetricSummary{get{var s=TelemetryComparison.Describe(VisibleFrames,MetricKey);return s.Available==0?"Keine Messwerte":$"Min {s.Minimum:F1} · Max {s.Maximum:F1} · Letzt {s.Last:F1} {s.Unit}";}}
    public string FrameCount=>$"{VisibleFrames.Count} / {_recording?.Frames.Count??0} Messrahmen";
    private bool _activeCold;
    private readonly System.Diagnostics.Stopwatch _captureClock=new();
    private DateTimeOffset _captureStart;
    private SamplingSchedule? _captureSchedule;
    public IReadOnlyList<int> DemoIntervals=>SamplingSchedule.IntervalsMs;
    private int _demoInterval=1000;
    public int DemoInterval{get=>_demoInterval;set{if(!DemoIntervals.Contains(value)||_demoInterval==value)return;_demoInterval=value;Notify();}}
    public string SamplingInfo=>_recording?.Source=="simulation"&&_recording.Frames[0].CapturedAt==_captureStart&&_captureSchedule is {} s ? $"Demo-Zielintervall {s.IntervalMs} ms · {s.SkippedSlots} ausgelassene Zeitfenster (kein Nachholen)" : "Abtastrate gilt nur für die nächste Demo-Aufnahme.";

    private bool _cold;public bool ColdDemo{get=>_cold;set{_cold=value;Notify();}}
    private string _telemetryPath=DesktopFiles.DefaultPath("AutoDiag-telemetry.json");public string TelemetryPath{get=>_telemetryPath;set{_telemetryPath=value;Notify();}}
    public ICommand LiveStartCommand{get;private set;}=null!;public ICommand LiveStopCommand{get;private set;}=null!;public ICommand LiveSaveCommand{get;private set;}=null!;public ICommand LiveLoadCommand{get;private set;}=null!;public ICommand LiveReplayCommand{get;private set;}=null!;public ICommand LiveCsvCommand{get;private set;}=null!;
    public string AssessmentText=>string.Join("\n\n",CruiseAnalysis.Evaluate(_session.Report()).Hypotheses.Select(x=>$"{x.Category}\nBeobachtung: {x.Evidence}\nNächster Schritt: {x.NextCheck}"));
    private Driver? _selectedDriver;public Driver? SelectedDriver{get=>_selectedDriver;set{if(HardwareBusy||_selectedDriver==value)return;_selectedDriver=value;ConfirmHardware=false;SetProbeResponse(null);InvalidateHardware();PreflightText="Treiber oder Worker geändert; erneut prüfen.";ProbeStatus="Keine aktuelle Hardwareprobe.";EcuStatus="Keine aktuelle ECU-Abfrage.";Notify();Notify(nameof(WorkerPath));Notify(nameof(HardwareChecklist));}}
    private string _workerRoot=FindWorkerRoot(AppContext.BaseDirectory);public string WorkerRoot{get=>_workerRoot;set{if(HardwareBusy||_workerRoot==value)return;_workerRoot=value;ConfirmHardware=false;SetProbeResponse(null);InvalidateHardware();PreflightText="Treiber oder Worker geändert; erneut prüfen.";ProbeStatus="Keine aktuelle Hardwareprobe.";EcuStatus="Keine aktuelle ECU-Abfrage.";Notify();Notify(nameof(WorkerPath));Notify(nameof(HardwareChecklist));}}
    public string WorkerPath=>Path.Combine(WorkerRoot,"probe-"+(SelectedDriver?.Architecture??"x86"),"AutoDiag.Cli.exe");
    private static string FindWorkerRoot(string appDirectory)
    {
        var bundled=Path.Combine(appDirectory,"artifacts");
        if(new[]{"x86","x64","arm64"}.Any(arch=>File.Exists(Path.Combine(bundled,"probe-"+arch,"AutoDiag.Cli.exe"))))return bundled;
        for(DirectoryInfo? directory=new(appDirectory);directory is not null;directory=directory.Parent)
            if(File.Exists(Path.Combine(directory.FullName,"AutoDiag.slnx")))return Path.Combine(directory.FullName,"artifacts");
        return bundled;
    }
    private bool _confirmHardware;public bool ConfirmHardware{get=>_confirmHardware;set{_confirmHardware=value;Notify();}}
    private bool _hardwareBusy;public bool HardwareBusy{get=>_hardwareBusy;private set{if(_hardwareBusy==value)return;_hardwareBusy=value;Notify();Notify(nameof(HardwareIdle));Notify(nameof(HardwareChecklist));Notify(nameof(CanCancelHardware));}}
    public bool HardwareIdle=>!HardwareBusy&&!HardwareLocked;
    private string _probeStatus="Noch keine Hardwareprobe ausgeführt.";public string ProbeStatus{get=>_probeStatus;private set{_probeStatus=value;Notify();}}
    public ICommand ProbeCommand{get;private set;}=null!;
    private void InitializeWorkbench(){
        _timer.Tick+=(_,_)=>TickTelemetry();
        LiveStartCommand=new ActionCommand(_=>{_timer.Stop();_replaying=false;_activeCold=ColdDemo;_captureStart=DateTimeOffset.UtcNow;_captureSchedule=new SamplingSchedule(DemoInterval);_recording=Telemetry.MakeDemo(1,_activeCold) with {Frames=[Telemetry.DemoFrame(0,_activeCold) with {CapturedAt=_captureStart}]};_timer.Interval=TimeSpan.FromMilliseconds(DemoInterval);_captureClock.Restart();TelemetryStatus="Demo-Aufzeichnung läuft; keine ECU-Abfragen.";Notify(nameof(SamplingInfo));UpdateTelemetry();_timer.Start();});
        LiveStopCommand=new ActionCommand(_=>{_timer.Stop();_captureClock.Stop();TelemetryStatus="Aufzeichnung / Replay angehalten.";});
        LiveSaveCommand=new ActionCommand(_=>FileAction(()=>{if(_recording is null)throw new InvalidOperationException("Keine Daten.");Telemetry.Save(_recording,DesktopFiles.PrepareExport(TelemetryPath));return "JSON gespeichert: "+TelemetryPath;}));
        LiveLoadCommand=new ActionCommand(_=>FileAction(()=>{_timer.Stop();var loaded=Telemetry.Load(TelemetryPath);_recording=loaded;_replaying=false;UpdateTelemetry();return "Import geladen; Quelle siehe Kennzeichnung.";}));
        LiveCsvCommand=new ActionCommand(_=>FileAction(()=>{if(_recording is null)throw new InvalidOperationException("Keine Daten.");var csv=Path.ChangeExtension(TelemetryPath,".csv");Telemetry.Csv(_recording,DesktopFiles.PrepareExport(csv));return "CSV gespeichert: "+csv;}));
        LiveReplayCommand=new ActionCommand(_=>{if(_recording is null)return;_timer.Stop();_captureClock.Stop();_timer.Interval=TimeSpan.FromSeconds(1);_replaying=true;_replayIndex=1;UpdateTelemetry();TelemetryStatus="Replay · Originalzeit (Anzeige aktualisiert mit 1 Hz).";_replayClock.Restart();_timer.Start();});
        ProbeCommand=new ActionCommand(async _=>await RunProbe());
    }
    private void TickTelemetry(){
        if(_recording is null){_timer.Stop();return;}
        if(_replaying){var elapsed=_replayClock.Elapsed;var first=_recording.Frames[0].CapturedAt;while(_replayIndex<_recording.Frames.Count&&_recording.Frames[_replayIndex].CapturedAt-first<=elapsed)_replayIndex++;if(_replayIndex>=_recording.Frames.Count){_timer.Stop();_replayClock.Stop();TelemetryStatus="Replay abgeschlossen.";}}
        else{if(_recording.Source!="simulation"||_recording.Frames.Count>=Telemetry.MaxFrames){_timer.Stop();_captureClock.Stop();TelemetryStatus="Aufzeichnung beendet (Limit erreicht).";return;}
            var elapsed=_captureClock.ElapsedMilliseconds;if(elapsed>24*60*60*1000L){_timer.Stop();_captureClock.Stop();TelemetryStatus="Demo-Aufzeichnung nach langer Unterbrechung beendet.";return;}if(_captureSchedule is null||!_captureSchedule.TrySample(elapsed))return;var next=Telemetry.DemoFrame(elapsed/1000.0,_activeCold) with{CapturedAt=_captureStart.AddMilliseconds(elapsed)};_recording=_recording with{Frames=_recording.Frames.Append(next).ToArray()};Notify(nameof(SamplingInfo));}
        UpdateTelemetry();
    }
    private void FileAction(Func<string> action){try{TelemetryStatus=action();}catch(Exception ex){TelemetryStatus="Fehler: "+ex.Message;}}
    private void UpdateTelemetry(){_visibleFrames=_recording is null?[]:_replaying?_recording.Frames.Take(_replayIndex).ToArray():_recording.Frames;ReviewText="Aufzeichnung geändert; bitte neu auswerten.";foreach(var n in new[]{nameof(TelemetrySource),nameof(VisibleFrames),nameof(LatestValues),nameof(MetricSummary),nameof(FrameCount),nameof(SamplingInfo)})Notify(n);RefreshComparison();}
    private async Task RunProbe(){
        if(HardwareBusy||HardwareLocked)return;
        if(!ConfirmHardware||SelectedDriver is null){ProbeStatus="Treiber wählen und Hardwarezugriff ausdrücklich bestätigen.";return;}
        var driver=SelectedDriver;var path=WorkerPath;ConfirmHardware=false;SetProbeResponse(null);
        if(!OperatingSystem.IsWindows()||!File.Exists(path)){ProbeStatus="Windows-Worker fehlt. publish-probe.ps1 für die passende Architektur ausführen.";return;}
        InvalidateHardware();BeginHardware();ProbeStatus="Hardwareprobe läuft …";
        try{
            await WorkerCompatibility.CheckAsync(path,driver.Architecture,HardwareToken);
            var inspection=await RunHardwareWorker(path,["driver-check",driver.Id],TimeSpan.FromSeconds(10));
            if(inspection.ExitCode!=0)throw new IOException(inspection.Error);
            var candidate=JsonSerializer.Deserialize<DriverInspectionResult>(inspection.Output,ReportJson.Options)??throw new InvalidDataException("Leere Treiberprüfung.");
            if(candidate.DriverId!=driver.Id||candidate.Source!="offline-driver-inspection"||SelectedDriver?.Id!=driver.Id||WorkerPath!=path)
                throw new InvalidDataException("Falsche oder veraltete statische Treiberprüfung.");
            PreflightText=DriverInspection.Summary(candidate);
            if(!candidate.ProbeCandidate)throw new InvalidOperationException("Statische DLL-Prüfung für die Adapterprobe nicht bestanden. Details stehen im Prüfergebnis.");
            var result=await RunHardwareWorker(path,["_probe-worker",driver.Id,"--internal-worker"],TimeSpan.FromSeconds(35));
            HardwareToken.ThrowIfCancellationRequested();if(result.ExitCode!=0)throw new InvalidOperationException(result.Error);
            var p=JsonSerializer.Deserialize<ProbeResult>(result.Output,ReportJson.Options)??throw new InvalidDataException("Leere Probe-Antwort.");
            if(p.Source!="hardware-probe"||p.DriverId!=driver.Id||SelectedDriver?.Id!=driver.Id||WorkerPath!=path)throw new InvalidDataException("Falsche oder veraltete Worker-Antwort.");
            SetProbeResponse(p with{JournalRunId=result.RunId});
            var assessment=p.Assessment;
            if(assessment.State=="within-development-limits")_probedDriverId=driver.Id;
            ProbeStatus=$"Adapterantwort · keine ECU-Diagnose\n{assessment.Detail}\nFirmware: {p.Firmware}\nDLL: {p.DllVersion} · API: {p.ApiVersion}\nOBD-Versorgung: {(p.SupplyVoltage is double v?v.ToString("F2",CultureInfo.CurrentCulture)+" V": "nicht verfügbar")} ({p.VoltageStatus})";
        }catch(Exception ex){HandleHardwareFailure(ex);InvalidateHardware();ProbeStatus="Hardwareprobe fehlgeschlagen: "+ex.Message;}finally{EndHardware();}
    }
}
