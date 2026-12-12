using System.Diagnostics;
using System.Runtime.InteropServices;
using AutoDiag.Core;
namespace AutoDiag.J2534;

// Experimental SAE J1979 Mode 01 and confirmed DTC Mode 03, 11-bit ISO15765, 500 kbit/s.
// v0.4 also permits a single typed UDS identity or DTC-status request after PID 00.
// No raw command surface, address scan, session change or automatic fallback.
public static class StandardObd
{
    private const uint Iso15765=6, Pad=0x40;
    [StructLayout(LayoutKind.Sequential)] private struct Msg
    {
        public uint ProtocolId,RxStatus,TxFlags,Timestamp,DataSize,ExtraDataIndex;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=4128)] public byte[] Data;
        public static Msg Create(params byte[] data){var m=new Msg{ProtocolId=Iso15765,TxFlags=Pad,DataSize=(uint)data.Length,Data=new byte[4128]};data.CopyTo(m.Data,0);return m;}
    }
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Open(IntPtr name,out uint device);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Close(uint device);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Connect(uint device,uint protocol,uint flags,uint baud,out uint channel);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Disconnect(uint channel);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Filter(uint channel,uint type,ref Msg mask,ref Msg pattern,ref Msg flow,out uint id);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Transfer(uint channel,ref Msg msg,ref uint count,uint timeout);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Ioctl(uint device,uint id,IntPtr input,out uint value);
    public static int NativeMessageSize=>Marshal.SizeOf<Msg>();
    public static TelemetryRecording ReadSnapshot(string driverId)=> (TelemetryRecording)Read(driverId,false);
    public static ObdFaultReport ReadFaults(string driverId)=> (ObdFaultReport)Read(driverId,true);
    public static UdsReadResult ReadEngineUds(string driverId,UdsReadOperation operation)=> (UdsReadResult)Read(driverId,false,operation);
    public static RouteEvidence ReadRoute(string driverId)=> (RouteEvidence)Read(driverId,false,routeOnly:true);
    private static object Read(string driverId,bool faultsOnly,UdsReadOperation? uds=null,bool routeOnly=false)
    {
        if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException("Windows erforderlich.");
        var d=Drivers.Discover().SingleOrDefault(x=>x.Id==driverId)??throw new ArgumentException("Treiber nicht gefunden.");
        if(d.Api!="04.04"||!d.FileExists||!Path.IsPathFullyQualified(d.LibraryPath)||d.Architecture!=RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant())throw new InvalidOperationException("J2534 04.04, absoluter DLL-Pfad und passende Prozessarchitektur erforderlich.");
        if(NativeMessageSize!=4152)throw new InvalidOperationException("PASSTHRU_MSG Layout ungültig.");
        using var mutex=new Mutex(false,"AutoDiag.J2534.Probe.v1");bool held=false;
        try{
            try{held=mutex.WaitOne(0);}catch(AbandonedMutexException){held=true;throw new InvalidOperationException("Vorheriger Worker abgebrochen. Adapter manuell prüfen und neu verbinden.");}
            if(!held)throw new InvalidOperationException("Anderer AutoDiag-Hardwarezugriff läuft.");
            if(!DriverInspection.Inspect(d).Candidate)throw new InvalidOperationException("Statische DLL-Prüfung nicht bestanden.");
            var lib=NativeLibrary.Load(d.LibraryPath);
            try{
                T Export<T>(string n)where T:Delegate=>Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib,n));
                var open=Export<Open>("PassThruOpen");var close=Export<Close>("PassThruClose");var connect=Export<Connect>("PassThruConnect");var disconnect=Export<Disconnect>("PassThruDisconnect");var ioctl=Export<Ioctl>("PassThruIoctl");var filter=Export<Filter>("PassThruStartMsgFilter");var read=Export<Transfer>("PassThruReadMsgs");var write=Export<Transfer>("PassThruWriteMsgs");
                Check(open(IntPtr.Zero,out var device),"Open");
                try{
                    Check(ioctl(device,3,IntPtr.Zero,out var mv),"READ_VBATT");
                    if(mv<11800||mv>15500)throw new InvalidOperationException($"Versorgung {mv/1000.0:F2} V außerhalb der konservativen AutoDiag-Freigabe (11,8–15,5 V).");
                    Check(connect(device,Iso15765,0,500000,out var channel),"Connect");
                    try{
                        var mask=Msg.Create(255,255,255,255);var pattern=Msg.Create(0,0,7,0xE8);var flow=Msg.Create(0,0,7,0xE0);
                        Check(filter(channel,3,ref mask,ref pattern,ref flow,out _),"StartMsgFilter");
                        // One outstanding request, physical engine candidate only. No raw public API.
                        byte[]? Exchange(byte[] payload,Func<byte[],UdsReplyKind> classify,int budgetMs,RouteRecorder? trace=null){
                            var data=new byte[4+payload.Length];data[2]=7;data[3]=0xE0;payload.CopyTo(data,4);
                            var request=Msg.Create(data);uint n=1;Check(write(channel,ref request,ref n,300),"WriteMsgs (allowlisted read)");if(n!=1)throw new IOException("Keine Nachricht gesendet.");trace?.Record(RouteEventKind.WriteAccepted);
                            var timer=Stopwatch.StartNew();int pending=0;while(timer.ElapsedMilliseconds<budgetMs){
                                var response=Msg.Create();n=1;int rc=read(channel,ref response,ref n,100);
                                if(rc!=0&&rc!=0x09&&rc!=0x10)Check(rc,"ReadMsgs");
                                if(n==0){trace?.Record(RouteEventKind.EmptyRead,rc);if(rc==0||rc==0x10)Thread.Sleep(5);continue;}
                                if(n!=1||rc==0x10)throw new IOException("Inkonsistente ReadMsgs-Anzahl oder Status.");
                                var bytes=EngineEnvelope.Extract(response.ProtocolId,response.RxStatus,response.DataSize,response.ExtraDataIndex,response.Data);
                                if(bytes is null){trace?.Record(RouteEventKind.IgnoredEnvelope);continue;}
                                var kind=classify(bytes);
                                if(kind==UdsReplyKind.Unrelated){trace?.Record(RouteEventKind.Unrelated);continue;}
                                if(kind==UdsReplyKind.Pending){trace?.Record(RouteEventKind.Pending);if(++pending>8)throw new TimeoutException("Zu viele Pending-Antworten; keine Wiederholung.");continue;}
                                trace?.Record(RouteEventKind.FinalReply);return bytes;
                            }trace?.Record(RouteEventKind.Deadline);return null;
                        }
                        byte[]? Query(byte? pid){
                            if((pid is null)!=faultsOnly)throw new InvalidOperationException("Falscher Abfragemodus.");
                            var service=(byte)(pid is null?3:1);
                            var payload=pid is byte p?new byte[]{1,p}:new byte[]{3};
                            var bytes=Exchange(payload,b=>{
                                if(b.Length==3&&b[0]==0x7F&&b[1]==service)return b[2]==0x78?UdsReplyKind.Pending:UdsReplyKind.Negative;
                                if(b[0]==service+0x40&& (pid is null||(b.Length>=2&&b[1]==pid.Value)))return UdsReplyKind.Positive;
                                return UdsReplyKind.Unrelated;
                            },800);
                            if(bytes is {Length:3}&&bytes[0]==0x7F)throw new IOException($"ECU lehnt Mode {service:X2} ab (NRC 0x{bytes[2]:X2}).");
                            return bytes;
                        }
                        if(routeOnly){
                            var trace=new RouteRecorder();
                            var bytes=Exchange([1,0],b=>{
                                if(b.Length==3&&b[0]==0x7F&&b[1]==1)return b[2]==0x78?UdsReplyKind.Pending:UdsReplyKind.Negative;
                                if(b.Length>=1&&b[0]==0x41&&(b.Length==1||b[1]==0))return UdsReplyKind.Positive;
                                return UdsReplyKind.Unrelated;
                            },800,trace);
                            return RouteCheck.Interpret(bytes,"obd-route-experimental") with {Timeline=trace.Finish()};
                        }
                        if(uds is UdsReadOperation operation){
                            var bitmap=Query(0)??throw new TimeoutException("Motorroute nicht bestätigt (PID 00). Keine UDS-Anfrage gesendet.");
                            _=ObdMode01.Supports(0,bitmap,1); // validates exact bitmap shape
                            var bytes=Exchange(UdsRead.Request(operation),b=>UdsRead.Classify(operation,b).Kind,4000)
                                ??throw new TimeoutException("Keine finale UDS-Antwort; keine Aussage über Fehlerfreiheit. Keine Wiederholung.");
                            return UdsRead.Interpret(operation,bytes,"uds-engine-experimental","11-bit CAN 7E0/7E8; VAG-Zuordnung unbestätigt");
                        }
                        if(faultsOnly){var payload=Query(null)??throw new TimeoutException("Keine positive Mode-03-Antwort; keine Aussage über Fehlerfreiheit.");return ObdFaults.Parse(payload,"obd-mode03-experimental","7E8");}
                        var pages=new Dictionary<byte,byte[]>();var p0=Query(0)??throw new TimeoutException("Keine Antwort auf standardisierte Mode-01-PID-00-Abfrage. Kein weiterer Versuch.");pages[0]=p0;
                        if(ObdMode01.Supports(0,p0,0x20)){var p20=Query(0x20)??throw new TimeoutException("PID-20-Bitmap fehlt.");pages[0x20]=p20;if(ObdMode01.Supports(0x20,p20,0x40))pages[0x40]=Query(0x40)??throw new TimeoutException("PID-40-Bitmap fehlt.");}
                        var values=new List<Measurement>();bool stop=false;
                        foreach(var p in ObdMode01.Pids){
                            var page=(byte)((p.Id-1)/32*32);
                            if(!pages.TryGetValue(page,out var bitmap)||!ObdMode01.Supports(page,bitmap,p.Id)){values.Add(ObdMode01.Missing(p,"unsupported"));continue;}
                            if(stop){values.Add(ObdMode01.Missing(p,"no-response"));continue;}
                            var bytes=Query(p.Id);var value=bytes is null?ObdMode01.Missing(p,"no-response"):ObdMode01.Decode(p,bytes);values.Add(value);if(value.Quality!="ok")stop=true;
                        }
                        return new("autodiag.telemetry.v1","obd-mode01-experimental","Nicht verifiziertes Fahrzeug (standardisierte Motor-PIDs)",[new(DateTimeOffset.UtcNow,values)]);
                    }finally{Check(disconnect(channel),"Disconnect");}
                }finally{Check(close(device),"Close");}
            }finally{NativeLibrary.Free(lib);}
        }finally{if(held)mutex.ReleaseMutex();}
    }
    private static void Check(int rc,string name){if(rc!=0)throw new IOException($"J2534 {name}: 0x{rc:X8}");}
}
