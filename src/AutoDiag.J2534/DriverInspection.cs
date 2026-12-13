using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
namespace AutoDiag.J2534;

public record DriverInspectionResult(string Source,string DriverId,string Api,string DiscoveredArchitecture,string PeArchitecture,
    bool IsDll,string? Sha256,bool MatchesProcess,bool Candidate,string Detail)
{
    public ProbeExportReview? ProbeExports{get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? RegisteredLibraryPath{get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? MatchesExpectedSha256{get;init;}
    public bool ProbeCandidate=>Candidate&&ProbeExports is {RequiredPresent:true} exports&&
        exports.Entries.Any(x=>x.Name=="PassThruIoctl"&&x.State is "missing" or "named" or "forwarded");
}

public static class DriverInspection
{
    // Parse bytes, never load or invoke the DLL. A candidate is not an ABI validation.
    public static DriverInspectionResult Inspect(Driver driver)=>Inspect(driver.LibraryPath,driver);

    public static DriverInspectionResult InspectFile(string path)=>Inspect(Path.GetFullPath(path),null);

    internal static DriverInspectionResult InspectOpened(Driver driver,FileStream stream)=>InspectStream(stream,driver);

    private static DriverInspectionResult Inspect(string path,Driver? driver)
    {
        if(!Path.IsPathFullyQualified(path)||!File.Exists(path))return Failure(driver,"DLL fehlt oder Pfad ist relativ.");
        try
        {
            using var stream=File.OpenRead(path);
            return InspectStream(stream,driver);
        }
        catch(Exception ex) when(ex is IOException or BadImageFormatException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            return Failure(driver,"PE-Prüfung fehlgeschlagen: "+ex.GetType().Name);
        }
    }

    private static DriverInspectionResult Failure(Driver? driver,string detail)=>
        new(driver is null?"offline-driver-file":"offline-driver-inspection",driver?.Id??"",driver?.Api??"unregistered",
            driver?.Architecture??"unknown","unknown",false,null,false,false,detail){RegisteredLibraryPath=driver?.LibraryPath};

    private static DriverInspectionResult InspectStream(FileStream stream,Driver? driver)
    {
        var arch=RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
        string source=driver is null?"offline-driver-file":"offline-driver-inspection";
        string id=driver?.Id??"",api=driver?.Api??"unregistered",discovered=driver?.Architecture??"unknown";
        if(stream.Length>256L*1024*1024)return Failure(driver,"DLL überschreitet das Prüflimit.");
        using var pe=new PEReader(stream,PEStreamOptions.LeaveOpen);
        var header=pe.PEHeaders;
        var machine=header.CoffHeader.Machine switch{Machine.I386=>"x86",Machine.Amd64=>"x64",Machine.Arm64=>"arm64",_=>"unknown"};
        bool dll=header.PEHeader is not null&&(header.CoffHeader.Characteristics&Characteristics.Dll)!=0;
        stream.Position=0;var hash=Convert.ToHexString(SHA256.HashData(stream));
        bool match=machine==arch;
        bool candidate=dll&&match&&api=="04.04"&&machine==discovered;
        var exports=dll?ProbeExports.Inspect(pe):null;
        string detail=driver is null?"Dateiprüfung ohne Registry-Zuordnung.":
            candidate?"PE/DLL und Prozessarchitektur plausibel.":"API, DLL-Format oder Architektur passt nicht zum aktuellen Prozess.";
        return new(source,id,api,discovered,machine,dll,hash,match,candidate,detail)
            {ProbeExports=exports,RegisteredLibraryPath=driver?.LibraryPath};
    }

    public static string Summary(DriverInspectionResult report)
    {
        var exports=report.ProbeExports;
        string entries=exports is null?"Keine DLL-Exportdaten.":string.Join("\n",exports.Entries.Select(x=>
            x.Name+(x.Required?"":" (Spannungsabfrage)")+" · "+(x.State switch
            {
                "named"=>"deklariert", "forwarded"=>"weitergeleitet, Ziel offen", "missing"=>"fehlt",
                "virtual-executable-target"=>"Ziel im ausführbaren virtuellen Bereich ohne Dateidaten",
                "invalid-target"=>"ungültiger Verweis", _=>"nicht auswertbar"
            })));
        string blocked=exports?.Entries.Any(x=>x.State=="virtual-executable-target")==true
            ?"\nAdapterprobe gesperrt. Die Datei enthält an diesen Zieladressen keinen statisch prüfbaren Einstiegspunkt.":"";
        return report.Detail+"\nPE "+report.PeArchitecture+" · "+(report.IsDll?"DLL":"kein DLL-Abbild")+" · API "+(report.Api=="unregistered"?"unregistriert":report.Api)+
            "\nSHA-256 "+(report.Sha256??"unbekannt")+"\n"+entries+blocked+
            "\nHerstellervertrauen, tatsächliche Treiber-ABI und Adapter bleiben separat zu prüfen.";
    }
}
