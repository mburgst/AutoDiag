using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
namespace AutoDiag.J2534;

public record DriverInspectionResult(string Source,string DriverId,string Api,string DiscoveredArchitecture,string PeArchitecture,
    bool IsDll,string? Sha256,bool MatchesProcess,bool Candidate,string Detail);

public static class DriverInspection
{
    // Parse bytes, never load or invoke the DLL. A candidate is not an ABI validation.
    public static DriverInspectionResult Inspect(Driver driver)
    {
        var arch=RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
        DriverInspectionResult Failure(string detail)=>new("offline-driver-inspection",driver.Id,driver.Api,driver.Architecture,"unknown",false,null,false,false,detail);
        if(!Path.IsPathFullyQualified(driver.LibraryPath)||!File.Exists(driver.LibraryPath))return Failure("DLL fehlt oder Pfad ist relativ.");
        try{
            using var stream=File.OpenRead(driver.LibraryPath);
            if(stream.Length>256L*1024*1024)return Failure("DLL überschreitet das Prüflimit.");
            using var pe=new PEReader(stream,PEStreamOptions.LeaveOpen);
            var header=pe.PEHeaders;
            var machine=header.CoffHeader.Machine switch{Machine.I386=>"x86",Machine.Amd64=>"x64",Machine.Arm64=>"arm64",_=>"unknown"};
            bool dll=header.PEHeader is not null&&(header.CoffHeader.Characteristics&Characteristics.Dll)!=0;
            stream.Position=0;var hash=Convert.ToHexString(SHA256.HashData(stream));
            bool match=machine==arch;
            bool candidate=dll&&match&&driver.Api=="04.04"&&machine==driver.Architecture;
            return new("offline-driver-inspection",driver.Id,driver.Api,driver.Architecture,machine,dll,hash,match,candidate,candidate?"PE/DLL und Prozessarchitektur plausibel. Keine Aussage über Herstellervertrauen, Exporte, ABI oder angeschlossenen Adapter.":"API, DLL-Format oder Architektur passt nicht zum aktuellen Prozess.");
        }catch(Exception ex) when(ex is IOException or BadImageFormatException or UnauthorizedAccessException or ArgumentException or InvalidOperationException){return Failure("PE-Prüfung fehlgeschlagen: "+ex.GetType().Name);}
    }
}
