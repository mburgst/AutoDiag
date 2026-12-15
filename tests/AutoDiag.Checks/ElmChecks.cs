using AutoDiag.Core;
using System.Text;
using System.Text.Json;

internal static class ElmChecks
{
    internal static void Run(Action<bool,string> check)
    {
        foreach (var example in ElmLab.Scenarios)
        {
            var run = ElmLab.Run(example.Id);
            check(run.Passed && run.Result.Source == "simulation" && run.Result.Port == "DEMO" &&
                run.Result.IdentityUtc == null && run.Result.VoltageUtc == null, "ELM simulation: " + example.Id);
        }
        var low = ElmLab.Run("low").Result;
        check(low is { Identity: "ELM327 v1.3a", Voltage: 11.79m, Closed: true, Stop: true } &&
            low.IdentityHex == "454C4D3332372076312E33610D0D3E" && low.VoltageHex == "31312E3739560D3E",
            "ELM wire format preserves both replies and never rounds low voltage into acceptance");
        check(ElmLab.Run("close").Result is { Closed: false, Stop: true }, "ELM close failure prevents success");
        const string instance = @"USB\VID_E327&PID_2534\SYNTHETIC";
        const string mapped = @"\Device\USBSER000";
        var selected = ElmPort.FromWindows(instance,"usbser","COM4",[mapped])!;
        check(selected.Valid() && !ReportJson.Serialize(selected).Contains("SYNTHETIC"), "ELM discovery omits USB serial");
        check(ElmPort.FromWindows(instance+"2","usbser","COM4",[mapped]) != selected &&
              ElmPort.FromWindows(instance,"usbser","COM4",[mapped+"1"]) != selected, "ELM binding changes with device or mapping");
        check(ElmPort.FromWindows(instance,"other","COM4",[mapped]) == null &&
              ElmPort.FromWindows(instance.Replace("2534","0001"),"usbser","COM4",[mapped]) == null &&
              ElmPort.FromWindows(instance,"usbser","COM4",[]) == null &&
              ElmPort.FromWindows(instance,"usbser","COM4",[mapped,mapped]) == null &&
              ElmPort.FromWindows(instance,"usbser","COM4",[@"\Device\Serial0"]) == null,
              "ELM rejects unrelated hardware, wrong service and inconsistent Windows mappings");
        check(ElmPort.RequireSelected([selected],selected) == selected, "ELM port binding matches exactly");
        foreach (string port in new[] { "COM0", "COM04", "com4", "COM4 ", "COM1234", @"\\.\COM4", "COM4\rATI" })
            check(!(selected with {Port=port}).Valid(), "Reject noncanonical ELM serial target");
        foreach (var available in new ElmPort[][] { [], [selected with { Port="COM5" }],
                     [selected with { Binding=new string('B',64) }], [selected, selected] })
        {
            try { ElmPort.RequireSelected(available, selected); throw new Exception("Stale ELM mapping accepted"); }
            catch (InvalidOperationException) { check(true, "ELM rejects missing, stale or ambiguous mapping"); }
        }

        // All links below use an in-memory clock and fragmented bytes only.
        ElmReading Run(Fixture fixture) => Elm327.Probe(fixture, selected);
        foreach (var input in new[] { "NO DATA\r>", ">\r>", "OK", "\0>", "ATRV\r12.6V\r>", "ELM327 v1.3a\r", new string('x', 256) })
        {
            var link = new Fixture { Initial = input };
            check(Run(link) is { State:"unexpected-input", Identity:null, Voltage:null, Closed:true } &&
                  link.Commands.Count == 0, "ELM pending input blocks all sends");
        }
        foreach (var id in new[] { "ATI\r>", "OK\r>", "ELM327 v1.5\r>>", "?\r>", "ELM327 v1.3a\r12.4V\r>", "ATI\rELM327 v1.3a" })
        {
            var link = new Fixture { Id = id };
            check(Run(link).State=="identity-invalid" && link.Commands.SequenceEqual([ElmRequest.Identify]),
                "ELM requires a complete identity before voltage");
        }
        foreach (var bad in new[] { "NaNV", "12,3V", "12.5", "41V", "-12V", "12.5V\r12.6V", "11.7999V", "NO DATA", "12V\0" })
        {
            var result = Run(new Fixture { Volts = bad + "\r>" });
            check(result is { Voltage:null, State:"voltage-invalid", Identity:"ELM327 v1.3a", VoltageUtc:null, Stop:true },
                "ELM invalid voltage stays missing while identity survives");
        }
        foreach (var (volts,stop) in new[] { ("0.00",true), ("11.799",true), ("11.80",false), ("15.50",false), ("15.501",true) })
        {
            var link = new Fixture { Initial = "\r>", Volts = "ATRV\r" + volts + "V\r>" };
            var result = JsonSerializer.Deserialize<ElmReading>(ReportJson.Serialize(Run(link)),ReportJson.Options)!;
            check(result.Stop == stop && result.Voltage == decimal.Parse(volts,System.Globalization.CultureInfo.InvariantCulture)
                && result.IdentityUtc <= result.VoltageUtc && link.CloseCount == 1 &&
                link.Commands.SequenceEqual([ElmRequest.Identify,ElmRequest.ReadVoltage]), "ELM exact threshold " + volts);
        }
        var failure = new Fixture { BreakVoltage=true, BreakClose=true };
        check(Run(failure) is { State:"communication-error", Identity:not null, Voltage:null, Closed:false, Stop:true } &&
              failure.CloseCount == 1 && failure.Commands.Count == 2, "ELM handles read and cleanup failures without retry");
    }

    private sealed class Fixture : IElmLink
    {
        public string Initial { get; init; } = "";
        public string Id { get; init; } = "ATI\rELM327 v1.3a\r\r>";
        public string Volts { get; init; } = "12.50V\r>";
        public bool BreakVoltage { get; init; }
        public bool BreakClose { get; init; }
        public long Milliseconds { get; private set; }
        public int CloseCount { get; private set; }
        public List<ElmRequest> Commands { get; } = [];
        private Queue<byte> _queue = new();
        private long _next;
        public void Open() => _queue = new(Encoding.ASCII.GetBytes(Initial));
        public void Wait() => Milliseconds += 10;
        public void Close() { CloseCount++; if (BreakClose) throw new IOException(); }
        public int ReadAvailableByte()
        {
            if (_next > Milliseconds || !_queue.TryDequeue(out var b)) return -1;
            _next = Milliseconds + 10;
            return b;
        }
        public void Send(ElmRequest command)
        {
            Commands.Add(command);
            if (command == ElmRequest.ReadVoltage && BreakVoltage) throw new IOException();
            _queue = new(Encoding.ASCII.GetBytes(command == ElmRequest.Identify ? Id : Volts));
        }
    }
}
