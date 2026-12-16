using AutoDiag.Core;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace AutoDiag.Desktop;

public record GraFaultRowView(string Title, string Detail, string Next);
public sealed partial class MainViewModel
{
    private const string InitialGraStatus = "Noch keine Aufnahme. Für die Live-Abfrage fehlen bestätigte Diagnosewege für beide Module.";
    private string _graModuleStatus = InitialGraStatus;
    private IReadOnlyList<GraFaultRowView> _graFaultRows = [];
    public string GraModuleStatus { get => _graModuleStatus; private set { _graModuleStatus = value; Notify(); } }
    public IReadOnlyList<GraFaultRowView> GraFaultRows { get => _graFaultRows; private set { _graFaultRows = value; Notify(); } }

    public void ClearGraModules(string? message = null)
    {
        GraFaultRows = [];
        GraModuleStatus = message ?? InitialGraStatus;
    }

    public void ShowGraModules(GraModuleReport report)
    {
        var scan = report.Reference;
        var source = scan.Source == "simulation" ? "SIMULATION" : "Manuelle Angabe · ungeprüft";
        var gateway = report.Gateway;
        var route = gateway.State switch {
            "contradiction" => gateway.Reason + " " + gateway.NextCheck,
            "reference-response" when gateway.Identity?.State == "reported-complete" =>
                "Identität gemeldet. Diagnosewege für 03 und 16 offen.",
            _ => gateway.NextCheck
        };
        GraModuleStatus = $"{source} · {scan.VehicleAlias} · {scan.CapturedAt:dd.MM.yyyy HH:mm:ss zzz} · {scan.Tool} {scan.ToolVersion}"
            + (scan.CaptureContext is null ? "" : $" · {scan.CaptureContext}") + $"\n19 Gateway · {route}";
        GraFaultRows = report.Modules.Select(row =>
        {
            var id = row.Module.Identity;
            var identity = id == null ? "" : $" · {id.Protocol?.ToUpperInvariant() ?? "Protokoll offen"} · {id.PartNumber ?? "Teilenummer offen"} / {id.SoftwareVersion ?? "Software offen"}";
            var codes = row.Uds is {} uds
                ? uds.Records.Select(d => $"{d.RawCode} (Status {d.StatusHex})").ToArray()
                : row.Codes;
            var detail = row.Detail + (codes is { Count: > 0 } ? " " + string.Join(", ", codes) : "");
            return new GraFaultRowView($"{row.Module.Address} {row.Module.Module}{identity} · {source}", detail, row.NextCheck);
        }).ToArray();
    }
}

public partial class MainWindow
{
    private async void OpenGraModules_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new() {
                Title = "GRA-Modulbefund oder Referenzscan öffnen", AllowMultiple = false, FileTypeFilter = [InventoryJson]
            });
            if (files.Count == 0) return;
            var path = files[0].TryGetLocalPath() ?? throw new InvalidOperationException("Lokale Datei erforderlich.");
            ShowModulePanel(vm, GraModuleFaults.Load(path));
        }
        catch (Exception ex) { vm.ClearGraModules("Aufnahme nicht auswertbar. " + ex.Message); }
    }

    private void DemoGraModules_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) ShowModulePanel(vm, GraModuleFaults.Review(GraModuleFaults.Demo()));
    }

    private void ShowModulePanel(MainViewModel vm, GraModuleReport report)
    {
        vm.ShowGraModules(report);
        Dispatcher.UIThread.Post(() => GraModulePanel.BringIntoView(), DispatcherPriority.Loaded);
    }

    private void ClearGraModules_Click(object? sender, RoutedEventArgs e)
        => (DataContext as MainViewModel)?.ClearGraModules();
}
