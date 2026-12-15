using AutoDiag.Core;
using System.Text;

internal static class GraChecks
{
    internal static void Run(Action<bool,string> check)
    {
        check(NavigationCatalog.Search("Bremspedal").Single().Index == 9, "GRA recording in function search");
        foreach (var s in GraLab.Scenarios)
            check(GraLab.Passed(s.Id, GraLab.Run(s.Id)), "GRA simulation " + s.Id);
        var (capture, catalog) = GraLab.Example("expected");
        void Reject(Action action, string message)
        {
            try { action(); } catch (InvalidDataException) { check(true, message); return; }
            check(false, message);
        }
        var doc = ReportJson.Serialize(capture);
        GraCapture Parse(string text) => GraRecording.Parse(Encoding.UTF8.GetBytes(text));
        check(GraRecording.Review(Parse(doc), catalog).Tracks.Length == 12, "GRA recording roundtrip");
        Reject(() => Parse(doc.Insert(1,"\"source\":\"offline-unverified\",")), "GRA duplicate property");
        Reject(() => Parse(doc.Insert(1,"\"send\":true,")), "GRA no commands");
        Reject(() => Parse(System.Text.RegularExpressions.Regex.Replace(doc, ",\\s*\"activeHigh\": true", "")), "GRA explicit polarity");
        Reject(() => GraRecording.Parse(new byte[512001]), "GRA size limit");
        var m = capture.Modules[0];
        var seq = capture.Sequences[0];
        GraReview Review(GraModule? motor = null, GraSequence? pair = null) =>
            GraRecording.Review(capture with {Modules = [motor ?? m], Sequences = [pair ?? seq]}, catalog);
        Reject(() => Review(m with {Version = new("102","62F18931")}), "GRA different responder identity");
        Reject(() => Review(pair:seq with {Phases = [seq.Phases[0],seq.Phases[0],seq.Phases[2]]}), "GRA phase ordering");
        Reject(() => Review(pair:seq with {Phases = [seq.Phases[0],new(1,"reply",new("102","AB01")),seq.Phases[2]]}), "GRA different responder signal");
        Reject(() => Review(pair:seq with {Bindings = [seq.Bindings[0],seq.Bindings[1] with {DefinitionId=seq.Bindings[0].DefinitionId}]}), "GRA alias brake channels");
        Reject(() => GraRecording.Review(capture with {Sequences=[seq,seq]},catalog), "GRA duplicate track");
        Reject(() => GraRecording.Review(capture with {CapturedUtc="2026-01-01"}), "GRA explicit UTC");
        Reject(() => GraRecording.Review(capture with {Modules=[m,m]}), "GRA duplicate module");
        Reject(() => GraRecording.Review(capture with {Source="live"}), "GRA no live promotion");
        check(Review(m with {Part=new("101","62F187FF")}).Identities[0].Part is {Quality:"raw-only", Text:null},
            "GRA non-printable part number stays raw");
        check(Review(m with {Version=new("101","62F18831")}).Identities[0].Version.Quality == "unrelated",
            "GRA software number cannot replace version");
        check(Review(m with {Part=null}).Tracks.All(t=>t.Points.All(p=>p.Active==null)), "GRA incomplete identity blocks decode");
        check(Review().Tracks[1].Signal is {Before:false, During:true, After:false}, "GRA active-low pedal");
        check(Review(pair:seq with {Bindings=[seq.Bindings[0]]}).BrakeComparison == "not-paired", "GRA single brake channel");
        check(GraRecording.Review(capture with {Source="offline-unverified"},catalog).Tracks.All(t=>t.State=="missing"),
            "GRA no synthetic profiles for UDS");
        var offline = capture with {Source="offline-unverified", Modules=[m], CapturedUtc="2026-01-01T00:00:00Z"};
        var local = catalog with {Signals=catalog.Signals.Take(2).Select(d => d with
        {
            Ecu = d.Ecu with { Protocol = "uds" }, Validation = "unverified",
            ResponsePrefixHex="62ABCD", PayloadBytes=4, Offset=3
        }).ToArray()};
        GraReview Trial(string during)
        {
            GraPhase Phase(int ms,string hex) => new(ms,"reply",new("101",hex));
            return GraRecording.Review(offline with {Sequences=[seq with {Phases=[
                Phase(0,"62ABCD02"),Phase(500,during),Phase(1000,"62ABCD02")]}]},local);
        }
        var result = Trial("62 AB CD 01");
        Reject(() => GraRecording.Review(offline with {Sequences=[seq]}, local with
            { Signals=local.Signals.Select(d=>d with {ResponsePrefixHex="62 f1 89"}).ToArray() }), "GRA no identity bits as signals");
        Reject(() => GraRecording.Review(offline with {Sequences=[seq]}, local with
            { Signals=[local.Signals[0],local.Signals[1] with {ResponsePrefixHex="62ABCC"}] }), "GRA pair requires same layout");
        check(result.Source=="offline-unverified" && result.CapturedUtc==offline.CapturedUtc &&
            result.Tracks.All(r=>r.State=="expected" && r.Points[1] is {Active:true, Quality:"unverified-definition", Hex:"62ABCD01"}),
            "GRA UDS replay with explicit unverified source and raw phase evidence");
        foreach (var (hex, quality) in new[]{("7F2231","negative-31"),("7F2211","unsupported"),("7F2278","pending"),
            ("7F1931","unrelated"),("62ABCD","response-mismatch"),("62ABCE01","response-mismatch")})
        {
            var bad = Trial(hex);
            check(bad.BrakeComparison=="incomplete" && bad.Tracks.All(t=>t.Points[1].Active==null && t.Points[1].Quality==quality),
                "GRA unknown phase stays unknown " + hex);
        }
    }
}
