using System.Windows.Input;
using AutoDiag.Core;
using AutoDiag.History;

namespace AutoDiag.Desktop;
public sealed partial class MainViewModel
{
    private readonly HistoryStore _history=new(HistoryStore.DefaultPath);
    private IReadOnlyList<VehicleProfile> _vehicles=[];
    public IReadOnlyList<VehicleProfile> HistoryVehicles {get=>_vehicles;private set{_vehicles=value;Notify();Notify(nameof(DossierVehicleProfileText));}}
    private VehicleProfile? _vehicle;
    public VehicleProfile? HistoryVehicle {get=>_vehicle;set{_vehicle=value;Notify();RefreshEntries();}}
    private IReadOnlyList<HistoryItem> _entries=[];
    public IReadOnlyList<HistoryItem> HistoryEntries {get=>_entries;private set{_entries=value;Notify();}}
    private HistoryItem? _entry,_after;
    public HistoryItem? HistoryEntry {get=>_entry;set{_entry=value;Notify();}}
    public HistoryItem? HistoryAfter {get=>_after;set{_after=value;Notify();}}
    public string VehicleLabel {get;set;}="Mein Q5";
    public string VehicleModel {get;set;}="Audi Q5 8R";
    public string VehicleEngine {get;set;}="2.0 TDI 170 PS";
    public string VehicleYear {get;set;}="2010";
    public string VehicleTransmission {get;set;}="Unbekannt";
    public string HistoryTitle {get;set;}="Diagnose";
    public string HistoryMileage {get;set;}="";
    public string MaintenanceText {get;set;}="";
    public string HistoryCaptured {get;set;}="";
    public string HistoryInputPath {get;set;}="";
    public string HistoryOutputPath {get;set;}=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"AutoDiag-history-export.json");
    public string[] HistoryKinds {get;}=["telemetry","cruise","faults"];
    public string HistoryKind {get;set;}="telemetry";
    public string[] HistoryMetrics {get;}=ObdMode01.Pids.Select(p=>p.Key).ToArray();
    public string HistoryMetric {get;set;}="coolant";
    private bool _confirmHistoryDelete;
    public bool ConfirmHistoryDelete {get=>_confirmHistoryDelete;set{_confirmHistoryDelete=value;Notify();}}
    private string _historyResult="Historie noch nicht geladen. Daten bleiben lokal.";
    public string HistoryResult {get=>_historyResult;private set{_historyResult=value;Notify();}}
    public string HistoryDatabasePath=>_history.DatabasePath;
    public string BackupPath {get;set;}=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"AutoDiag-backup.db");
    public string RestorePath {get;set;}=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"AutoDiag-restored.db");
    public ICommand HistoryBackupCommand{get;private set;}=null!;
    public ICommand HistoryVerifyBackupCommand{get;private set;}=null!;
    public ICommand HistoryRestoreCommand{get;private set;}=null!;
    public ICommand HistoryRefreshCommand{get;private set;}=null!;
    public ICommand HistoryAddVehicleCommand{get;private set;}=null!;
    public ICommand HistorySaveTelemetryCommand{get;private set;}=null!;
    public ICommand HistorySaveCruiseCommand{get;private set;}=null!;
    public ICommand HistorySaveFaultCommand{get;private set;}=null!;
    public ICommand HistoryImportCommand{get;private set;}=null!;
    public ICommand HistoryMaintenanceCommand{get;private set;}=null!;
    public ICommand HistoryShowCommand{get;private set;}=null!;
    public ICommand HistoryCompareCommand{get;private set;}=null!;
    public ICommand HistoryExportCommand{get;private set;}=null!;
    public ICommand HistoryShareCommand{get;private set;}=null!;
    public ICommand HistoryDeleteCommand{get;private set;}=null!;
    private string VehicleId()=>HistoryVehicle?.Id??throw new InvalidOperationException("Fahrzeugprofil auswählen.");
    private string EntryId()=>HistoryEntry?.Id??throw new InvalidOperationException("Sitzung auswählen.");
    private int? Mileage()=>string.IsNullOrWhiteSpace(HistoryMileage)?null:int.Parse(HistoryMileage,System.Globalization.CultureInfo.InvariantCulture);
    private void HistoryAction(Func<object> f){try{HistoryResult=ReportJson.Serialize(f());}catch(Exception ex){HistoryResult="Fehler: "+ex.Message;}}
    private void RefreshEntries(){try{HistoryEntry=null;HistoryAfter=null;ConfirmHistoryDelete=false;HistoryEntries=HistoryVehicle is null?[]:_history.Entries(HistoryVehicle.Id);}catch(Exception ex){HistoryEntries=[];HistoryResult="Fehler: "+ex.Message;}}
    private void ReloadHistory(string? selected=null){var id=selected??HistoryVehicle?.Id;HistoryVehicles=_history.Vehicles();HistoryVehicle=HistoryVehicles.FirstOrDefault(x=>x.Id==id)??HistoryVehicles.FirstOrDefault();}
    private HistoryItem Added(HistoryItem item){RefreshEntries();HistoryEntry=HistoryEntries.FirstOrDefault(x=>x.Id==item.Id);return item;}
    private void InitializeHistory(){
        HistoryBackupCommand=new ActionCommand(_=>HistoryAction(()=>HistoryBackup.Copy(_history.DatabasePath,BackupPath)));
        HistoryVerifyBackupCommand=new ActionCommand(_=>HistoryAction(()=>HistoryBackup.Verify(BackupPath)));
        HistoryRestoreCommand=new ActionCommand(_=>HistoryAction(()=>HistoryBackup.Copy(BackupPath,RestorePath)));
        HistoryRefreshCommand=new ActionCommand(_=>HistoryAction(()=>{ReloadHistory();return new{profiles=HistoryVehicles.Count,entries=HistoryEntries.Count};}));
        HistoryAddVehicleCommand=new ActionCommand(_=>HistoryAction(()=>{var p=_history.AddVehicle(VehicleLabel,VehicleModel,VehicleEngine,int.Parse(VehicleYear),VehicleTransmission);ReloadHistory(p.Id);return p;}));
        HistorySaveTelemetryCommand=new ActionCommand(_=>HistoryAction(()=>Added(_history.Add(VehicleId(),"telemetry",ReportJson.Serialize(_recording??throw new InvalidOperationException("Keine Messwerte.")),HistoryTitle,Mileage()))));
        HistorySaveCruiseCommand=new ActionCommand(_=>HistoryAction(()=>Added(_history.Add(VehicleId(),"cruise",ReportJson.Serialize(_session.Report()),HistoryTitle,Mileage()))));
        HistoryImportCommand=new ActionCommand(_=>HistoryAction(()=>Added(_history.Import(VehicleId(),HistoryKind,HistoryInputPath,HistoryTitle,Mileage(),string.IsNullOrWhiteSpace(HistoryCaptured)?null:HistoryStore.ParseCapture(HistoryCaptured)))));
        HistorySaveFaultCommand=new ActionCommand(_=>HistoryAction(()=>Added(_history.Add(VehicleId(),"faults",ReportJson.Serialize(_lastFaultReport??throw new InvalidOperationException("Keine aktuelle gültige Mode-03-Antwort.")),HistoryTitle,Mileage(),_lastFaultCaptured))));
        HistoryMaintenanceCommand=new ActionCommand(_=>HistoryAction(()=>Added(_history.Maintenance(VehicleId(),MaintenanceText,HistoryTitle,Mileage()))));
        HistoryShowCommand=new ActionCommand(_=>HistoryAction(()=>_history.Get(EntryId())));
        HistoryCompareCommand=new ActionCommand(_=>HistoryAction(()=>_history.Compare(EntryId(),HistoryAfter?.Id??throw new InvalidOperationException("Spätere Sitzung auswählen."),HistoryMetric)));
        HistoryExportCommand=new ActionCommand(_=>HistoryAction(()=>{HistoryStore.WriteNew(HistoryOutputPath,_history.Get(EntryId()).Payload);return new{path=HistoryOutputPath,privacy="private-raw-data"};}));
        HistoryShareCommand=new ActionCommand(_=>HistoryAction(()=>{HistoryStore.WriteNew(HistoryOutputPath,ReportJson.Serialize(_history.ShareSummary(EntryId())));return new{path=HistoryOutputPath,privacy="allowlisted-summary-review-before-sharing"};}));
        HistoryDeleteCommand=new ActionCommand(_=>HistoryAction(()=>{if(!ConfirmHistoryDelete)throw new InvalidOperationException("Löschung ausdrücklich bestätigen.");ConfirmHistoryDelete=false;var deleted=_history.DeleteEntry(EntryId());RefreshEntries();return new{deleted};}));
    }
}
