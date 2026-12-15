using AutoDiag.Core;
using AutoDiag.J2534;

internal static class ElmFaultChecks
{
    internal static void Run(Action<bool,string> check)
    {
        foreach(string name in ElmFaultLab.Names)
        {
            var trial=ElmFaultLab.Run(name);
            check(trial.Passed && trial.Commands.Count(c=>c=="03")<=1 &&
                trial.Commands.Count(c=>c=="0100")<=1,"ELM Mode 03 "+name);
        }
        var port=new ElmPort("COM98",new string('A',64));
        var utc=DateTimeOffset.Parse("2026-01-02T08:30:01Z");
        ElmFaultTrace Fixture(string name)
        {
            var source=ElmFaultLab.Run(name).Result.Trace;
            return new(source.Adapter with {Source=ElmReading.Live,Port=port.Port,
                IdentityUtc=utc,VoltageUtc=utc.AddSeconds(1)},
                source.Exchanges.Select((e,i)=>e with {ReceivedUtc=e.Outcome=="received"?utc.AddSeconds(i+2):null}).ToArray());
        }
        ElmFaultResult Review(ElmFaultTrace t)=>ElmFaults.ParseWorker(ReportJson.Serialize(t),port);
        void Reject(Action action,string reason)
        {
            try{action();}catch(InvalidDataException){check(true,reason);return;}
            check(false,reason);
        }

        var sample=Fixture("multi");
        var result=Review(sample);
        check(result.CapturedUtc==sample.Exchanges[^1].ReceivedUtc &&
            result.Report is {Source:"elm-mode03-experimental",Responder:"7E8",Codes.Count:4} &&
            result.SecondVoltage==12.56m,"ELM supervisor reassembles frames and uses capture UTC");
        check(Review(Fixture("empty")).Report?.Codes.Count==0 && Review(Fixture("timeout")).Report==null,
            "Valid zero is distinct from timeout");
        check(Review(Fixture("close")) is {State:"close-failed",Report:null},"Close failure cancels a valid result");
        check(Review(Fixture("drop")) is {SecondVoltage:11.79m,Report:null},"Voltage gate before Mode 03");
        Reject(()=>Review(ElmFaultLab.Run("multi").Result.Trace),"Simulation never a worker result");
        Reject(()=>Review(sample with {Adapter=sample.Adapter with {Port="COM99"}}),"Wrong port");
        Reject(()=>Review(sample with {Exchanges=sample.Exchanges[..^1]}),"Truncated workflow");
        Reject(()=>Review(sample with {Exchanges=[..sample.Exchanges,sample.Exchanges[^1]]}),"No extra read");
        Reject(()=>Review(sample with {Exchanges=[..sample.Exchanges[..^1],sample.Exchanges[^1] with {ReceivedUtc=utc}]}),"Backwards capture UTC");
        var bad=Fixture("no-route");
        Reject(()=>Review(bad with {Exchanges=[..bad.Exchanges,..sample.Exchanges[^2..]]}),"No answers accepted after route failure");
        var json=ReportJson.Serialize(sample);
        Reject(()=>ElmFaults.ParseWorker(json.Insert(1,"\"codes\":[],"),port),"Worker supplied codes rejected");
        Reject(()=>ElmFaults.ParseWorker(json.Insert(1,"\"exchanges\":[],"),port),"Duplicate fields rejected");
        Reject(()=>ElmFaults.ParseWorker(new string(' ',32769),port),"Bounded worker response");
        var archive=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
        try
        {
            ElmFaults.SaveNew(result,archive);
            var saved=File.ReadAllText(archive);
            check(saved.Contains("autodiag.elm-faults.v1") && saved.Contains("P0133") &&
                saved.Contains(sample.Exchanges[^1].Hex) && !saved.Contains(port.Binding),"Private fault archive retains bytes, omits binding");
            try{ElmFaults.SaveNew(Review(Fixture("empty")),archive);check(false,"Overwrite accepted");}
            catch(IOException){check(File.ReadAllText(archive)==saved,"Existing fault archive preserved");}
            Reject(()=>ElmFaults.ParseWorker(saved,port),"Stored report never a valid worker response");
        }
        finally{File.Delete(archive);}
        var previous=ReportJson.Serialize(new{version=AppVersion.Value,nativeMessageSize=4152,architecture="x64",
            mode="read-only-development",elm327=true});
        Reject(()=>WorkerCompatibility.Validate(previous,"x64",requireElmFaults:true),"Old adapter-only worker cannot read DTCs");
    }
}
