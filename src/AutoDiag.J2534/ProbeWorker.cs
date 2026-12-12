using System.Diagnostics;
namespace AutoDiag.J2534;
public record WorkerResult(int ExitCode,string Output,string Error);
public static class ProbeWorker
{
    // Native driver code runs outside the UI. No automatic retry after timeout.
    public static async Task<WorkerResult> RunAsync(string executable,IEnumerable<string> args,TimeSpan timeout,CancellationToken cancel=default)
    {
        var start=new ProcessStartInfo(executable){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
        foreach(var a in args)start.ArgumentList.Add(a);
        using var p=Process.Start(start)??throw new InvalidOperationException("Worker konnte nicht gestartet werden.");
        var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();
        using var c=CancellationTokenSource.CreateLinkedTokenSource(cancel);c.CancelAfter(timeout);
        try{await p.WaitForExitAsync(c.Token);return new(p.ExitCode,await output.WaitAsync(c.Token),await error.WaitAsync(c.Token));}
        catch(OperationCanceledException){try{if(!p.HasExited)p.Kill(entireProcessTree:true);}catch(InvalidOperationException){};if(cancel.IsCancellationRequested)throw;throw new TimeoutException("J2534-Worker Timeout. Nicht automatisch erneut versuchen; Adapterzustand prüfen.");}
    }
}
