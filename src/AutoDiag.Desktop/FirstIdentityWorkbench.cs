using AutoDiag.Core;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace AutoDiag.Desktop;

public sealed record FirstIdRow(string Module,string Part,string Version,string Outcome);

public sealed partial class MainViewModel
{
    private const string FirstIdIntro =
        "19 Gateway · 03 ABS / ESP · 16 Lenksäulenelektronik\nFür den Q5 fehlen noch die bestätigten Diagnosewege und Protokolle.";
    private string _firstIdStatus = FirstIdIntro;
    private IReadOnlyList<FirstIdRow> _firstIdRows = [];
    public string FirstIdStatus { get => _firstIdStatus; private set { _firstIdStatus = value; Notify(); } }
    public IReadOnlyList<FirstIdRow> FirstIdRows { get => _firstIdRows; private set { _firstIdRows = value; Notify(); } }
    public bool HasFirstIdRows => FirstIdRows.Count > 0;

    private static FirstIdRow ToRow(Gd101IdReport report)
    {
        var fields = report.Observations;
        string outcome = report.Complete ? "Beide Felder" : report.Closed == false ? "Abschluss offen"
            : fields.Count == 1 ? "Teilbefund" : "Offen";
        return new($"{report.Address}  {report.Name}",fields.ElementAtOrDefault(0)?.Value ?? "–",
            fields.ElementAtOrDefault(1)?.Value ?? "–",outcome);
    }

    private void SetFirstId(string status, params FirstIdRow[] rows)
    {
        FirstIdStatus = status;
        FirstIdRows = rows;
        Notify(nameof(HasFirstIdRows));
    }

    public void SimulateFirstId()
    {
        var rows = new List<FirstIdRow>();
        foreach (var address in new[] { "19","03","16" })
        {
            var report = Gd101IdentityLab.Run(address);
            rows.Add(ToRow(report));
            if (!report.Complete)
            {
                SetFirstId("SIMULATION · Stopp bei " + address + " · " + report.Detail, rows.ToArray());
                return;
            }
        }
        SetFirstId("SIMULATION · Drei getrennte Testaufnahmen mit erfundenen UDS-Daten.\nKein Nachweis für Verbau oder Identität am Q5.",rows.ToArray());
    }

    public void OpenFirstId(string path)
    {
        try { ShowFirstId(Gd101Identity.Load(path)); }
        catch (Exception ex) { SetFirstId("Aufnahme nicht auswertbar. " + ex.Message); }
    }

    public void ShowFirstId(Gd101IdReport r)
    {
        var origin = r.Source == "simulation" ? "SIMULATION" : "Manuelle Aufnahme · ungeprüft";
        var volts = r.SecondVoltage ?? r.Voltage;
        var supply = volts is null ? "" : $" · {volts:0.00#} V";
        SetFirstId($"{origin} · {r.VehicleAlias} · {r.CapturedAt:dd.MM.yyyy HH:mm:ss zzz}{supply}\n{r.Detail}",ToRow(r));
    }

    public void ResetFirstId(string? error = null) => SetFirstId(error ?? FirstIdIntro);
}

public partial class MainWindow
{
    private void FirstIdDemo_Click(object? sender, RoutedEventArgs e) =>
        (DataContext as MainViewModel)?.SimulateFirstId();

    private void FirstIdSupply_Click(object? sender, RoutedEventArgs e) =>
        (DataContext as MainViewModel)?.ShowFirstId(Gd101IdentityLab.Run("03","supply"));

    private void FirstIdReset_Click(object? sender, RoutedEventArgs e) =>
        (DataContext as MainViewModel)?.ResetFirstId();

    private async void FirstIdOpen_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new() {
                Title = "GD101-Erstidentifikation aus lokaler JSON-Datei", AllowMultiple = false, FileTypeFilter = [InventoryJson]
            });
            if (files.Count == 0) return;
            var path = files[0].TryGetLocalPath() ?? throw new InvalidOperationException("Lokale Datei erforderlich.");
            vm.OpenFirstId(path);
        }
        catch (Exception ex) { vm.ResetFirstId("Dateiauswahl fehlgeschlagen. " + ex.Message); }
    }
}
