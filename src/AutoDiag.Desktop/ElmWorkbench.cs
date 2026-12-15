using AutoDiag.Core;
using AutoDiag.J2534;
using Avalonia.Media;
using System.Globalization;
using System.Text.Json;
using System.Windows.Input;

namespace AutoDiag.Desktop;

public sealed partial class MainViewModel
{
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private int _connectionIndex;
    private ElmPort? _elmPort;
    private ElmReading? _elmResult;
    private ElmScenario _elmExample = ElmLab.Scenarios[0];
    private bool _elmConsent;
    private const string ElmStart = "Noch kein Anschluss gewählt. Mit „Anschlüsse suchen“ beginnen.";
    private string _elmStatus = ElmStart;

    public int ConnectionIndex
    {
        get => _connectionIndex;
        set
        {
            if (!HardwareIdle || value is not (0 or 1) || value == _connectionIndex) return;
            _connectionIndex = value;
            ResetStartup();
            ResetSupply();
            ClearProbePreparation();
            SetProbeResponse(null);
            InvalidateHardware();
            ProbeStatus = "Verbindungsweg geändert. J2534 erneut prüfen.";
            EcuStatus = "Keine aktuelle ECU-Abfrage.";
            ResetElmSelection();
            Notify();
            Notify(nameof(ElmMode));
        }
    }

    public bool ElmMode => ConnectionIndex == 1;
    public IReadOnlyList<ElmPort> ElmPorts { get; private set; } = [];
    public ElmPort? SelectedElmPort
    {
        get => _elmPort;
        set
        {
            if (!HardwareIdle || _elmPort == value || (value != null && !ElmPorts.Contains(value))) return;
            _elmPort = value;
            ElmConsent = false;
            ShowElm(null, value == null ? "Anschluss auswählen." : $"{value.Port} ausgewählt. Der Port ist noch geschlossen. Zum Lesen einmalig bestätigen.");
            Notify();
            NotifyElmControls();
        }
    }

    public bool CanConfirmElm => ElmMode && HardwareIdle && !SupplyStopped && _elmPort != null && ElmPorts.Contains(_elmPort);
    public bool ElmConsent
    {
        get => _elmConsent;
        set { _elmConsent = value && CanConfirmElm; Notify(); Notify(nameof(CanReadElm)); }
    }
    public bool CanReadElm => CanConfirmElm && ElmConsent;
    public IReadOnlyList<ElmScenario> ElmExamples => ElmLab.Scenarios;
    public ElmScenario ElmExample
    {
        get => _elmExample;
        set
        {
            if (value == null || !HardwareIdle || !ElmExamples.Contains(value) || value == _elmExample) return;
            _elmExample = value;
            ElmConsent = false;
            if (_elmResult?.Source == "simulation") ShowElm(null, "Szenario geändert. Simulation erneut starten.");
            Notify();
        }
    }

    public string ElmIdentity => _elmResult?.Identity ?? "—";
    public string ElmVoltage => _elmResult?.Voltage is decimal v ? v.ToString("0.00#", German) + " V" : "—";
    public string ElmStatus => _elmStatus;
    public string ElmSource => _elmResult switch
    {
        null => "KEINE MESSUNG",
        { Source: "simulation" } => "SIMULATION · synthetische Daten",
        var r => $"ADAPTERTEST · experimentell · {r.Port}" +
            ((r.VoltageUtc ?? r.IdentityUtc) is { } time ? $" · {time.UtcDateTime:dd.MM.yyyy HH:mm:ss} UTC" : "")
    };
    public IBrush ElmAccent => _elmResult switch
    {
        null => Brushes.LightSteelBlue,
        { Stop: true } => Brushes.Orange,
        _ => Brushes.Turquoise
    };

    public ICommand ElmDiscoverCommand { get; private set; } = null!;
    public ICommand ElmReadCommand { get; private set; } = null!;
    public ICommand ElmSimulateCommand { get; private set; } = null!;

    private void InitializeElm()
    {
        InitializeElmEvidence();
        ElmDiscoverCommand = new ActionCommand(async _ => await RunElm(false));
        ElmReadCommand = new ActionCommand(async _ => await RunElm(true));
        ElmSimulateCommand = new ActionCommand(_ =>
        {
            if (!ElmMode || !HardwareIdle) return;
            ElmConsent = false;
            var result = ElmLab.Run(ElmExample.Id).Result;
            ShowElm(result, result.Advice);
        });
    }

    private void ShowElm(ElmReading? reading, string message)
    {
        _elmResult = reading;
        _elmStatus = message;
        Notify(nameof(ElmIdentity));
        Notify(nameof(ElmVoltage));
        Notify(nameof(ElmSource));
        Notify(nameof(ElmAccent));
        Notify(nameof(ElmStatus));
        ElmFileStatus="";
        Notify(nameof(CanSaveElm));
    }

    private void NotifyElmControls()
    {
        Notify(nameof(CanSaveElm));
        Notify(nameof(CanConfirmElm));
        Notify(nameof(CanReadElm));
    }

    private void ResetElmSelection()
    {
        ElmConsent = false;
        _elmPort = null;
        ElmPorts = [];
        Notify(nameof(SelectedElmPort));
        Notify(nameof(ElmPorts));
        NotifyElmControls();
        ShowElm(null, ElmStart);
    }

    private async Task RunElm(bool read)
    {
        if (!ElmMode || !HardwareIdle || (read && !CanReadElm)) return;
        var selected = SelectedElmPort;
        ResetElmSelection(); // Each live attempt consumes both the binding and consent.
        BeginHardware();
        ShowElm(null, read ? "Adapter wird geprüft …" : "Windows-Anschlüsse werden geprüft …");
        try
        {
            var arch = ElmArchitecture(WorkerRoot);
            if (!OperatingSystem.IsWindows() || arch == null)
                throw new IOException("Windows-Worker fehlt. Bitte das vollständige Windows-Paket verwenden.");
            var path = Path.Combine(WorkerRoot, "probe-" + arch, "AutoDiag.Cli.exe");
            await WorkerCompatibility.CheckAsync(path, arch, HardwareToken, requireElm: true);
            string[] args = read ? ["_elm-worker", selected!.Port, "--internal-worker", selected.Binding] : ["elm-ports"];
            var worker = await RunHardwareWorker(path, args, TimeSpan.FromSeconds(20));
            HardwareToken.ThrowIfCancellationRequested();
            if (worker.ExitCode != 0) throw new IOException(worker.Error.Trim());
            if (!read)
            {
                var ports = JsonSerializer.Deserialize<ElmPort[]>(worker.Output, ReportJson.Options);
                if (ports == null || ports.Any(p => p == null || !p.Valid()) ||
                    ports.DistinctBy(p => p.Port).Count() != ports.Length)
                    throw new InvalidDataException("Ungültige Windows-Portliste.");
                ElmPorts = ports;
                Notify(nameof(ElmPorts));
                ShowElm(null, ports.Length == 0 ? "Kein passender GD101 gefunden. USB-Anschluss und Windows-Treiber prüfen."
                    : "GD101 gefunden. Bitte den Anschluss auswählen.");
                return;
            }
            ElmReading result;
            try { result=ElmEvidence.ParseWorker(worker.Output,selected!); }
            catch(InvalidDataException)
            {
                // A contradictory response also cannot confirm a clean release.
                LockHardware();
                throw;
            }
            ShowSupply(_supply.Append(selected!,result));
            if(result.Stop)_standStop=result.Advice.StartsWith("Stopp",StringComparison.Ordinal) ? result.Advice : "Stopp · "+result.Advice;
            ShowElm(result, result.Advice);
            if (result.Opened && !result.Closed) LockHardware();
        }
        catch (Exception ex)
        {
            HandleHardwareFailure(ex);
            ShowElm(null, HardwareOperationInfo);
        }
        finally { EndHardware(); }
    }
}
