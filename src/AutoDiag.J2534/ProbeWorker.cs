using System.Diagnostics;
using AutoDiag.Core;
namespace AutoDiag.J2534;
public record WorkerResult(int ExitCode,string Output,string Error);
public static class ProbeWorker
{
    // Native driver code runs outside the UI. No automatic retry after timeout.
    public static async Task<WorkerResult> RunAsync(string executable,IEnumerable<string> args,TimeSpan timeout,CancellationToken cancel=default)
    {
        var values=args.ToArray();
        var category=values.Any(x=>x is "driver-check")?OperationCategory.DriverInspection:values.Any(x=>x is "probe" or "_probe-worker")?OperationCategory.AdapterProbe:values.Any(x=>x is "engine-uds" or "_engine-uds-worker")?OperationCategory.EngineUds:values.Any(x=>x is "obd-route" or "obd-snapshot" or "obd-faults" or "_route-worker" or "_obd-worker" or "_fault-worker")?OperationCategory.StandardObd:OperationCategory.OtherWorker;
        var watch=Stopwatch.StartNew();var outcome=OperationOutcome.Failed;
        try{
        var start=new ProcessStartInfo(executable){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
        foreach(var a in values)start.ArgumentList.Add(a);
        using var p=Process.Start(start)??throw new InvalidOperationException("Worker konnte nicht gestartet werden.");
        var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();
        using var c=CancellationTokenSource.CreateLinkedTokenSource(cancel);c.CancelAfter(timeout);
        try{await p.WaitForExitAsync(c.Token);var result=new WorkerResult(p.ExitCode,await output.WaitAsync(c.Token),await error.WaitAsync(c.Token));outcome=p.ExitCode==0?OperationOutcome.Completed:OperationOutcome.NonZeroExit;return result;}
        catch(OperationCanceledException){try{if(!p.HasExited)p.Kill(entireProcessTree:true);}catch(InvalidOperationException){};outcome=cancel.IsCancellationRequested?OperationOutcome.Cancelled:OperationOutcome.TimedOut;if(cancel.IsCancellationRequested)throw;throw new TimeoutException("J2534-Worker Timeout. Nicht automatisch erneut versuchen; Adapterzustand prüfen.");}
        }finally{OperationalLog.Record(category,outcome,watch.ElapsedMilliseconds);}
    }
}
