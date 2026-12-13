using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
namespace AutoDiag.J2534;
public record Driver(string Id, string Name, string Vendor, string RegistryView, string Api, string LibraryPath, bool FileExists, string Architecture);
public record ProbeResult(string Source, string DriverId, string Firmware, string DllVersion, string ApiVersion, string Status, double? SupplyVoltage=null, string? VoltageStatus=null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? JournalRunId{get;init;}
    public ProbeAssessment Assessment=>ProbeAssessment.Review(this);
}
public static class Drivers
{
    public static IReadOnlyList<Driver> Discover()
    {
        if(!OperatingSystem.IsWindows()) return [];
        var result=new List<Driver>();
        foreach(var view in Environment.Is64BitOperatingSystem ? new[]{RegistryView.Registry32,RegistryView.Registry64} : new[]{RegistryView.Registry32})
        foreach(var api in new[]{"04.04","05.00"})
        {
            using var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view);
            using var key=root.OpenSubKey("SOFTWARE\\PassThruSupport."+api);
            if(key is null) continue;
            foreach(var name in key.GetSubKeyNames())
            {
                using var item=key.OpenSubKey(name);
                if(item is null) continue;
                string Get(string n)=>item.GetValue(n)?.ToString()??"";
                var path=Environment.ExpandEnvironmentVariables(Get("FunctionLibrary")).Trim().Trim('"');
                var exists=File.Exists(path);
                result.Add(new($"{view}:{api}:{name}",Get("Name") is {Length:>0} label?label:name,Get("Vendor"),view.ToString(),api,path,exists,exists?PeArchitecture(path):"unbekannt"));
            }
        }
        return result;
    }
    public static string PeArchitecture(string path)
    {
        try {
            using var f=File.OpenRead(path); using var b=new BinaryReader(f);
            if(b.ReadUInt16()!=0x5A4D) return "unbekannt";
            f.Position=0x3c; var offset=b.ReadInt32();
            if(offset<0 || offset>f.Length-6) return "unbekannt";
            f.Position=offset; if(b.ReadUInt32()!=0x4550) return "unbekannt";
            return b.ReadUInt16() switch {0x014c=>"x86",0x8664=>"x64",0xaa64=>"arm64",_=>"unbekannt"};
        } catch(IOException) {return "unbekannt";} catch(UnauthorizedAccessException) {return "unbekannt";}
    }
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Open(IntPtr name,out uint device);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Close(uint device);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadVersion(uint device,IntPtr firmware,IntPtr dll,IntPtr api);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Ioctl(uint device,uint command,IntPtr input,out uint value);
    // Only READ_VBATT is permitted here; no CAN channel or ECU access.
    public static ProbeResult Probe(string id)
    {
        if(!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("J2534-Probe benötigt Windows.");
        var driver=Discover().SingleOrDefault(x=>x.Id==id) ?? throw new ArgumentException("Treiber-ID nicht gefunden.");
        if(driver.Api!="04.04") throw new NotSupportedException("Nur J2534 04.04 wird in dieser Version geöffnet.");
        if(!driver.FileExists || !Path.IsPathFullyQualified(driver.LibraryPath)) throw new FileNotFoundException("Registrierte Treiber-DLL fehlt oder Pfad ist relativ.");
        var arch=RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
        if(driver.Architecture!=arch) throw new InvalidOperationException($"DLL: {driver.Architecture}; Prozess: {arch}. CLI in passender Architektur veröffentlichen.");
        // Serialize access even across separately started local processes.
        using var mutex=new Mutex(false,"AutoDiag.J2534.Probe.v1");
        bool held=false;
        try {
            try {held=mutex.WaitOne(0);} catch(AbandonedMutexException) {held=true;throw new InvalidOperationException("Vorheriger Worker abgebrochen. Adapter manuell prüfen und neu verbinden.");}
            if(!held) throw new InvalidOperationException("Eine andere AutoDiag-Probe läuft bereits.");
            var inspection=DriverInspection.Inspect(driver);
            if(!inspection.ProbeCandidate)throw new InvalidOperationException("Statische DLL-Prüfung für die Adapterprobe nicht bestanden. "+DriverInspection.Summary(inspection));
            var lib=NativeLibrary.Load(driver.LibraryPath);
            try {
                T Export<T>(string name) where T:Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib,name));
                var open=Export<Open>("PassThruOpen");var close=Export<Close>("PassThruClose");var version=Export<ReadVersion>("PassThruReadVersion");
                return DriverLifecycle.Resource<ProbeResult>(
                    ()=>WorkerStageJournal.Run(WorkerStage.Open,()=>{Check(open(IntPtr.Zero,out var device),"PassThruOpen");return device;}),
                    device=>WorkerStageJournal.Run(WorkerStage.Close,()=>Check(close(device),"PassThruClose")),
                    device=>{
                    var a=Marshal.AllocHGlobal(256);var b=IntPtr.Zero;var c=IntPtr.Zero;
                    try {
                        b=Marshal.AllocHGlobal(256);c=Marshal.AllocHGlobal(256);
                        foreach(var p in new[]{a,b,c}) Marshal.Copy(new byte[256],0,p,256);
                        WorkerStageJournal.Run(WorkerStage.Version,()=>Check(version(device,a,b,c),"PassThruReadVersion"));
                        double? volts=null; string voltageStatus="READ_VBATT nicht exportiert";
                        if(NativeLibrary.TryGetExport(lib,"PassThruIoctl",out var pointer)){
                            var ioctl=Marshal.GetDelegateForFunctionPointer<Ioctl>(pointer);
                            uint mv=0;var rc=WorkerStageJournal.Run(WorkerStage.Voltage,()=>ioctl(device,0x03,IntPtr.Zero,out mv));
                            if(rc==0 && mv<=40000){volts=mv/1000.0;voltageStatus="ok";}else voltageStatus=rc==0?"unplausibler Messwert":$"J2534-Status 0x{rc:X8}";
                        }
                        return new("hardware-probe",id,Decode(a),Decode(b),Decode(c),"Adapterversion gelesen; keine ECU-Diagnose",volts,voltageStatus);
                    } finally {Marshal.FreeHGlobal(a);if(b!=IntPtr.Zero) Marshal.FreeHGlobal(b);if(c!=IntPtr.Zero) Marshal.FreeHGlobal(c);}
                });
            } finally {NativeLibrary.Free(lib);}
        } finally {if(held) mutex.ReleaseMutex();}
    }
    private static void Check(int code,string call) {if(code!=0) throw new InvalidOperationException($"{call}: J2534-Status 0x{code:X8}");}
    private static string Decode(IntPtr p) {var bytes=new byte[256];Marshal.Copy(p,bytes,0,bytes.Length);var n=Array.IndexOf(bytes,(byte)0);return Encoding.ASCII.GetString(bytes,0,n<0?bytes.Length:n);}
}
